using UnityEngine;

/// <summary>
/// Manages voxel data storage and access. Single source of truth for bounds checking.
/// </summary>
[System.Serializable]
public class VoxelData
{
    private int[,,] data;
    private int[,] heightMap;  // Terrain height cache for structure placement

    public int Width { get; private set; }
    public int Height { get; private set; }
    public int Depth { get; private set; }

    public VoxelData(int width, int height, int depth)
    {
        Resize(width, height, depth);
    }

    /// <summary>
    /// Resizes the voxel data array. Clears all existing data.
    /// </summary>
    public void Resize(int width, int height, int depth)
    {
        Width = width;
        Height = height;
        Depth = depth;
        data = new int[width, height, depth];
        heightMap = new int[width, depth];
    }

    /// <summary>
    /// Clears all voxel data to air (0).
    /// </summary>
    public void Clear()
    {
        data = new int[Width, Height, Depth];
        heightMap = new int[Width, Depth];
    }

    /// <summary>
    /// Sets a voxel at the given position. Returns false if out of bounds.
    /// </summary>
    public bool Set(int x, int y, int z, int blockType)
    {
        if (!IsInBounds(x, y, z)) return false;
        data[x, y, z] = blockType;
        return true;
    }

    /// <summary>
    /// Sets a voxel using BlockType enum.
    /// </summary>
    public bool Set(int x, int y, int z, BlockType blockType)
    {
        return Set(x, y, z, (int)blockType);
    }

    /// <summary>
    /// Gets the block type at a position. Returns 0 (Air) if out of bounds.
    /// </summary>
    public int Get(int x, int y, int z)
    {
        if (!IsInBounds(x, y, z)) return 0;
        return data[x, y, z];
    }

    /// <summary>
    /// Gets the block type as enum.
    /// </summary>
    public BlockType GetBlockType(int x, int y, int z)
    {
        return (BlockType)Get(x, y, z);
    }

    /// <summary>
    /// Checks if a position is within bounds.
    /// </summary>
    public bool IsInBounds(int x, int y, int z)
    {
        return x >= 0 && x < Width &&
               y >= 0 && y < Height &&
               z >= 0 && z < Depth;
    }

    /// <summary>
    /// Checks if a position contains air (or is out of bounds).
    /// </summary>
    public bool IsAir(int x, int y, int z)
    {
        if (!IsInBounds(x, y, z)) return true;
        return data[x, y, z] == (int)BlockType.Air;
    }

    /// <summary>
    /// Sets terrain height at X,Z (used for structure placement).
    /// </summary>
    public void SetHeightMap(int x, int z, int height)
    {
        if (x >= 0 && x < Width && z >= 0 && z < Depth)
        {
            heightMap[x, z] = height;
        }
    }

    /// <summary>
    /// Gets terrain height at X,Z.
    /// </summary>
    public int GetHeightMap(int x, int z)
    {
        if (x >= 0 && x < Width && z >= 0 && z < Depth)
        {
            return heightMap[x, z];
        }
        return 0;
    }
}
