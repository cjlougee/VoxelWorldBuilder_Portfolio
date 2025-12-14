using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// View modes for room visualization (cutaway views).
/// </summary>
public enum RoomViewMode
{
    Full,           // Everything visible (default)
    NoCeiling,      // Ceiling hidden
    Cutaway,        // Ceiling + south wall + east wall hidden (3/4 view)
    WallsHidden     // All walls + ceiling hidden
}

/// <summary>
/// Main voxel chunk component. Orchestrates terrain generation and mesh building.
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class VoxelChunk : MonoBehaviour
{
    [Header("Chunk Settings")]
    public int chunkWidth = 128;
    public int chunkHeight = 32;
    public int chunkDepth = 128;
    public float voxelSize = 1f;

    [Header("Generation Mode")]
    public GenerationMode generationMode = GenerationMode.Scene;

    public enum GenerationMode
    {
        Terrain,
        Room,
        Scene
    }

    [Header("Terrain Settings")]
    public TerrainSettings terrainSettings = new TerrainSettings();

    [Header("Block Colors")]
    public BlockColorConfig colorConfig = new BlockColorConfig();

    [Header("Room View")]
    public RoomViewMode viewMode = RoomViewMode.Full;
    
    // Support for multiple room bounds (e.g. for scenes)
    [System.Serializable]
    public struct RoomBounds
    {
        public int x, y, z;
        public int width, depth, height;

        public RoomBounds(int x, int y, int z, int width, int depth, int height)
        {
            this.x = x; this.y = y; this.z = z;
            this.width = width; this.depth = depth; this.height = height;
        }
    }

    private List<RoomBounds> roomBoundsList = new List<RoomBounds>();

    // Backward compatibility - expose terrain settings as direct fields
    public float noiseScale { get => terrainSettings.noiseScale; set => terrainSettings.noiseScale = value; }
    public int maxTerrainHeight { get => terrainSettings.maxTerrainHeight; set => terrainSettings.maxTerrainHeight = value; }
    public int octaves { get => terrainSettings.octaves; set => terrainSettings.octaves = value; }
    public float persistence { get => terrainSettings.persistence; set => terrainSettings.persistence = value; }
    public float lacunarity { get => terrainSettings.lacunarity; set => terrainSettings.lacunarity = value; }
    public int seed { get => terrainSettings.seed; set => terrainSettings.seed = value; }
    public bool useRandomSeed { get => terrainSettings.useRandomSeed; set => terrainSettings.useRandomSeed = value; }
    public bool generateCaves { get => terrainSettings.generateCaves; set => terrainSettings.generateCaves = value; }
    public float caveFrequency { get => terrainSettings.caveFrequency; set => terrainSettings.caveFrequency = value; }
    public float caveThreshold { get => terrainSettings.caveThreshold; set => terrainSettings.caveThreshold = value; }
    public bool generateWater { get => terrainSettings.generateWater; set => terrainSettings.generateWater = value; }
    public int waterLevel { get => terrainSettings.waterLevel; set => terrainSettings.waterLevel = value; }
    public bool generateTrees { get => terrainSettings.generateTrees; set => terrainSettings.generateTrees = value; }
    public float treeDensity { get => terrainSettings.treeDensity; set => terrainSettings.treeDensity = value; }
    public int minTreeHeight { get => terrainSettings.minTreeHeight; set => terrainSettings.minTreeHeight = value; }
    public int maxTreeHeight { get => terrainSettings.maxTreeHeight; set => terrainSettings.maxTreeHeight = value; }
    public bool generateRocks { get => terrainSettings.generateRocks; set => terrainSettings.generateRocks = value; }
    public float rockDensity { get => terrainSettings.rockDensity; set => terrainSettings.rockDensity = value; }

    // Internal components
    private VoxelData voxelData;
    private VoxelMeshBuilder meshBuilder;
    private TerrainGenerator terrainGenerator;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    void Awake()
    {
        Services.Register(this);
    }

    void Start()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        // Set up material
        Material mat = new Material(Shader.Find("Particles/Standard Unlit"));
        meshRenderer.material = mat;

        // Initialize components
        voxelData = new VoxelData(chunkWidth, chunkHeight, chunkDepth);
        meshBuilder = new VoxelMeshBuilder(voxelSize);
        terrainGenerator = new TerrainGenerator();

        // Generate initial world
        if (generationMode == GenerationMode.Terrain)
        {
            terrainGenerator.Generate(voxelData, terrainSettings);
        }

        RebuildMesh();
    }

    void Update()
    {
        // Don't process hotkeys if typing in input field
        if (InputFocusHelper.IsInputFieldFocused()) return;

        // Space to regenerate (debug) - Only in Overview mode
        if (Services.Get<PlayModeManager>().currentMode == PlayModeManager.CameraMode.Overview && Input.GetKeyDown(KeyCode.Space))
        {
            RegenerateWorld();
        }
    }

    /// <summary>
    /// Regenerates terrain with current settings.
    /// </summary>
    public void RegenerateWorld()
    {
        Debug.Log("Regenerating world...");

        EnsureInitialized();

        if (generationMode == GenerationMode.Terrain)
        {
            voxelData.Resize(chunkWidth, chunkHeight, chunkDepth);
            terrainGenerator.Generate(voxelData, terrainSettings);
        }

        RebuildMesh();
    }

    /// <summary>
    /// Rebuilds mesh without regenerating voxel data.
    /// </summary>
    public void RebuildMesh()
    {
        EnsureInitialized();

        Mesh mesh = meshBuilder.BuildMesh(voxelData, colorConfig, viewMode, roomBoundsList);
        meshFilter.mesh = mesh;

        // Update mesh collider for first-person collision
        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null)
        {
            meshCollider = gameObject.AddComponent<MeshCollider>();
        }
        meshCollider.sharedMesh = mesh;

        Debug.Log($"Mesh rebuilt: {mesh.vertexCount} vertices, viewMode: {viewMode}");
    }

    /// <summary>
    /// Cycles to the next view mode and rebuilds the mesh.
    /// </summary>
    public void CycleViewMode()
    {
        viewMode = (RoomViewMode)(((int)viewMode + 1) % 4);
        RebuildMesh();
        Debug.Log($"View mode changed to: {viewMode}");
    }

    /// <summary>
    /// Sets the room dimensions for cutaway view calculations (clears any existing bounds).
    /// </summary>
    public void SetRoomDimensions(int width, int depth, int height, int offsetX = 0, int offsetY = 0, int offsetZ = 0)
    {
        roomBoundsList.Clear();
        AddRoomBounds(width, depth, height, offsetX, offsetY, offsetZ);
    }

    /// <summary>
    /// Adds a room boundary for cutaway view calculations.
    /// </summary>
    public void AddRoomBounds(int width, int depth, int height, int offsetX = 0, int offsetY = 0, int offsetZ = 0)
    {
        roomBoundsList.Add(new RoomBounds(offsetX, offsetY, offsetZ, width, depth, height));
    }

    /// <summary>
    /// Clears all room bounds.
    /// </summary>
    public void ClearRoomBounds()
    {
        roomBoundsList.Clear();
    }

    /// <summary>
    /// Clears all voxel data. Used by RoomGenerator before generating a room.
    /// </summary>
    public void ClearVoxelData()
    {
        EnsureInitialized();
        voxelData.Resize(chunkWidth, chunkHeight, chunkDepth);
        Debug.Log($"Voxel data cleared: {chunkWidth}x{chunkHeight}x{chunkDepth}");
    }

    /// <summary>
    /// Sets a single voxel. Used by RoomGenerator.
    /// </summary>
    public void SetVoxelDirect(int x, int y, int z, int blockType)
    {
        EnsureInitialized();
        voxelData.Set(x, y, z, blockType);
    }

    /// <summary>
    /// Gets a voxel block type.
    /// </summary>
    public int GetVoxel(int x, int y, int z)
    {
        EnsureInitialized();
        return voxelData.Get(x, y, z);
    }

    /// <summary>
    /// Provides direct access to voxel data for advanced operations.
    /// </summary>
    public VoxelData GetVoxelData()
    {
        EnsureInitialized();
        return voxelData;
    }

    private void EnsureInitialized()
    {
        if (voxelData == null)
            voxelData = new VoxelData(chunkWidth, chunkHeight, chunkDepth);

        if (meshBuilder == null)
            meshBuilder = new VoxelMeshBuilder(voxelSize);

        if (terrainGenerator == null)
            terrainGenerator = new TerrainGenerator();

        if (meshFilter == null)
            meshFilter = GetComponent<MeshFilter>();
    }
}
