using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Networking;
using UnityEngine.EventSystems;

public enum AIGenerationMode { Terrain, Room, Scene }

/// <summary>
/// Unified AI generator that can toggle between terrain generation and room generation.
/// </summary>
public class AIGenerator : MonoBehaviour
{
    [Header("Mode")]
    public AIGenerationMode mode = AIGenerationMode.Terrain;

    [Header("API Settings")]
    [SerializeField] private string apiKey = "";
    private const string API_URL = "https://api.anthropic.com/v1/messages";

    [Header("UI")]
    public TMPro.TMP_InputField promptInputField;
    public UnityEngine.UI.Button generateButton;
    public TMPro.TextMeshProUGUI statusText;

    [Header("Targets")]
    private VoxelChunk voxelChunk;
    private RoomGenerator roomGenerator;
    private SceneGenerator sceneGenerator;

    [Header("Settings")]
    public bool showRawResponse = false;

    private bool isGenerating = false;

    void Awake()
    {
        Services.Register(this);
    }
    private RoomDescription currentRoom;      // For room refinement
    private SceneDescription currentScene;    // For scene refinement
    private WorldParameters currentTerrain;   // For terrain refinement

    void Start()
    {
        voxelChunk = Services.Get<VoxelChunk>();
        roomGenerator = Services.Get<RoomGenerator>();
        sceneGenerator = Services.Get<SceneGenerator>();

        // Load API key from environment if not set in Inspector
        if (string.IsNullOrEmpty(apiKey))
        {
            apiKey = System.Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");

            if (string.IsNullOrEmpty(apiKey))
            {
                Debug.LogError("API key not found! Set ANTHROPIC_API_KEY environment variable or add to Inspector.");
                UpdateStatus("Error: No API key");
            }
        }

        if (generateButton != null)
        {
            generateButton.onClick.AddListener(OnGenerateClicked);
        }
    }

    public void OnGenerateClicked()
    {
        if (isGenerating) return;

        // Deselect input field so it doesn't block Play Mode hotkeys
        EventSystem.current?.SetSelectedGameObject(null);

        string prompt = promptInputField != null ? promptInputField.text : "";

        if (string.IsNullOrEmpty(prompt))
        {
            UpdateStatus("Please enter a description");
            return;
        }

        // Check for refinement in ALL modes
        bool isRefinement = IsRefinementPrompt(prompt);

        switch (mode)
        {
            case AIGenerationMode.Terrain:
                if (isRefinement && currentTerrain != null)
                    StartCoroutine(RefineTerrain(prompt));
                else
                    StartCoroutine(GenerateTerrain(prompt));
                break;

            case AIGenerationMode.Room:
                if (isRefinement && currentRoom != null)
                    StartCoroutine(RefineRoom(prompt));
                else
                    StartCoroutine(GenerateRoom(prompt));
                break;

            case AIGenerationMode.Scene:
                if (isRefinement && currentScene != null)
                    StartCoroutine(RefineScene(prompt));
                else
                    StartCoroutine(GenerateScene(prompt));
                break;
        }
    }

    #region Shared Methods

    string BuildRequestBody(string systemPrompt, string userPrompt)
    {
        string json = @"{
            ""model"": ""claude-sonnet-4-20250514"",
            ""max_tokens"": 2048,
            ""system"": """ + EscapeJson(systemPrompt) + @""",
            ""messages"": [
                {
                    ""role"": ""user"",
                    ""content"": """ + EscapeJson(userPrompt) + @"""
                }
            ]
        }";

        return json;
    }

    string EscapeJson(string text)
    {
        return text.Replace("\\", "\\\\")
                   .Replace("\"", "\\\"")
                   .Replace("\n", "\\n")
                   .Replace("\r", "\\r")
                   .Replace("\t", "\\t");
    }

    string CleanJsonResponse(string text)
    {
        text = text.Trim();

        if (text.StartsWith("```json"))
            text = text.Substring(7);
        else if (text.StartsWith("```"))
            text = text.Substring(3);

        if (text.EndsWith("```"))
            text = text.Substring(0, text.Length - 3);

        return text.Trim();
    }

    void UpdateStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    #endregion

    #region Terrain Generation

    IEnumerator GenerateTerrain(string userPrompt)
    {
        isGenerating = true;
        UpdateStatus("Generating terrain...");
        Debug.Log($"Generating terrain from prompt: {userPrompt}");

        string systemPrompt = BuildTerrainSystemPrompt();
        string requestBody = BuildRequestBody(systemPrompt, userPrompt);

        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-api-key", apiKey);
            request.SetRequestHeader("anthropic-version", "2023-06-01");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                ApplyWorldSettings(responseText);
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");
                Debug.LogError($"Response: {request.downloadHandler.text}");
                UpdateStatus($"Error: {request.error}");
            }
        }

        isGenerating = false;
    }

    string BuildTerrainSystemPrompt()
    {
        return @"You are a procedural terrain generator. Convert natural language descriptions into JSON parameters for a voxel world.

    CRITICAL: Respond with ONLY valid JSON. No markdown, no explanations, no code blocks. Just raw JSON.

    Required JSON format:
    {
    ""noiseScale"": 0.1,
    ""maxTerrainHeight"": 8,
    ""octaves"": 3,
    ""persistence"": 0.5,
    ""lacunarity"": 2.0,
    ""waterLevel"": 4,
    ""treeDensity"": 0.02,
    ""rockDensity"": 0.015,
    ""generateCaves"": true,
    ""caveThreshold"": 0.52,
    ""minTreeHeight"": 4,
    ""maxTreeHeight"": 7
    }

    Parameter effects:
    - noiseScale: Terrain smoothness (0.05=smooth hills, 0.15=bumpy/chaotic)
    - maxTerrainHeight: Max elevation (6=rolling, 14=mountains)
    - octaves: Detail layers (2=simple, 4=detailed)
    - waterLevel: Water height (0=dry, 6=flooded)
    - treeDensity: Forest coverage (0.0=barren, 0.06=dense jungle)
    - generateCaves: Include underground caves

    Terrain types:
    - Plains/meadows: noiseScale 0.06, height 6-8, trees 0.02-0.04
    - Mountains: noiseScale 0.10-0.15, height 12-14, trees 0.005-0.01, rocks 0.03
    - Islands: height 8-10, waterLevel 5-6, trees 0.04
    - Desert: noiseScale 0.04, height 4-6, waterLevel 0, trees 0.0, rocks 0.02
    - Forest: noiseScale 0.08, height 8, trees 0.05-0.08
    - Tundra: noiseScale 0.07, height 10, waterLevel 2, trees 0.003

    Output only the JSON.";
    }

    void ApplyWorldSettings(string apiResponse)
    {
        try
        {
            var response = JsonUtility.FromJson<ClaudeResponse>(apiResponse);

            if (response.content != null && response.content.Length > 0)
            {
                string jsonText = response.content[0].text;

                if (showRawResponse)
                {
                    Debug.Log($"Claude returned: {jsonText}");
                }

                jsonText = CleanJsonResponse(jsonText);

                var worldParams = JsonUtility.FromJson<WorldParameters>(jsonText);
                currentTerrain = worldParams;  // Store for refinement

                if (voxelChunk != null)
                {
                    ApplyParametersToChunk(worldParams);
                    voxelChunk.generationMode = VoxelChunk.GenerationMode.Terrain;
                    voxelChunk.RegenerateWorld();
                    UpdateStatus("Terrain generated");
                }
                else
                {
                    Debug.LogError("VoxelChunk reference is missing!");
                    UpdateStatus("Error: VoxelChunk not set");
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing API response: {e.Message}");
            UpdateStatus($"Parse error: {e.Message}");
        }
    }

    void ApplyParametersToChunk(WorldParameters p)
    {
        voxelChunk.noiseScale = p.noiseScale;
        voxelChunk.maxTerrainHeight = p.maxTerrainHeight;
        voxelChunk.octaves = p.octaves;
        voxelChunk.persistence = p.persistence;
        voxelChunk.lacunarity = p.lacunarity;
        voxelChunk.waterLevel = p.waterLevel;
        voxelChunk.treeDensity = p.treeDensity;
        voxelChunk.rockDensity = p.rockDensity;
        voxelChunk.generateCaves = p.generateCaves;
        voxelChunk.caveThreshold = p.caveThreshold;
        voxelChunk.minTreeHeight = p.minTreeHeight;
        voxelChunk.maxTreeHeight = p.maxTreeHeight;
    }

    #endregion

    #region Room Generation

    bool IsRefinementPrompt(string prompt)
    {
        string lower = prompt.ToLower();
        return lower.StartsWith("add ") ||
               lower.StartsWith("remove ") ||
               lower.StartsWith("change ") ||
               lower.StartsWith("make it ") ||
               lower.StartsWith("more ") ||
               lower.StartsWith("less ") ||
               lower.Contains("bigger") ||
               lower.Contains("smaller") ||
               lower.Contains("also add");
    }

    IEnumerator GenerateRoom(string userPrompt)
    {
        isGenerating = true;
        UpdateStatus("Generating room...");
        Debug.Log($"Generating room from prompt: {userPrompt}");

        string systemPrompt = BuildRoomSystemPrompt();
        string requestBody = BuildRequestBody(systemPrompt, userPrompt);

        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-api-key", apiKey);
            request.SetRequestHeader("anthropic-version", "2023-06-01");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                ProcessRoomResponse(responseText);
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");
                Debug.LogError($"Response: {request.downloadHandler.text}");
                UpdateStatus($"Error: {request.error}");
            }
        }

        isGenerating = false;
    }

    IEnumerator RefineRoom(string refinementPrompt)
    {
        isGenerating = true;
        UpdateStatus("Refining room...");
        Debug.Log($"Refining room with: {refinementPrompt}");

        string systemPrompt = BuildRefinementSystemPrompt();
        string currentRoomJson = JsonUtility.ToJson(currentRoom, true);
        string userMessage = $"Current room:\n{currentRoomJson}\n\nUser wants to: {refinementPrompt}\n\nOutput the modified room JSON.";

        string requestBody = BuildRequestBody(systemPrompt, userMessage);

        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-api-key", apiKey);
            request.SetRequestHeader("anthropic-version", "2023-06-01");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                ProcessRoomResponse(responseText);
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");
                UpdateStatus($"Error: {request.error}");
            }
        }

        isGenerating = false;
    }

    IEnumerator RefineTerrain(string refinementPrompt)
    {
        isGenerating = true;
        UpdateStatus("Refining terrain...");
        Debug.Log($"Refining terrain with: {refinementPrompt}");

        string systemPrompt = BuildTerrainRefinementPrompt();
        string currentTerrainJson = JsonUtility.ToJson(currentTerrain, true);
        string userMessage = $"Current terrain:\n{currentTerrainJson}\n\nUser wants to: {refinementPrompt}\n\nOutput the modified terrain JSON.";

        string requestBody = BuildRequestBody(systemPrompt, userMessage);

        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-api-key", apiKey);
            request.SetRequestHeader("anthropic-version", "2023-06-01");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                ApplyWorldSettings(responseText);
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");
                UpdateStatus($"Error: {request.error}");
            }
        }

        isGenerating = false;
    }

    string BuildTerrainRefinementPrompt()
    {
        return @"You are modifying existing terrain parameters. Given the current terrain JSON and a modification request, output the modified terrain JSON.

CRITICAL: Respond with ONLY valid JSON. No markdown, no explanations, no code blocks. Just raw JSON.

Adjust the appropriate parameters based on the user's request. Keep parameters that shouldn't change.

Output only the JSON.";
    }

    IEnumerator RefineScene(string refinementPrompt)
    {
        isGenerating = true;
        UpdateStatus("Refining scene...");
        Debug.Log($"Refining scene with: {refinementPrompt}");

        string systemPrompt = BuildSceneRefinementPrompt();
        string currentSceneJson = JsonUtility.ToJson(currentScene, true);
        string userMessage = $"Current scene:\n{currentSceneJson}\n\nUser wants to: {refinementPrompt}\n\nOutput the modified scene JSON.";

        string requestBody = BuildRequestBody(systemPrompt, userMessage);

        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-api-key", apiKey);
            request.SetRequestHeader("anthropic-version", "2023-06-01");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                ProcessSceneResponse(responseText);
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");
                UpdateStatus($"Error: {request.error}");
            }
        }

        isGenerating = false;
    }

    string BuildSceneRefinementPrompt()
    {
        return @"You are modifying an existing scene. Given the current scene JSON and a modification request, output the modified scene JSON.

CRITICAL: Respond with ONLY valid JSON. No markdown, no explanations, no code blocks. Just raw JSON.

You can modify:
- Terrain parameters (noiseScale, maxTerrainHeight, waterLevel, treeDensity, etc.)
- Terrain features (add/remove lakes, hills, clearings)
- Structures (add/remove/modify buildings, change placement, modify interiors)

Keep parts that shouldn't change. Output only the JSON.";
    }

    string BuildRoomSystemPrompt()
    {
        return @"You are a room layout generator for a voxel world builder. Convert natural language descriptions into JSON room specifications.

CRITICAL: Respond with ONLY valid JSON. No markdown, no explanations, no code blocks. Just raw JSON.

Required JSON format:
{
    ""width"": 12,
    ""depth"": 14,
    ""height"": 6,
    ""style"": ""medieval"",
    ""walls"": ""stone_brick"",
    ""floor"": ""wood_planks"",
    ""ceiling"": ""wood"",
    ""furniture"": [
        {""type"": ""table"", ""position"": ""center"", ""style"": ""large""},
        {""type"": ""chair"", ""position"": ""center"", ""count"": 4, ""arrangement"": ""around_table"", ""rotation"": 0}
    ],
    ""props"": [
        {""type"": ""fireplace"", ""wall"": ""north"", ""position"": ""center"", ""state"": ""lit""}
    ],
    ""openings"": [
        {""type"": ""door"", ""wall"": ""south"", ""position"": ""center"", ""style"": ""single""},
        {""type"": ""window"", ""wall"": ""east"", ""position"": ""center"", ""style"": ""medium""}
    ]
}

Room dimensions:
- width/depth: 8-30 (small=8-10, medium=12-16, large=18-24, huge=25-30)
- height: 5-10 (cozy=5-6, normal=7-8, grand=9-10)

Style options: medieval, rustic, modern, fantasy, dungeon, tavern, library, bedroom, kitchen

Wall materials: stone_brick, brick, plaster, wood_panels
Floor materials: wood_planks, wood_dark, stone_floor, tile, carpet
Ceiling materials: wood, stone, plaster

OPENINGS (doors and windows):
- type: ""door"" or ""window""
- wall: north, south, east, west
- position: center, left, right
- Door styles: single (2 wide), double (4 wide), archway (3 wide, rounded top)
- Window styles: small (2x2), medium (3x2), large (4x3), arched (3x3, rounded)
- Windows are placed at eye level, doors start at floor

FURNITURE with rotation and count:
- table: center of room (styles: small, large, tavern_long)
- chair: rotation 0=faces north, 90=faces east, 180=faces south, 270=faces west
  - count: number of chairs, arrangement: ""around_table"" places 4 chairs facing center
- bed: against wall, rotation determines headboard direction
- bookshelf: against wall, span ""full"" or ""partial""
- desk: against wall or center

PROPS:
- fireplace: always on a wall (state: lit, unlit)
- torch: on walls for lighting
- barrel: corners, near bars (count: 1-5)
- crate: storage areas (count: 1-5)
- candles: on tables, shelves
- chandelier: ceiling-mounted, good for center of room
- rug: floor decoration, placed under furniture
- painting: wall decoration
- chest: storage, against walls

Position options: center, north, south, east, west, northeast, northwest, southeast, southwest
Wall options (for wall-mounted items): north, south, east, west

Arrangement patterns (for furniture with count > 1):
- around_table: 4 items positioned north/south/east/west of center, auto-rotated to face in
- row: items placed in a line
- scattered: spread out in area

Creative guidelines:
- Match furniture to style (medieval = wooden, rustic = simple)
- Bedrooms need beds, studies need desks
- Taverns need long tables, multiple chairs arranged around them
- Add appropriate lighting (fireplace, torches, candles, chandelier)
- Include doors for entry and windows for light
- Leave walking space between furniture

Output ONLY the JSON.";
    }

    string BuildRefinementSystemPrompt()
    {
        return @"You are a room layout modifier. Given a current room JSON and a user's modification request, output the updated room JSON.

CRITICAL: Respond with ONLY the complete modified JSON. No explanations.

Modification types:
- Add furniture/props: Add to the appropriate array
- Remove items: Remove from the array
- Change size: Adjust width/depth/height (keep furniture positions reasonable)
- Change materials: Update walls/floor/ceiling strings
- Change style: Update style and optionally adjust materials to match

Keep the overall structure valid. Ensure positions don't overlap badly.
Output ONLY the JSON.";
    }

    void ProcessRoomResponse(string apiResponse)
    {
        try
        {
            var response = JsonUtility.FromJson<ClaudeResponse>(apiResponse);

            if (response.content != null && response.content.Length > 0)
            {
                string jsonText = CleanJsonResponse(response.content[0].text);

                if (showRawResponse)
                {
                    Debug.Log($"AI returned: {jsonText}");
                }

                RoomDescription room = JsonUtility.FromJson<RoomDescription>(jsonText);
                room = ValidateRoom(room);
                currentRoom = room;

                if (roomGenerator != null)
                {
                    // Ensure PlayModeManager knows we are in Room mode
                    if (voxelChunk != null) 
                        voxelChunk.generationMode = VoxelChunk.GenerationMode.Room;

                    roomGenerator.GenerateRoom(room);
                    UpdateStatus($"Room generated: {room.width}x{room.depth}");
                }
                else
                {
                    Debug.LogError("RoomGenerator reference missing!");
                    UpdateStatus("Error: RoomGenerator not set");
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error parsing room response: {e.Message}");
            UpdateStatus($"Parse error: {e.Message}");
        }
    }

    RoomDescription ValidateRoom(RoomDescription room)
    {
        room.width = Mathf.Clamp(room.width, 6, 40);
        room.depth = Mathf.Clamp(room.depth, 6, 40);
        room.height = Mathf.Clamp(room.height, 4, 15);

        if (string.IsNullOrEmpty(room.walls)) room.walls = "stone_brick";
        if (string.IsNullOrEmpty(room.floor)) room.floor = "wood_planks";
        if (string.IsNullOrEmpty(room.style)) room.style = "medieval";

        return room;
    }

    public void ClearCurrentRoom()
    {
        currentRoom = null;
        UpdateStatus("Ready for new room");
    }

    #endregion

    #region Scene Generation

    IEnumerator GenerateScene(string userPrompt)
    {
        isGenerating = true;
        UpdateStatus("Generating scene...");
        Debug.Log($"Generating scene from prompt: {userPrompt}");

        string systemPrompt = BuildSceneSystemPrompt();
        string requestBody = BuildRequestBody(systemPrompt, userPrompt);

        using (UnityWebRequest request = new UnityWebRequest(API_URL, "POST"))
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(requestBody);
            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-api-key", apiKey);
            request.SetRequestHeader("anthropic-version", "2023-06-01");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string responseText = request.downloadHandler.text;
                ProcessSceneResponse(responseText);
            }
            else
            {
                Debug.LogError($"API Error: {request.error}");
                Debug.LogError($"Response: {request.downloadHandler.text}");
                UpdateStatus($"Error: {request.error}");
            }
        }

        isGenerating = false;
    }

    string BuildSceneSystemPrompt()
    {
        return @"You are a scene generator for a voxel world builder. Convert natural language descriptions into JSON scene specifications that include both terrain and structures.

CRITICAL: Respond with ONLY valid JSON. No markdown, no explanations, no code blocks. Just raw JSON.

Required JSON format:
{
    ""terrain"": {
        ""noiseScale"": 0.08,
        ""maxTerrainHeight"": 10,
        ""octaves"": 3,
        ""persistence"": 0.5,
        ""lacunarity"": 2.0,
        ""waterLevel"": 4,
        ""treeDensity"": 0.03,
        ""rockDensity"": 0.01,
        ""generateCaves"": false,
        ""features"": [
            {""type"": ""lake"", ""location"": ""south"", ""intensity"": 0.8}
        ]
    },
    ""structures"": [
        {
            ""type"": ""cabin"",
            ""placement"": {
                ""constraint"": ""near_water"",
                ""preference"": ""southeast""
            },
            ""rotation"": 0,
            ""interior"": {
                ""width"": 8,
                ""depth"": 10,
                ""height"": 5,
                ""style"": ""rustic"",
                ""walls"": ""wood_panels"",
                ""floor"": ""wood_planks"",
                ""ceiling"": ""wood"",
                ""furniture"": [
                    {""type"": ""bed"", ""position"": ""northeast"", ""rotation"": 90},
                    {""type"": ""table"", ""position"": ""center"", ""style"": ""small""},
                    {""type"": ""chair"", ""position"": ""center"", ""count"": 2, ""arrangement"": ""around_table""}
                ],
                ""props"": [
                    {""type"": ""fireplace"", ""wall"": ""north"", ""position"": ""center""},
                    {""type"": ""chest"", ""position"": ""southwest""}
                ],
                ""openings"": [
                    {""type"": ""door"", ""wall"": ""south"", ""position"": ""center"", ""style"": ""single""},
                    {""type"": ""window"", ""wall"": ""east"", ""style"": ""medium""},
                    {""type"": ""window"", ""wall"": ""west"", ""style"": ""medium""}
                ]
            }
        }
    ]
}

TERRAIN FEATURES (influence terrain shape):
- lake: Lowers terrain to create water body
- hill: Raises terrain elevation
- clearing: Flattens area and prevents trees
- valley: Creates lower terrain channel

FEATURE LOCATIONS: north, south, east, west, center, northeast, northwest, southeast, southwest

PLACEMENT CONSTRAINTS (where to put structures):
- near_water: Place structure at water's edge
- on_hill: Place structure on elevated terrain
- in_clearing: Place structure in flat area

STRUCTURE TYPES:
- cabin: Small wood building (8-12 width), fireplace, bed, table
- tower: Tall structure (6-8 width, 12-16 height), desk, bookshelves
- cottage: Medium home (10-14 width), cozy furniture
- dungeon_entrance: Stone structure (8-12 width), torches, archway door

MATERIALS:
- Walls: wood_panels, stone_brick, brick, plaster
- Floors: wood_planks, wood_dark, stone_floor, tile
- Ceiling: wood, stone, plaster

FURNITURE: table (small/large), chair, bed, bookshelf, desk
PROPS: fireplace, torch, barrel, crate, candle, chandelier, rug, painting, chest

Output ONLY the JSON with no explanation.";
    }

    void ProcessSceneResponse(string apiResponse)
    {
        try
        {
            var response = JsonUtility.FromJson<ClaudeResponse>(apiResponse);

            if (response.content != null && response.content.Length > 0)
            {
                string jsonText = response.content[0].text;

                if (showRawResponse)
                {
                    Debug.Log($"Claude returned: {jsonText}");
                }

                jsonText = CleanJsonResponse(jsonText);

                // Store for refinement
                currentScene = JsonUtility.FromJson<SceneDescription>(jsonText);

                if (sceneGenerator != null)
                {
                    // Ensure PlayModeManager knows we are in Scene mode
                    if (voxelChunk != null)
                        voxelChunk.generationMode = VoxelChunk.GenerationMode.Scene;

                    sceneGenerator.GenerateSceneFromJson(jsonText);
                    UpdateStatus("Scene generated");
                }
                else
                {
                    Debug.LogError("SceneGenerator reference is missing!");
                    UpdateStatus("Error: No SceneGenerator");
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to process scene response: {e.Message}");
            UpdateStatus("Error: Invalid response");
        }
    }

    #endregion

    #region Save/Load Support

    /// <summary>
    /// Gets the current generation state for saving.
    /// </summary>
    public SaveData GetCurrentState()
    {
        return new SaveData
        {
            mode = this.mode,
            roomData = this.currentRoom,
            sceneData = this.currentScene,
            terrainData = this.currentTerrain
        };
    }

    /// <summary>
    /// Restores generation state from save data and regenerates the world.
    /// </summary>
    public void RestoreState(SaveData data)
    {
        this.mode = data.mode;
        this.currentRoom = data.roomData;
        this.currentScene = data.sceneData;
        this.currentTerrain = data.terrainData;

        RegenerateFromCurrentState();
        UpdateStatus($"Loaded: {data.saveName}");
    }

    /// <summary>
    /// Regenerates the world from the current stored state.
    /// </summary>
    private void RegenerateFromCurrentState()
    {
        switch (mode)
        {
            case AIGenerationMode.Terrain:
                if (currentTerrain != null && voxelChunk != null)
                {
                    ApplyParametersToChunk(currentTerrain);
                    voxelChunk.generationMode = VoxelChunk.GenerationMode.Terrain;
                    voxelChunk.RegenerateWorld();
                }
                break;

            case AIGenerationMode.Room:
                if (currentRoom != null && roomGenerator != null)
                {
                    if (voxelChunk != null)
                        voxelChunk.generationMode = VoxelChunk.GenerationMode.Room;
                    roomGenerator.GenerateRoom(currentRoom);
                }
                break;

            case AIGenerationMode.Scene:
                if (currentScene != null && sceneGenerator != null)
                {
                    if (voxelChunk != null)
                        voxelChunk.generationMode = VoxelChunk.GenerationMode.Scene;
                    sceneGenerator.GenerateScene(currentScene);
                }
                break;
        }
    }

    #endregion

}

// JSON data structures for API communication
[Serializable]
public class ClaudeResponse
{
    public ContentItem[] content;
}

[Serializable]
public class ContentItem
{
    public string type;
    public string text;
}

[Serializable]
public class WorldParameters
{
    public float noiseScale;
    public int maxTerrainHeight;
    public int octaves;
    public float persistence;
    public float lacunarity;
    public int waterLevel;
    public float treeDensity;
    public float rockDensity;
    public bool generateCaves;
    public float caveThreshold;
    public int minTreeHeight;
    public int maxTreeHeight;
}
