using System;

/// <summary>
/// Data structure for saving and loading world state.
/// </summary>
[Serializable]
public class SaveData
{
    public string saveName;
    public string timestamp;
    public string description;
    public AIGenerationMode mode;

    // Only one of these will be populated based on mode
    public RoomDescription roomData;
    public SceneDescription sceneData;
    public WorldParameters terrainData;
}

/// <summary>
/// Metadata for displaying save files in the UI.
/// </summary>
[Serializable]
public class SaveFileInfo
{
    public string fileName;
    public string saveName;
    public string timestamp;
    public string description;
    public AIGenerationMode mode;
}
