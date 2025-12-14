using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Orchestrates combined terrain and structure generation.
/// Generates terrain first, then places structures on/in the terrain.
/// </summary>
public class SceneGenerator : MonoBehaviour
{
    [Header("References")]
    private VoxelChunk voxelChunk;
    private RoomGenerator roomGenerator;

    [Header("Debug")]
    public bool showDebugLogs = true;

    private TerrainGenerator terrainGenerator;
    private StructurePlacer structurePlacer;

    void Awake()
    {
        Services.Register(this);
        terrainGenerator = new TerrainGenerator();
    }

    void Start()
    {
        voxelChunk = Services.Get<VoxelChunk>();
        roomGenerator = Services.Get<RoomGenerator>();
    }

    /// <summary>
    /// Generate a complete scene with terrain and structures.
    /// </summary>
    public void GenerateScene(SceneDescription scene)
    {
        if (voxelChunk == null)
        {
            Debug.LogError("SceneGenerator: VoxelChunk reference is missing!");
            return;
        }

        if (scene == null)
        {
            Debug.LogError("SceneGenerator: SceneDescription is null!");
            return;
        }

        // Calculate required chunk size based on structures
        int requiredWidth = 64;
        int requiredDepth = 64;
        int requiredHeight = 32;

        if (scene.structures != null)
        {
            foreach (var structure in scene.structures)
            {
                if (structure.interior != null)
                {
                    requiredWidth = Mathf.Max(requiredWidth, structure.interior.width + 20);
                    requiredDepth = Mathf.Max(requiredDepth, structure.interior.depth + 20);
                    requiredHeight = Mathf.Max(requiredHeight, structure.interior.height + 15);
                }
            }
        }

        // Ensure chunk is large enough
        voxelChunk.chunkWidth = requiredWidth;
        voxelChunk.chunkDepth = requiredDepth;
        voxelChunk.chunkHeight = requiredHeight;

        // Clear and reinitialize voxel data
        voxelChunk.ClearVoxelData();
        voxelChunk.ClearRoomBounds();
        VoxelData data = voxelChunk.GetVoxelData();

        // Initialize structure placer with the voxel data
        structurePlacer = new StructurePlacer(data);

        // Step 1: Generate terrain with feature hints
        GenerateTerrain(scene, data);

        // Step 2: Place structures
        if (scene.structures != null)
        {
            foreach (var structure in scene.structures)
            {
                PlaceStructure(structure, data);
            }
        }

        // Step 3: Rebuild mesh
        voxelChunk.RebuildMesh();

        if (showDebugLogs)
        {
            Debug.Log($"Scene generated: {requiredWidth}x{requiredDepth}x{requiredHeight}");
        }
    }

    /// <summary>
    /// Generate terrain with feature hints.
    /// </summary>
    private void GenerateTerrain(SceneDescription scene, VoxelData data)
    {
        TerrainSettings settings;
        List<TerrainFeatureHint> features = null;

        if (scene.terrain != null)
        {
            settings = scene.terrain.ToTerrainSettings();
            features = scene.terrain.features;
        }
        else
        {
            // Default terrain settings
            settings = new TerrainSettings();
        }

        // Adjust terrain height based on chunk size
        settings.maxTerrainHeight = Mathf.Min(settings.maxTerrainHeight, data.Height / 3);

        terrainGenerator.Generate(data, settings, features);

        if (showDebugLogs)
        {
            int featureCount = features?.Count ?? 0;
            Debug.Log($"Terrain generated with {featureCount} feature hints");
        }
    }

    /// <summary>
    /// Place a structure in the terrain.
    /// </summary>
    private void PlaceStructure(StructurePlacement structure, VoxelData data)
    {
        if (structure.interior == null)
        {
            Debug.LogWarning($"Structure '{structure.type}' has no interior definition, skipping");
            return;
        }

        RoomDescription room = structure.interior;

        // Calculate structure dimensions (including walls)
        int structureWidth = room.width + 2;
        int structureDepth = room.depth + 2;
        int structureHeight = room.height + 2;

        // Find placement location
        Vector3Int location = structurePlacer.FindLocation(
            structure.placement,
            structureWidth,
            structureDepth
        );

        if (showDebugLogs)
        {
            Debug.Log($"Placing '{structure.type}' at ({location.x}, {location.y}, {location.z})");
        }

        // Clear vegetation in the footprint (with margin)
        structurePlacer.ClearVegetation(
            location.x - 1,
            location.z - 1,
            structureWidth + 2,
            structureDepth + 2,
            location.y + structureHeight
        );

        // Flatten terrain under structure AND 1-block perimeter clearance
        structurePlacer.FlattenTerrain(
            location.x - 1,
            location.z - 1,
            structureWidth + 2,
            structureDepth + 2,
            location.y  // Floor sits at location.y, foundation at location.y - 1
        );

        // Generate the room at the calculated position
        if (roomGenerator != null)
        {
            roomGenerator.GenerateRoomAtPosition(room, data, location.x, location.y, location.z);

            // Add room dimensions to list for cutaway view
            voxelChunk.AddRoomBounds(room.width, room.depth, room.height, location.x, location.y, location.z);
        }
        else
        {
            Debug.LogWarning("RoomGenerator reference is missing, cannot place structure interior");
        }
    }

    /// <summary>
    /// Generate a scene from a JSON string.
    /// </summary>
    public void GenerateSceneFromJson(string json)
    {
        try
        {
            SceneDescription scene = JsonUtility.FromJson<SceneDescription>(json);
            GenerateScene(scene);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"Failed to parse scene JSON: {e.Message}");
        }
    }
}
