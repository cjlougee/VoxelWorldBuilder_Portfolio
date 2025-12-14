using UnityEngine;

/// <summary>
/// Handles structure placement in terrain, including location finding,
/// vegetation clearing, and foundation preparation.
/// </summary>
public class StructurePlacer
{
    private VoxelData data;

    public StructurePlacer(VoxelData data)
    {
        this.data = data;
    }

    /// <summary>
    /// Find a suitable location for a structure based on placement hints.
    /// </summary>
    public Vector3Int FindLocation(PlacementHint hint, int structureWidth, int structureDepth)
    {
        if (hint == null)
        {
            return FindByPreference("center", structureWidth, structureDepth);
        }

        // Explicit coordinates take priority
        if (hint.constraint == "at_coordinates" && (hint.x > 0 || hint.z > 0))
        {
            int y = CalculateFoundationLevel(hint.x, hint.z, structureWidth, structureDepth);
            return new Vector3Int(hint.x, y, hint.z);
        }

        switch (hint.constraint?.ToLower())
        {
            case "near_water":
                return FindNearWater(hint.preference, structureWidth, structureDepth);
            case "on_hill":
                return FindOnHill(hint.preference, structureWidth, structureDepth);
            case "in_clearing":
                return FindInClearing(hint.preference, structureWidth, structureDepth);
            default:
                return FindByPreference(hint.preference, structureWidth, structureDepth);
        }
    }

    /// <summary>
    /// Find a position based on directional preference.
    /// </summary>
    private Vector3Int FindByPreference(string preference, int width, int depth)
    {
        int x, z;
        int margin = Mathf.Max(width, depth) + 2;

        switch (preference?.ToLower())
        {
            case "north":
                x = data.Width / 2 - width / 2;
                z = data.Depth - depth - margin;
                break;
            case "south":
                x = data.Width / 2 - width / 2;
                z = margin;
                break;
            case "east":
                x = data.Width - width - margin;
                z = data.Depth / 2 - depth / 2;
                break;
            case "west":
                x = margin;
                z = data.Depth / 2 - depth / 2;
                break;
            case "northeast":
                x = data.Width - width - margin;
                z = data.Depth - depth - margin;
                break;
            case "northwest":
                x = margin;
                z = data.Depth - depth - margin;
                break;
            case "southeast":
                x = data.Width - width - margin;
                z = margin;
                break;
            case "southwest":
                x = margin;
                z = margin;
                break;
            case "center":
            default:
                x = data.Width / 2 - width / 2;
                z = data.Depth / 2 - depth / 2;
                break;
        }

        // Clamp to valid bounds
        x = Mathf.Clamp(x, 1, data.Width - width - 1);
        z = Mathf.Clamp(z, 1, data.Depth - depth - 1);

        int y = CalculateFoundationLevel(x, z, width, depth);
        return new Vector3Int(x, y, z);
    }

    /// <summary>
    /// Find a position near water.
    /// </summary>
    private Vector3Int FindNearWater(string preference, int width, int depth)
    {
        Vector3Int bestPos = FindByPreference(preference, width, depth);
        int bestScore = -1;

        // Search in the preferred region
        int searchStartX, searchEndX, searchStartZ, searchEndZ;
        GetSearchRegion(preference, width, depth, out searchStartX, out searchEndX, out searchStartZ, out searchEndZ);

        for (int x = searchStartX; x < searchEndX; x += 2)
        {
            for (int z = searchStartZ; z < searchEndZ; z += 2)
            {
                // Check if this position is adjacent to water
                int waterScore = CountAdjacentWater(x, z, width, depth);
                if (waterScore > bestScore)
                {
                    // Check if the position itself is not in water
                    if (!IsInWater(x, z, width, depth))
                    {
                        bestScore = waterScore;
                        int y = CalculateFoundationLevel(x, z, width, depth);
                        bestPos = new Vector3Int(x, y, z);
                    }
                }
            }
        }

        return bestPos;
    }

    /// <summary>
    /// Find a position on elevated terrain.
    /// </summary>
    private Vector3Int FindOnHill(string preference, int width, int depth)
    {
        Vector3Int bestPos = FindByPreference(preference, width, depth);
        int bestHeight = -1;

        int searchStartX, searchEndX, searchStartZ, searchEndZ;
        GetSearchRegion(preference, width, depth, out searchStartX, out searchEndX, out searchStartZ, out searchEndZ);

        for (int x = searchStartX; x < searchEndX; x += 2)
        {
            for (int z = searchStartZ; z < searchEndZ; z += 2)
            {
                int avgHeight = GetAverageHeight(x, z, width, depth);
                if (avgHeight > bestHeight && !IsInWater(x, z, width, depth))
                {
                    bestHeight = avgHeight;
                    int y = CalculateFoundationLevel(x, z, width, depth);
                    bestPos = new Vector3Int(x, y, z);
                }
            }
        }

        return bestPos;
    }

    /// <summary>
    /// Find a position in flat terrain (clearing).
    /// </summary>
    private Vector3Int FindInClearing(string preference, int width, int depth)
    {
        Vector3Int bestPos = FindByPreference(preference, width, depth);
        int bestFlatness = int.MaxValue;

        int searchStartX, searchEndX, searchStartZ, searchEndZ;
        GetSearchRegion(preference, width, depth, out searchStartX, out searchEndX, out searchStartZ, out searchEndZ);

        for (int x = searchStartX; x < searchEndX; x += 2)
        {
            for (int z = searchStartZ; z < searchEndZ; z += 2)
            {
                int flatness = GetHeightVariance(x, z, width, depth);
                if (flatness < bestFlatness && !IsInWater(x, z, width, depth))
                {
                    bestFlatness = flatness;
                    int y = CalculateFoundationLevel(x, z, width, depth);
                    bestPos = new Vector3Int(x, y, z);
                }
            }
        }

        return bestPos;
    }

    /// <summary>
    /// Get the search region based on preference.
    /// </summary>
    private void GetSearchRegion(string preference, int width, int depth,
        out int startX, out int endX, out int startZ, out int endZ)
    {
        int margin = Mathf.Max(width, depth) + 2;

        // Default to full area with margin
        startX = margin;
        endX = data.Width - width - margin;
        startZ = margin;
        endZ = data.Depth - depth - margin;

        int halfWidth = data.Width / 2;
        int halfDepth = data.Depth / 2;

        switch (preference?.ToLower())
        {
            case "north":
                startZ = halfDepth;
                break;
            case "south":
                endZ = halfDepth;
                break;
            case "east":
                startX = halfWidth;
                break;
            case "west":
                endX = halfWidth;
                break;
            case "northeast":
                startX = halfWidth;
                startZ = halfDepth;
                break;
            case "northwest":
                endX = halfWidth;
                startZ = halfDepth;
                break;
            case "southeast":
                startX = halfWidth;
                endZ = halfDepth;
                break;
            case "southwest":
                endX = halfWidth;
                endZ = halfDepth;
                break;
        }

        // Ensure valid bounds
        startX = Mathf.Max(margin, startX);
        endX = Mathf.Min(data.Width - width - margin, endX);
        startZ = Mathf.Max(margin, startZ);
        endZ = Mathf.Min(data.Depth - depth - margin, endZ);
    }

    /// <summary>
    /// Count water blocks adjacent to the structure footprint.
    /// </summary>
    private int CountAdjacentWater(int x, int z, int width, int depth)
    {
        int count = 0;

        // Check perimeter of the footprint
        for (int dx = -1; dx <= width; dx++)
        {
            for (int dz = -1; dz <= depth; dz++)
            {
                // Only check the edge
                if (dx == -1 || dx == width || dz == -1 || dz == depth)
                {
                    int checkX = x + dx;
                    int checkZ = z + dz;

                    if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                    {
                        int height = data.GetHeightMap(checkX, checkZ);
                        for (int y = 0; y <= height + 1; y++)
                        {
                            if (data.GetBlockType(checkX, y, checkZ) == BlockType.Water)
                            {
                                count++;
                                break;
                            }
                        }
                    }
                }
            }
        }

        return count;
    }

    /// <summary>
    /// Check if any part of the footprint is in water.
    /// </summary>
    private bool IsInWater(int x, int z, int width, int depth)
    {
        for (int dx = 0; dx < width; dx++)
        {
            for (int dz = 0; dz < depth; dz++)
            {
                int checkX = x + dx;
                int checkZ = z + dz;

                if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                {
                    int height = data.GetHeightMap(checkX, checkZ);
                    if (data.GetBlockType(checkX, height, checkZ) == BlockType.Water)
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    /// <summary>
    /// Get average terrain height in the footprint.
    /// </summary>
    private int GetAverageHeight(int x, int z, int width, int depth)
    {
        int total = 0;
        int count = 0;

        for (int dx = 0; dx < width; dx++)
        {
            for (int dz = 0; dz < depth; dz++)
            {
                int checkX = x + dx;
                int checkZ = z + dz;

                if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                {
                    total += data.GetHeightMap(checkX, checkZ);
                    count++;
                }
            }
        }

        return count > 0 ? total / count : 0;
    }

    /// <summary>
    /// Get height variance (flatness measure) in the footprint.
    /// </summary>
    private int GetHeightVariance(int x, int z, int width, int depth)
    {
        int min = int.MaxValue;
        int max = int.MinValue;

        for (int dx = 0; dx < width; dx++)
        {
            for (int dz = 0; dz < depth; dz++)
            {
                int checkX = x + dx;
                int checkZ = z + dz;

                if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                {
                    int h = data.GetHeightMap(checkX, checkZ);
                    min = Mathf.Min(min, h);
                    max = Mathf.Max(max, h);
                }
            }
        }

        return max - min;
    }

    /// <summary>
    /// Calculate the foundation level for a structure (highest terrain point + 1).
    /// </summary>
    public int CalculateFoundationLevel(int x, int z, int width, int depth)
    {
        int maxHeight = 0;

        for (int dx = 0; dx < width; dx++)
        {
            for (int dz = 0; dz < depth; dz++)
            {
                int checkX = x + dx;
                int checkZ = z + dz;

                if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                {
                    int h = data.GetHeightMap(checkX, checkZ);
                    maxHeight = Mathf.Max(maxHeight, h);
                }
            }
        }

        return maxHeight + 1;
    }

    /// <summary>
    /// Clear vegetation (trees, rocks, leaves) in the structure footprint.
    /// </summary>
    public void ClearVegetation(int x, int z, int width, int depth, int clearHeight)
    {
        for (int dx = -1; dx <= width; dx++)
        {
            for (int dz = -1; dz <= depth; dz++)
            {
                int checkX = x + dx;
                int checkZ = z + dz;

                if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                {
                    int terrainHeight = data.GetHeightMap(checkX, checkZ);

                    // Clear from terrain surface up to clear height
                    for (int y = terrainHeight; y < clearHeight + 10; y++)
                    {
                        if (y >= 0 && y < data.Height)
                        {
                            BlockType block = data.GetBlockType(checkX, y, checkZ);
                            if (block == BlockType.Wood || block == BlockType.Leaves || block == BlockType.Rock)
                            {
                                data.Set(checkX, y, checkZ, BlockType.Air);
                            }
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Flatten terrain to a target height, filling or removing as needed.
    /// </summary>
    public void FlattenTerrain(int x, int z, int width, int depth, int targetY)
    {
        for (int dx = 0; dx < width; dx++)
        {
            for (int dz = 0; dz < depth; dz++)
            {
                int checkX = x + dx;
                int checkZ = z + dz;

                if (checkX >= 0 && checkX < data.Width && checkZ >= 0 && checkZ < data.Depth)
                {
                    int currentHeight = data.GetHeightMap(checkX, checkZ);

                    // Fill up if below target
                    for (int y = currentHeight + 1; y < targetY; y++)
                    {
                        if (y >= 0 && y < data.Height)
                        {
                            data.Set(checkX, y, checkZ, BlockType.Stone);
                        }
                    }

                    // Clear if above target
                    for (int y = targetY; y <= currentHeight; y++)
                    {
                        if (y >= 0 && y < data.Height)
                        {
                            data.Set(checkX, y, checkZ, BlockType.Air);
                        }
                    }

                    // Update height map
                    data.SetHeightMap(checkX, checkZ, targetY - 1);
                }
            }
        }
    }
}
