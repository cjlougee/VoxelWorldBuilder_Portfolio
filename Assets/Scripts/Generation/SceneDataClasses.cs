using System;
using System.Collections.Generic;

/// <summary>
/// Root scene description containing terrain and structures.
/// </summary>
[Serializable]
public class SceneDescription
{
    public TerrainConfig terrain;
    public List<StructurePlacement> structures;
}

/// <summary>
/// Terrain configuration with feature hints.
/// </summary>
[Serializable]
public class TerrainConfig
{
    // Core terrain settings
    public float noiseScale = 0.1f;
    public int maxTerrainHeight = 8;
    public int octaves = 3;
    public float persistence = 0.5f;
    public float lacunarity = 2f;
    public int seed = 0;
    public bool useRandomSeed = false;

    // Caves
    public bool generateCaves = true;
    public float caveFrequency = 0.05f;
    public float caveThreshold = 0.5f;

    // Water
    public bool generateWater = true;
    public int waterLevel = 4;

    // Trees
    public bool generateTrees = true;
    public float treeDensity = 0.02f;
    public int minTreeHeight = 4;
    public int maxTreeHeight = 7;

    // Rocks
    public bool generateRocks = true;
    public float rockDensity = 0.015f;

    // Feature hints for terrain shaping
    public List<TerrainFeatureHint> features;

    /// <summary>
    /// Convert to TerrainSettings for the generator.
    /// </summary>
    public TerrainSettings ToTerrainSettings()
    {
        return new TerrainSettings
        {
            noiseScale = this.noiseScale,
            maxTerrainHeight = this.maxTerrainHeight,
            octaves = this.octaves,
            persistence = this.persistence,
            lacunarity = this.lacunarity,
            seed = this.seed,
            useRandomSeed = this.useRandomSeed,
            generateCaves = this.generateCaves,
            caveFrequency = this.caveFrequency,
            caveThreshold = this.caveThreshold,
            generateWater = this.generateWater,
            waterLevel = this.waterLevel,
            generateTrees = this.generateTrees,
            treeDensity = this.treeDensity,
            minTreeHeight = this.minTreeHeight,
            maxTreeHeight = this.maxTreeHeight,
            generateRocks = this.generateRocks,
            rockDensity = this.rockDensity
        };
    }
}

/// <summary>
/// Hint for terrain feature generation (lake, hill, clearing, etc.)
/// </summary>
[Serializable]
public class TerrainFeatureHint
{
    public string type;      // "lake", "hill", "clearing", "valley"
    public string location;  // "north", "south", "east", "west", "center", "northeast", etc.
    public float intensity;  // 0.0-1.0, how pronounced the feature is
}

/// <summary>
/// Structure placement in a scene.
/// </summary>
[Serializable]
public class StructurePlacement
{
    public string type;              // "cabin", "tower", "dungeon_entrance", etc.
    public PlacementHint placement;  // Where to place it
    public int rotation;             // 0, 90, 180, 270
    public RoomDescription interior; // The room definition (reuse existing)
}

/// <summary>
/// Hint for where to place a structure.
/// </summary>
[Serializable]
public class PlacementHint
{
    public string constraint;  // "near_water", "on_hill", "in_clearing", "at_coordinates"
    public string preference;  // "north", "south", "east", "west", "center", etc.
    public int x;              // Optional explicit X coordinate
    public int z;              // Optional explicit Z coordinate
}
