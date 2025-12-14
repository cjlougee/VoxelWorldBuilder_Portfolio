using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Settings for terrain generation.
/// </summary>
[System.Serializable]
public class TerrainSettings
{
    [Header("Noise")]
    public float noiseScale = 0.1f;
    public int maxTerrainHeight = 8;
    public int octaves = 3;
    public float persistence = 0.5f;
    public float lacunarity = 2f;
    public int seed = 0;
    public bool useRandomSeed = false;

    [Header("Caves")]
    public bool generateCaves = true;
    public float caveFrequency = 0.05f;
    public float caveThreshold = 0.5f;

    [Header("Water")]
    public bool generateWater = true;
    public int waterLevel = 4;

    [Header("Trees")]
    public bool generateTrees = true;
    public float treeDensity = 0.02f;
    public int minTreeHeight = 4;
    public int maxTreeHeight = 7;

    [Header("Rocks")]
    public bool generateRocks = true;
    public float rockDensity = 0.015f;
}

/// <summary>
/// Generates terrain, caves, water, trees, and rocks into VoxelData.
/// </summary>
public class TerrainGenerator
{
    private TerrainSettings settings;
    private VoxelData data;
    private List<TerrainFeatureHint> features;
    private List<Vector2Int> clearingZones = new List<Vector2Int>();

    public void Generate(VoxelData data, TerrainSettings settings)
    {
        Generate(data, settings, null);
    }

    /// <summary>
    /// Generate terrain with optional feature hints.
    /// </summary>
    public void Generate(VoxelData data, TerrainSettings settings, List<TerrainFeatureHint> features)
    {
        this.data = data;
        this.settings = settings;
        this.features = features ?? new List<TerrainFeatureHint>();
        this.clearingZones.Clear();

        // Pre-calculate clearing zones from features
        if (this.features != null)
        {
            foreach (var feature in this.features)
            {
                if (feature.type == "clearing")
                {
                    Vector2Int center = GetFeatureCenter(feature.location);
                    clearingZones.Add(center);
                }
            }
        }

        if (settings.useRandomSeed)
        {
            settings.seed = Random.Range(0, 10000);
            Debug.Log($"Using random seed: {settings.seed}");
        }

        GenerateTerrain();
        GenerateWater();
        GenerateStructures();

        Debug.Log("Terrain generated with caves, biomes, water, and structures");
    }

    /// <summary>
    /// Get the center position for a feature based on location string.
    /// </summary>
    private Vector2Int GetFeatureCenter(string location)
    {
        int centerX = data.Width / 2;
        int centerZ = data.Depth / 2;
        int offsetX = data.Width / 4;
        int offsetZ = data.Depth / 4;

        switch (location?.ToLower())
        {
            case "north": return new Vector2Int(centerX, centerZ + offsetZ);
            case "south": return new Vector2Int(centerX, centerZ - offsetZ);
            case "east": return new Vector2Int(centerX + offsetX, centerZ);
            case "west": return new Vector2Int(centerX - offsetX, centerZ);
            case "northeast": return new Vector2Int(centerX + offsetX, centerZ + offsetZ);
            case "northwest": return new Vector2Int(centerX - offsetX, centerZ + offsetZ);
            case "southeast": return new Vector2Int(centerX + offsetX, centerZ - offsetZ);
            case "southwest": return new Vector2Int(centerX - offsetX, centerZ - offsetZ);
            case "center":
            default: return new Vector2Int(centerX, centerZ);
        }
    }

    /// <summary>
    /// Apply feature hints to modify terrain noise at a position.
    /// </summary>
    private float ApplyFeatureHints(float baseNoise, int x, int z)
    {
        if (features == null || features.Count == 0)
            return baseNoise;

        float modified = baseNoise;
        float featureRadius = Mathf.Min(data.Width, data.Depth) * 0.3f;

        foreach (var feature in features)
        {
            Vector2Int featureCenter = GetFeatureCenter(feature.location);
            float distance = Vector2.Distance(new Vector2(x, z), new Vector2(featureCenter.x, featureCenter.y));

            // Smooth falloff based on distance
            float influence = Mathf.Max(0, 1f - (distance / featureRadius));
            influence = influence * influence; // Quadratic falloff
            influence *= feature.intensity;

            switch (feature.type?.ToLower())
            {
                case "lake":
                    // Lower terrain to create depression that fills with water
                    modified -= influence * 0.5f;
                    break;
                case "hill":
                    // Raise terrain
                    modified += influence * 0.4f;
                    break;
                case "valley":
                    // Lower terrain
                    modified -= influence * 0.3f;
                    break;
                case "clearing":
                    // Slight flattening toward average
                    modified = Mathf.Lerp(modified, 0.5f, influence * 0.3f);
                    break;
            }
        }

        return Mathf.Clamp01(modified);
    }

    /// <summary>
    /// Check if a position is in a clearing zone (no trees should spawn).
    /// </summary>
    private bool IsInClearingZone(int x, int z)
    {
        float clearingRadius = Mathf.Min(data.Width, data.Depth) * 0.25f;

        foreach (var center in clearingZones)
        {
            float distance = Vector2.Distance(new Vector2(x, z), new Vector2(center.x, center.y));
            if (distance < clearingRadius)
                return true;
        }
        return false;
    }

    private void GenerateTerrain()
    {
        for (int x = 0; x < data.Width; x++)
        {
            for (int z = 0; z < data.Depth; z++)
            {
                float noiseValue = GenerateOctaveNoise(x, z);
                noiseValue = ApplyFeatureHints(noiseValue, x, z);
                int terrainHeight = Mathf.RoundToInt(noiseValue * settings.maxTerrainHeight);
                terrainHeight = Mathf.Min(terrainHeight, data.Height - 1);

                // Store terrain height for structure placement
                data.SetHeightMap(x, z, terrainHeight);

                // Biome noise for variation
                float biomeNoise = Mathf.PerlinNoise(
                    (x + settings.seed) * 0.03f,
                    (z + settings.seed) * 0.03f
                );

                for (int y = 0; y < data.Height; y++)
                {
                    if (y > terrainHeight)
                    {
                        data.Set(x, y, z, BlockType.Air);
                    }
                    else
                    {
                        // Check for caves
                        if (IsCaveAt(x, y, z))
                        {
                            data.Set(x, y, z, BlockType.Air);
                        }
                        else if (y == terrainHeight)
                        {
                            // Surface layer - biome dependent
                            if (biomeNoise < 0.3f)
                                data.Set(x, y, z, BlockType.Sand);
                            else if (biomeNoise < 0.7f)
                                data.Set(x, y, z, BlockType.Grass);
                            else
                                data.Set(x, y, z, BlockType.Stone);
                        }
                        else if (y > terrainHeight - 3)
                        {
                            data.Set(x, y, z, BlockType.Dirt);
                        }
                        else
                        {
                            data.Set(x, y, z, BlockType.Stone);
                        }
                    }
                }
            }
        }
    }

    private float GenerateOctaveNoise(float x, float z)
    {
        float total = 0f;
        float frequency = settings.noiseScale;
        float amplitude = 1f;
        float maxValue = 0f;

        for (int i = 0; i < settings.octaves; i++)
        {
            float sampleX = (x + settings.seed) * frequency;
            float sampleZ = (z + settings.seed) * frequency;

            float noiseValue = Mathf.PerlinNoise(sampleX, sampleZ);
            noiseValue = noiseValue * 2f - 1f;

            total += noiseValue * amplitude;
            maxValue += amplitude;

            amplitude *= settings.persistence;
            frequency *= settings.lacunarity;
        }

        return (total / maxValue) * 0.5f + 0.5f;
    }

    private bool IsCaveAt(int x, int y, int z)
    {
        if (!settings.generateCaves) return false;

        // Don't generate caves in top layers or bottom
        if (y > settings.maxTerrainHeight - 2 || y < 1) return false;

        // 3D noise approximation
        float noise1 = Mathf.PerlinNoise(
            (x + settings.seed) * settings.caveFrequency,
            (y + settings.seed) * settings.caveFrequency
        );
        float noise2 = Mathf.PerlinNoise(
            (z + settings.seed) * settings.caveFrequency,
            (y + settings.seed * 2) * settings.caveFrequency
        );

        float caveNoise = (noise1 + noise2) / 2f;
        return caveNoise > settings.caveThreshold;
    }

    private void GenerateWater()
    {
        if (!settings.generateWater) return;

        for (int x = 0; x < data.Width; x++)
        {
            for (int z = 0; z < data.Depth; z++)
            {
                for (int y = 0; y <= settings.waterLevel; y++)
                {
                    if (data.IsAir(x, y, z))
                    {
                        data.Set(x, y, z, BlockType.Water);
                    }
                }
            }
        }

        Debug.Log($"Water generated at level {settings.waterLevel}");
    }

    private void GenerateStructures()
    {
        if (settings.generateTrees)
        {
            for (int x = 1; x < data.Width - 1; x++)
            {
                for (int z = 1; z < data.Depth - 1; z++)
                {
                    // Skip clearing zones
                    if (IsInClearingZone(x, z))
                        continue;

                    if (Random.value <= settings.treeDensity)
                    {
                        int surfaceHeight = data.GetHeightMap(x, z);
                        if (IsValidTreeLocation(x, surfaceHeight, z))
                        {
                            PlaceTree(x, surfaceHeight + 1, z);
                        }
                    }
                }
            }
        }

        if (settings.generateRocks)
        {
            for (int x = 1; x < data.Width - 1; x++)
            {
                for (int z = 1; z < data.Depth - 1; z++)
                {
                    // Skip clearing zones
                    if (IsInClearingZone(x, z))
                        continue;

                    if (Random.value <= settings.rockDensity)
                    {
                        int surfaceHeight = data.GetHeightMap(x, z);
                        if (IsValidRockLocation(x, surfaceHeight, z))
                        {
                            PlaceRock(x, surfaceHeight + 1, z);
                        }
                    }
                }
            }
        }

        Debug.Log("Structures generated");
    }

    private bool IsValidTreeLocation(int x, int y, int z)
    {
        if (x < 1 || x >= data.Width - 1 || z < 1 || z >= data.Depth - 1)
            return false;

        if (y + settings.maxTreeHeight >= data.Height)
            return false;

        BlockType groundBlock = data.GetBlockType(x, y, z);
        if (groundBlock != BlockType.Grass && groundBlock != BlockType.Dirt)
            return false;

        // Check flatness
        int baseHeight = y;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dz = -1; dz <= 1; dz++)
            {
                int neighborHeight = data.GetHeightMap(x + dx, z + dz);
                if (Mathf.Abs(neighborHeight - baseHeight) > 2)
                    return false;
            }
        }

        return true;
    }

    private bool IsValidRockLocation(int x, int y, int z)
    {
        if (x < 1 || x >= data.Width - 1 || z < 1 || z >= data.Depth - 1)
            return false;

        if (y >= data.Height - 2)
            return false;

        BlockType groundBlock = data.GetBlockType(x, y, z);
        return groundBlock != BlockType.Water && groundBlock != BlockType.Air;
    }

    private void PlaceTree(int x, int y, int z)
    {
        int treeHeight = Random.Range(settings.minTreeHeight, settings.maxTreeHeight + 1);
        float treeStyle = Random.value;

        if (treeStyle < 0.5f)
            PlaceStandardTree(x, y, z, treeHeight);
        else if (treeStyle < 0.8f)
            PlacePineTree(x, y, z, treeHeight);
        else
            PlaceOakTree(x, y, z, treeHeight);
    }

    private void PlaceStandardTree(int x, int y, int z, int height)
    {
        // Trunk
        for (int dy = 0; dy < height; dy++)
        {
            data.Set(x, y + dy, z, BlockType.Wood);
        }

        // Spherical leaves
        int leavesY = y + height;
        int leavesRadius = 2;

        for (int dx = -leavesRadius; dx <= leavesRadius; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dz = -leavesRadius; dz <= leavesRadius; dz++)
                {
                    float distance = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (distance <= leavesRadius + 0.5f)
                    {
                        int leafX = x + dx;
                        int leafY = leavesY + dy;
                        int leafZ = z + dz;

                        if (data.IsInBounds(leafX, leafY, leafZ) && data.IsAir(leafX, leafY, leafZ))
                        {
                            data.Set(leafX, leafY, leafZ, BlockType.Leaves);
                        }
                    }
                }
            }
        }
    }

    private void PlacePineTree(int x, int y, int z, int height)
    {
        // Trunk
        for (int dy = 0; dy < height; dy++)
        {
            data.Set(x, y + dy, z, BlockType.Wood);
        }

        // Conical leaves
        for (int dy = 0; dy < height - 1; dy++)
        {
            int radius = Mathf.Max(1, (height - dy) / 2);
            int currentY = y + dy + 1;

            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dz = -radius; dz <= radius; dz++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dz) <= radius)
                    {
                        int leafX = x + dx;
                        int leafZ = z + dz;

                        if (data.IsInBounds(leafX, currentY, leafZ) && data.IsAir(leafX, currentY, leafZ))
                        {
                            data.Set(leafX, currentY, leafZ, BlockType.Leaves);
                        }
                    }
                }
            }
        }
    }

    private void PlaceOakTree(int x, int y, int z, int height)
    {
        // Trunk
        for (int dy = 0; dy < height; dy++)
        {
            data.Set(x, y + dy, z, BlockType.Wood);
        }

        // Wide flat canopy
        int leavesY = y + height;
        int leavesRadius = 3;

        for (int dx = -leavesRadius; dx <= leavesRadius; dx++)
        {
            for (int dy = -1; dy <= 0; dy++)
            {
                for (int dz = -leavesRadius; dz <= leavesRadius; dz++)
                {
                    float distance = Mathf.Sqrt(dx * dx + dz * dz);
                    if (distance <= leavesRadius)
                    {
                        int leafX = x + dx;
                        int leafY = leavesY + dy;
                        int leafZ = z + dz;

                        if (data.IsInBounds(leafX, leafY, leafZ) && data.IsAir(leafX, leafY, leafZ))
                        {
                            data.Set(leafX, leafY, leafZ, BlockType.Leaves);
                        }
                    }
                }
            }
        }
    }

    private void PlaceRock(int x, int y, int z)
    {
        int rockSize = Random.Range(1, 3);

        for (int dx = -rockSize; dx <= rockSize; dx++)
        {
            for (int dy = 0; dy <= rockSize; dy++)
            {
                for (int dz = -rockSize; dz <= rockSize; dz++)
                {
                    float distance = Mathf.Sqrt(dx * dx + dy * dy * 0.5f + dz * dz);

                    if (distance <= rockSize && Random.value > 0.3f)
                    {
                        int rockX = x + dx;
                        int rockY = y + dy;
                        int rockZ = z + dz;

                        if (data.IsInBounds(rockX, rockY, rockZ) && data.IsAir(rockX, rockY, rockZ))
                        {
                            data.Set(rockX, rockY, rockZ, BlockType.Rock);
                        }
                    }
                }
            }
        }
    }
}
