using UnityEngine;
using System;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Handles saving and loading world state to/from .voxelworld files.
/// </summary>
public class SaveManager : MonoBehaviour
{
    private const string FILE_EXTENSION = ".voxelworld";
    private const string SAVE_FOLDER = "Saves";

    [Header("References")]
    private AIGenerator aiGenerator;

    // Events for UI feedback
    public event Action<string> OnSaveComplete;

    void Awake()
    {
        Services.Register(this);
    }

    void Start()
    {
        aiGenerator = Services.Get<AIGenerator>();
    }
    public event Action<string> OnLoadComplete;
    public event Action<string> OnError;

    /// <summary>
    /// Gets the save directory path, creating it if necessary.
    /// </summary>
    public string GetSaveDirectory()
    {
        string dir = Path.Combine(Application.persistentDataPath, SAVE_FOLDER);
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        return dir;
    }

    /// <summary>
    /// Gets the full path for a save file.
    /// </summary>
    private string GetSavePath(string saveName)
    {
        string sanitized = SanitizeFileName(saveName);
        return Path.Combine(GetSaveDirectory(), sanitized + FILE_EXTENSION);
    }

    /// <summary>
    /// Removes invalid characters from filename.
    /// </summary>
    private string SanitizeFileName(string name)
    {
        char[] invalid = Path.GetInvalidFileNameChars();
        foreach (char c in invalid)
        {
            name = name.Replace(c, '_');
        }
        return name.Trim();
    }

    /// <summary>
    /// Checks if a save with the given name already exists.
    /// </summary>
    public bool SaveExists(string saveName)
    {
        return File.Exists(GetSavePath(saveName));
    }

    /// <summary>
    /// Saves the current world state to a file.
    /// </summary>
    public void Save(string saveName, string description = "")
    {
        if (aiGenerator == null)
        {
            OnError?.Invoke("AIGenerator reference not set");
            return;
        }

        if (string.IsNullOrWhiteSpace(saveName))
        {
            OnError?.Invoke("Save name cannot be empty");
            return;
        }

        try
        {
            SaveData data = aiGenerator.GetCurrentState();
            data.saveName = saveName;
            data.description = description;
            data.timestamp = DateTime.Now.ToString("o"); // ISO 8601 format

            string json = JsonUtility.ToJson(data, true);
            string path = GetSavePath(saveName);

            File.WriteAllText(path, json);

            Debug.Log($"Saved to: {path}");
            OnSaveComplete?.Invoke(saveName);
        }
        catch (Exception e)
        {
            Debug.LogError($"Save failed: {e.Message}");
            OnError?.Invoke($"Save failed: {e.Message}");
        }
    }

    /// <summary>
    /// Loads a world state from a file.
    /// </summary>
    public void Load(string saveName)
    {
        if (aiGenerator == null)
        {
            OnError?.Invoke("AIGenerator reference not set");
            return;
        }

        try
        {
            string path = GetSavePath(saveName);

            if (!File.Exists(path))
            {
                OnError?.Invoke($"Save file not found: {saveName}");
                return;
            }

            string json = File.ReadAllText(path);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            if (data == null)
            {
                OnError?.Invoke($"Failed to parse save file: {saveName}");
                return;
            }

            aiGenerator.RestoreState(data);

            Debug.Log($"Loaded: {saveName}");
            OnLoadComplete?.Invoke(saveName);
        }
        catch (Exception e)
        {
            Debug.LogError($"Load failed: {e.Message}");
            OnError?.Invoke($"Load failed: {e.Message}");
        }
    }

    /// <summary>
    /// Deletes a save file.
    /// </summary>
    public void DeleteSave(string saveName)
    {
        try
        {
            string path = GetSavePath(saveName);

            if (File.Exists(path))
            {
                File.Delete(path);
                Debug.Log($"Deleted: {saveName}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Delete failed: {e.Message}");
            OnError?.Invoke($"Delete failed: {e.Message}");
        }
    }

    /// <summary>
    /// Gets a list of all save files with their metadata.
    /// </summary>
    public List<SaveFileInfo> GetSaveFiles()
    {
        List<SaveFileInfo> saves = new List<SaveFileInfo>();
        string dir = GetSaveDirectory();

        string[] files = Directory.GetFiles(dir, "*" + FILE_EXTENSION);

        foreach (string file in files)
        {
            try
            {
                string json = File.ReadAllText(file);
                SaveData data = JsonUtility.FromJson<SaveData>(json);

                if (data != null)
                {
                    saves.Add(new SaveFileInfo
                    {
                        fileName = Path.GetFileNameWithoutExtension(file),
                        saveName = data.saveName,
                        timestamp = data.timestamp,
                        description = data.description,
                        mode = data.mode
                    });
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Failed to read save file {file}: {e.Message}");
            }
        }

        // Sort by timestamp (newest first)
        saves.Sort((a, b) => string.Compare(b.timestamp, a.timestamp, StringComparison.Ordinal));

        return saves;
    }
}
