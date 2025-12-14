using UnityEngine;
using System;
using System.Collections.Generic;

/// <summary>
/// Test mode for cycling between room and scene tests.
/// </summary>
public enum TestMode { Room, Scene }

/// <summary>
/// Loads and cycles through test rooms and scenes from JSON files.
/// Attach to same GameObject as AIRoomGenerator.
/// </summary>
public class TestRoomLoader : MonoBehaviour
{
    [Header("References")]
    private RoomGenerator roomGenerator;
    private SceneGenerator sceneGenerator;
    public TextAsset testRoomsJson;   // Drag TestRoomsUnity.json here
    public TextAsset testScenesJson;  // Drag TestScenesUnity.json here

    [Header("Controls")]
    public KeyCode nextRoomKey = KeyCode.RightBracket;  // ] key
    public KeyCode prevRoomKey = KeyCode.LeftBracket;   // [ key
    public KeyCode reloadKey = KeyCode.R;
    public KeyCode cutawayKey = KeyCode.C;
    public KeyCode toggleModeKey = KeyCode.T;  // Toggle between room/scene tests

    [Header("View Mode")]
    private VoxelChunk voxelChunk;

    [Header("Current Mode")]
    public TestMode testMode = TestMode.Room;

    private TestRoomsData testRoomsData;
    private TestScenesData testScenesData;
    private int currentRoomIndex = 0;
    private int currentSceneIndex = 0;

    void Start()
    {
        roomGenerator = Services.Get<RoomGenerator>();
        sceneGenerator = Services.Get<SceneGenerator>();
        voxelChunk = Services.Get<VoxelChunk>();

        LoadTestData();
    }

    void Update()
    {
        // Don't process hotkeys if typing in input field
        if (InputFocusHelper.IsInputFieldFocused()) return;

        if (Input.GetKeyDown(nextRoomKey))
        {
            Next();
        }
        if (Input.GetKeyDown(prevRoomKey))
        {
            Previous();
        }
        if (Input.GetKeyDown(reloadKey))
        {
            ReloadCurrent();
        }
        if (Input.GetKeyDown(cutawayKey))
        {
            CycleViewMode();
        }
        if (Input.GetKeyDown(toggleModeKey))
        {
            ToggleTestMode();
        }
    }

    void ToggleTestMode()
    {
        testMode = (testMode == TestMode.Room) ? TestMode.Scene : TestMode.Room;
        Debug.Log($"Test mode: {testMode}");
        ReloadCurrent();
    }

    void Next()
    {
        if (testMode == TestMode.Room)
            NextRoom();
        else
            NextScene();
    }

    void Previous()
    {
        if (testMode == TestMode.Room)
            PreviousRoom();
        else
            PreviousScene();
    }

    void ReloadCurrent()
    {
        if (testMode == TestMode.Room)
            GenerateCurrentRoom();
        else
            GenerateCurrentScene();
    }

    void CycleViewMode()
    {
        if (voxelChunk != null)
        {
            voxelChunk.CycleViewMode();
            Debug.Log($"View mode: {voxelChunk.viewMode}");
        }
        else
        {
            Debug.LogWarning("No VoxelChunk reference found for view mode toggle");
        }
    }
    
    void LoadTestData()
    {
        // Load rooms
        if (testRoomsJson != null)
        {
            try
            {
                testRoomsData = JsonUtility.FromJson<TestRoomsData>(testRoomsJson.text);
                Debug.Log($"Loaded {testRoomsData.examples.Length} test rooms");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to load test rooms: {e.Message}");
            }
        }

        // Load scenes
        if (testScenesJson != null)
        {
            try
            {
                testScenesData = JsonUtility.FromJson<TestScenesData>(testScenesJson.text);
                Debug.Log($"Loaded {testScenesData.examples.Length} test scenes");
            }
            catch (Exception e)
            {
                Debug.LogError($"Failed to load test scenes: {e.Message}");
            }
        }
    }

    #region Room Tests

    public void NextRoom()
    {
        if (testRoomsData == null || testRoomsData.examples.Length == 0) return;

        currentRoomIndex = (currentRoomIndex + 1) % testRoomsData.examples.Length;
        GenerateCurrentRoom();
    }

    public void PreviousRoom()
    {
        if (testRoomsData == null || testRoomsData.examples.Length == 0) return;

        currentRoomIndex--;
        if (currentRoomIndex < 0) currentRoomIndex = testRoomsData.examples.Length - 1;
        GenerateCurrentRoom();
    }

    void GenerateCurrentRoom()
    {
        if (testRoomsData == null || roomGenerator == null) return;

        var example = testRoomsData.examples[currentRoomIndex];
        Debug.Log($"[Room] Generating {currentRoomIndex + 1}/{testRoomsData.examples.Length}: {example.name}");
        Debug.Log($"Original prompt: \"{example.prompt}\"");

        roomGenerator.GenerateRoom(example.room);
    }

    public void GenerateRoomByName(string name)
    {
        if (testRoomsData == null) return;

        for (int i = 0; i < testRoomsData.examples.Length; i++)
        {
            if (testRoomsData.examples[i].name.ToLower().Contains(name.ToLower()))
            {
                currentRoomIndex = i;
                GenerateCurrentRoom();
                return;
            }
        }

        Debug.LogWarning($"No room found matching: {name}");
    }

    #endregion

    #region Scene Tests

    public void NextScene()
    {
        if (testScenesData == null || testScenesData.examples.Length == 0) return;

        currentSceneIndex = (currentSceneIndex + 1) % testScenesData.examples.Length;
        GenerateCurrentScene();
    }

    public void PreviousScene()
    {
        if (testScenesData == null || testScenesData.examples.Length == 0) return;

        currentSceneIndex--;
        if (currentSceneIndex < 0) currentSceneIndex = testScenesData.examples.Length - 1;
        GenerateCurrentScene();
    }

    void GenerateCurrentScene()
    {
        if (testScenesData == null || sceneGenerator == null)
        {
            Debug.LogWarning("SceneGenerator reference missing or no scene data loaded!");
            return;
        }

        var example = testScenesData.examples[currentSceneIndex];
        Debug.Log($"[Scene] Generating {currentSceneIndex + 1}/{testScenesData.examples.Length}: {example.name}");
        Debug.Log($"Original prompt: \"{example.prompt}\"");

        sceneGenerator.GenerateScene(example.scene);
    }

    public void GenerateSceneByName(string name)
    {
        if (testScenesData == null) return;

        for (int i = 0; i < testScenesData.examples.Length; i++)
        {
            if (testScenesData.examples[i].name.ToLower().Contains(name.ToLower()))
            {
                currentSceneIndex = i;
                GenerateCurrentScene();
                return;
            }
        }

        Debug.LogWarning($"No scene found matching: {name}");
    }

    #endregion
}

// Data structures for room tests
[Serializable]
public class TestRoomsData
{
    public RoomExample[] examples;
}

[Serializable]
public class RoomExample
{
    public string name;
    public string prompt;
    public RoomDescription room;
}

// Data structures for scene tests
[Serializable]
public class TestScenesData
{
    public SceneExample[] examples;
}

[Serializable]
public class SceneExample
{
    public string name;
    public string prompt;
    public SceneDescription scene;
}
