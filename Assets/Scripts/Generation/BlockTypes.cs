using UnityEngine;

/// <summary>
/// Shared block type definitions used by all voxel generation systems.
/// </summary>
public enum BlockType
{
    // === Terrain blocks (0-9) ===
    Air = 0,
    Stone = 1,
    Dirt = 2,
    Grass = 3,
    Sand = 4,
    Water = 5,
    Wood = 6,
    Leaves = 7,
    Rock = 8,

    // === Room/Building blocks (10-49) ===

    // Wall materials (10-19)
    WallStone = 10,
    WallBrick = 11,
    WallPlaster = 12,
    WallWoodPanels = 13,

    // Floor materials (20-29)
    FloorWoodLight = 20,
    FloorWoodDark = 21,
    FloorStone = 22,
    FloorTile = 23,
    FloorCarpet = 24,

    // Furniture blocks (30-39)
    FurnitureWoodLight = 30,
    FurnitureWoodDark = 31,
    FurnitureFabric = 32,
    FurnitureMetal = 33,
    FurnitureGlass = 34,

    // Lighting/Effects (40-49)
    Fireplace = 40,
    FireEmbers = 41,
    Torch = 42,
    Candle = 43
}

/// <summary>
/// Configuration for block colors. Attach to VoxelChunk or use as ScriptableObject.
/// </summary>
[System.Serializable]
public class BlockColorConfig
{
    [Header("Terrain Colors")]
    public Color grassColor = new Color(0.3f, 0.8f, 0.3f);
    public Color dirtColor = new Color(0.6f, 0.4f, 0.2f);
    public Color stoneColor = new Color(0.5f, 0.5f, 0.5f);
    public Color sandColor = new Color(0.9f, 0.85f, 0.6f);
    public Color waterColor = new Color(0.2f, 0.4f, 0.8f, 0.7f);
    public Color woodColor = new Color(0.4f, 0.25f, 0.1f);
    public Color leavesColor = new Color(0.2f, 0.6f, 0.2f);
    public Color rockColor = new Color(0.4f, 0.4f, 0.4f);

    [Header("Wall Colors")]
    public Color wallStoneColor = new Color(0.45f, 0.43f, 0.42f);
    public Color wallBrickColor = new Color(0.6f, 0.3f, 0.25f);
    public Color wallPlasterColor = new Color(0.9f, 0.88f, 0.85f);
    public Color wallWoodPanelsColor = new Color(0.5f, 0.35f, 0.2f);

    [Header("Floor Colors")]
    public Color floorWoodLightColor = new Color(0.7f, 0.55f, 0.35f);
    public Color floorWoodDarkColor = new Color(0.35f, 0.25f, 0.15f);
    public Color floorStoneColor = new Color(0.5f, 0.48f, 0.45f);
    public Color floorTileColor = new Color(0.8f, 0.75f, 0.7f);
    public Color floorCarpetColor = new Color(0.5f, 0.2f, 0.2f);

    [Header("Furniture Colors")]
    public Color furnitureWoodLightColor = new Color(0.65f, 0.5f, 0.3f);
    public Color furnitureWoodDarkColor = new Color(0.3f, 0.2f, 0.1f);
    public Color furnitureFabricColor = new Color(0.6f, 0.25f, 0.25f);
    public Color furnitureMetalColor = new Color(0.4f, 0.4f, 0.45f);
    public Color furnitureGlassColor = new Color(0.7f, 0.85f, 0.9f, 0.5f);

    [Header("Effect Colors")]
    public Color fireplaceColor = new Color(0.3f, 0.28f, 0.25f);
    public Color fireEmbersColor = new Color(1f, 0.4f, 0.1f);
    public Color torchColor = new Color(0.9f, 0.7f, 0.3f);
    public Color candleColor = new Color(0.95f, 0.9f, 0.7f);

    /// <summary>
    /// Gets the color for a block type with optional random variation.
    /// </summary>
    public Color GetColor(BlockType blockType, bool applyVariation = true)
    {
        Color baseColor = GetBaseColor(blockType);

        if (applyVariation)
        {
            float variation = Random.Range(0.9f, 1.1f);
            return baseColor * variation;
        }

        return baseColor;
    }

    /// <summary>
    /// Gets the color for a block type with deterministic position-based variation.
    /// This ensures colors stay consistent across mesh rebuilds.
    /// </summary>
    public Color GetColor(BlockType blockType, int x, int y, int z)
    {
        Color baseColor = GetBaseColor(blockType);

        // Deterministic variation based on position using hash
        int hash = x * 73856093 ^ y * 19349663 ^ z * 83492791;
        float variation = 0.9f + (Mathf.Abs(hash) % 1000) / 5000f;  // Range: 0.9 to 1.1

        return baseColor * variation;
    }

    /// <summary>
    /// Gets the base color for a block type without any variation.
    /// </summary>
    private Color GetBaseColor(BlockType blockType)
    {
        return blockType switch
        {
            BlockType.Grass => grassColor,
            BlockType.Dirt => dirtColor,
            BlockType.Stone => stoneColor,
            BlockType.Sand => sandColor,
            BlockType.Water => waterColor,
            BlockType.Wood => woodColor,
            BlockType.Leaves => leavesColor,
            BlockType.Rock => rockColor,

            BlockType.WallStone => wallStoneColor,
            BlockType.WallBrick => wallBrickColor,
            BlockType.WallPlaster => wallPlasterColor,
            BlockType.WallWoodPanels => wallWoodPanelsColor,

            BlockType.FloorWoodLight => floorWoodLightColor,
            BlockType.FloorWoodDark => floorWoodDarkColor,
            BlockType.FloorStone => floorStoneColor,
            BlockType.FloorTile => floorTileColor,
            BlockType.FloorCarpet => floorCarpetColor,

            BlockType.FurnitureWoodLight => furnitureWoodLightColor,
            BlockType.FurnitureWoodDark => furnitureWoodDarkColor,
            BlockType.FurnitureFabric => furnitureFabricColor,
            BlockType.FurnitureMetal => furnitureMetalColor,
            BlockType.FurnitureGlass => furnitureGlassColor,

            BlockType.Fireplace => fireplaceColor,
            BlockType.FireEmbers => fireEmbersColor,
            BlockType.Torch => torchColor,
            BlockType.Candle => candleColor,

            _ => Color.white
        };
    }
}
