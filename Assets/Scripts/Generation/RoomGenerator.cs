using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Generates room interiors into a VoxelChunk based on a RoomDescription.
/// </summary>
public class RoomGenerator : MonoBehaviour
{
    [Header("Target")]
    private VoxelChunk voxelChunk;

    [Header("Debug")]
    public bool showDebugLogs = true;

    void Awake()
    {
        Services.Register(this);
    }

    void Start()
    {
        voxelChunk = Services.Get<VoxelChunk>();
    }

    // Collision detection grid
    private bool[,,] occupancyGrid;
    private int gridWidth, gridHeight, gridDepth;

    // Track placement failures for reporting
    private List<string> placementFailures = new List<string>();

    // Current room dimensions for cutaway view
    public int currentRoomWidth { get; private set; }
    public int currentRoomDepth { get; private set; }
    public int currentRoomHeight { get; private set; }

    // For scene-based generation with offsets
    private VoxelData targetVoxelData;
    private int offsetX, offsetY, offsetZ;
    private bool useOffsetMode;

    /// <summary>
    /// Generates a room from the given description into the voxel chunk.
    /// </summary>
    public void GenerateRoom(RoomDescription room)
    {
        if (voxelChunk == null)
        {
            Debug.LogError("VoxelChunk reference is missing!");
            return;
        }

        // Clear placement failure tracking
        placementFailures.Clear();

        // Ensure chunk is large enough
        EnsureChunkSize(room.width, room.height, room.depth);

        // Clear existing data
        ClearChunk();

        // Initialize collision detection grid
        InitializeOccupancyGrid(room);

        // Generate room shell (marks structural elements as occupied)
        GenerateFloor(room);
        GenerateWalls(room);
        GenerateCeiling(room);

        // Carve openings (doors and windows)
        GenerateOpenings(room);

        // Place furniture
        if (room.furniture != null)
        {
            foreach (var furniture in room.furniture)
            {
                PlaceFurniture(furniture, room);
            }
        }

        // Place props
        if (room.props != null)
        {
            foreach (var prop in room.props)
            {
                PlaceProp(prop, room);
            }
        }

        // Set room dimensions for cutaway view
        voxelChunk.SetRoomDimensions(room.width, room.depth, room.height);

        // Regenerate mesh
        voxelChunk.RebuildMesh();

        if (showDebugLogs)
        {
            Debug.Log($"Room generated: {room.width}x{room.depth}x{room.height}");
        }
    }

    /// <summary>
    /// Generates a room at a specific position in existing voxel data (for scene generation).
    /// Does not clear the voxel data or rebuild the mesh.
    /// </summary>
    public void GenerateRoomAtPosition(RoomDescription room, VoxelData data, int baseX, int baseY, int baseZ)
    {
        // Set up offset mode
        targetVoxelData = data;
        offsetX = baseX;
        offsetY = baseY;
        offsetZ = baseZ;
        useOffsetMode = true;

        // Clear placement failure tracking
        placementFailures.Clear();

        // Initialize collision detection grid
        InitializeOccupancyGrid(room);

        // Generate room shell (marks structural elements as occupied)
        GenerateFloor(room);
        GenerateWalls(room);
        GenerateCeiling(room);

        // Carve openings (doors and windows)
        GenerateOpenings(room);

        // Place furniture
        if (room.furniture != null)
        {
            foreach (var furniture in room.furniture)
            {
                PlaceFurniture(furniture, room);
            }
        }

        // Place props
        if (room.props != null)
        {
            foreach (var prop in room.props)
            {
                PlaceProp(prop, room);
            }
        }

        // Reset offset mode
        useOffsetMode = false;
        targetVoxelData = null;

        if (showDebugLogs)
        {
            Debug.Log($"Room generated at ({baseX},{baseY},{baseZ}): {room.width}x{room.depth}x{room.height}");
        }
    }

    void EnsureChunkSize(int width, int height, int depth)
    {
        // Add 2 for walls on each side
        voxelChunk.chunkWidth = width + 2;
        voxelChunk.chunkHeight = height + 2;
        voxelChunk.chunkDepth = depth + 2;
    }

    void ClearChunk()
    {
        voxelChunk.ClearVoxelData();
    }

    void GenerateFloor(RoomDescription room)
    {
        int floorBlock = GetBlockTypeForMaterial(room.floor);

        for (int x = 1; x <= room.width; x++)
        {
            for (int z = 1; z <= room.depth; z++)
            {
                SetVoxel(x, 0, z, floorBlock);
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"Floor generated: {room.floor} material");
        }
    }

    void GenerateWalls(RoomDescription room)
    {
        int wallBlock = GetBlockTypeForMaterial(room.walls);
        int wallHeight = room.height;

        // North wall (z = room.depth + 1)
        for (int x = 0; x <= room.width + 1; x++)
        {
            for (int y = 0; y <= wallHeight; y++)
            {
                SetVoxel(x, y, room.depth + 1, wallBlock);
            }
        }

        // South wall (z = 0)
        for (int x = 0; x <= room.width + 1; x++)
        {
            for (int y = 0; y <= wallHeight; y++)
            {
                SetVoxel(x, y, 0, wallBlock);
            }
        }

        // East wall (x = room.width + 1)
        for (int z = 0; z <= room.depth + 1; z++)
        {
            for (int y = 0; y <= wallHeight; y++)
            {
                SetVoxel(room.width + 1, y, z, wallBlock);
            }
        }

        // West wall (x = 0)
        for (int z = 0; z <= room.depth + 1; z++)
        {
            for (int y = 0; y <= wallHeight; y++)
            {
                SetVoxel(0, y, z, wallBlock);
            }
        }

        // Mark walls as occupied in collision grid
        // North and South walls (full width)
        for (int x = 0; x <= room.width + 1; x++)
        {
            for (int y = 0; y <= wallHeight; y++)
            {
                MarkOccupied(x, y, 0, 1, 1, 1);                  // South
                MarkOccupied(x, y, room.depth + 1, 1, 1, 1);     // North
            }
        }
        // East and West walls (full depth)
        for (int z = 0; z <= room.depth + 1; z++)
        {
            for (int y = 0; y <= wallHeight; y++)
            {
                MarkOccupied(0, y, z, 1, 1, 1);                  // West
                MarkOccupied(room.width + 1, y, z, 1, 1, 1);     // East
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"Walls generated: {room.walls} material, height {wallHeight}");
        }
    }

    void GenerateCeiling(RoomDescription room)
    {
        string ceilingMaterial = !string.IsNullOrEmpty(room.ceiling) ? room.ceiling : room.walls;
        int ceilingBlock = GetBlockTypeForMaterial(ceilingMaterial);

        int ceilingY = room.height + 1;

        for (int x = 0; x <= room.width + 1; x++)
        {
            for (int z = 0; z <= room.depth + 1; z++)
            {
                SetVoxel(x, ceilingY, z, ceilingBlock);
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"Ceiling generated at height {ceilingY}");
        }
    }

    void GenerateOpenings(RoomDescription room)
    {
        if (room.openings == null || room.openings.Count == 0) return;

        foreach (var opening in room.openings)
        {
            GenerateOpening(opening, room);
        }
    }

    void GenerateOpening(OpeningDescription opening, RoomDescription room)
    {
        // Get default dimensions based on type and style
        int openingWidth = opening.width > 0 ? opening.width : GetDefaultOpeningWidth(opening.type, opening.style);
        int openingHeight = opening.height > 0 ? opening.height : GetDefaultOpeningHeight(opening.type, opening.style);

        // Determine base Y for opening (doors start at floor level, windows above)
        int baseY = opening.type == "window" ? 3 : 1;

        // Get wall position and orientation
        int wallPos, wallLength;
        bool isNorthSouth = opening.wall == "north" || opening.wall == "south";

        if (isNorthSouth)
        {
            wallPos = opening.wall == "north" ? room.depth + 1 : 0;
            wallLength = room.width;
        }
        else
        {
            wallPos = opening.wall == "east" ? room.width + 1 : 0;
            wallLength = room.depth;
        }

        // Calculate opening position along the wall
        int openingStart = GetOpeningStartPosition(opening.position, wallLength, openingWidth);

        // Carve the opening by setting voxels to Air
        for (int i = 0; i < openingWidth; i++)
        {
            for (int y = baseY; y < baseY + openingHeight; y++)
            {
                // Skip top corners for archway style
                if (opening.style == "archway" && y == baseY + openingHeight - 1)
                {
                    if (i == 0 || i == openingWidth - 1) continue;
                }

                if (isNorthSouth)
                {
                    SetVoxel(openingStart + i, y, wallPos, (int)BlockType.Air);
                }
                else
                {
                    SetVoxel(wallPos, y, openingStart + i, (int)BlockType.Air);
                }
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"{opening.type} ({opening.style}) placed on {opening.wall} wall at position {openingStart}");
        }
    }

    int GetDefaultOpeningWidth(string type, string style)
    {
        if (type == "door")
        {
            return style switch
            {
                "double" => 4,
                "archway" => 3,
                _ => 2  // single
            };
        }
        else // window
        {
            return style switch
            {
                "large" => 4,
                "medium" => 3,
                "arched" => 3,
                _ => 2  // small
            };
        }
    }

    int GetDefaultOpeningHeight(string type, string style)
    {
        if (type == "door")
        {
            return style switch
            {
                "archway" => 6,
                _ => 5  // single, double
            };
        }
        else // window
        {
            return style switch
            {
                "large" => 3,
                "arched" => 3,
                _ => 2  // small, medium
            };
        }
    }

    int GetOpeningStartPosition(string position, int wallLength, int openingWidth)
    {
        // Center the opening by default
        int center = (wallLength - openingWidth) / 2 + 1;

        if (string.IsNullOrEmpty(position) || position == "center")
        {
            return center;
        }

        if (position == "left")
        {
            return 2;  // Near start of wall, leave 1 block margin
        }

        if (position == "right")
        {
            return wallLength - openingWidth;  // Near end of wall
        }

        // Try to parse as numeric offset
        if (int.TryParse(position, out int offset))
        {
            return Mathf.Clamp(offset, 1, wallLength - openingWidth);
        }

        return center;
    }

    void PlaceFurniture(FurnitureDescription furniture, RoomDescription room)
    {
        Vector3Int basePos = ResolvePosition(furniture.position, furniture.wall, room);
        int count = furniture.count > 0 ? furniture.count : 1;

        // Get arrangement offsets for multiple items
        Vector2Int[] offsets = GetArrangementOffsets(furniture.arrangement, count, furniture.type);

        for (int i = 0; i < count; i++)
        {
            Vector3Int pos = new Vector3Int(
                basePos.x + offsets[i].x,
                basePos.y,
                basePos.z + offsets[i].y
            );

            switch (furniture.type.ToLower())
            {
                case "table":
                    PlaceTable(pos, furniture);
                    break;
                case "chair":
                    // For around_table, auto-rotate chairs to face center
                    if (furniture.arrangement == "around_table" && count == 4)
                    {
                        var rotatedDesc = new FurnitureDescription
                        {
                            type = furniture.type,
                            style = furniture.style,
                            rotation = GetChairRotationForAroundTable(i)
                        };
                        PlaceChair(pos, rotatedDesc);
                    }
                    else
                    {
                        PlaceChair(pos, furniture);
                    }
                    break;
                case "bed":
                    PlaceBed(pos, furniture);
                    break;
                case "bookshelf":
                    PlaceBookshelf(pos, furniture, room);
                    break;
                case "desk":
                    PlaceDesk(pos, furniture);
                    break;
                default:
                    Debug.LogWarning($"Unknown furniture type: {furniture.type}");
                    break;
            }
        }
    }

    Vector2Int[] GetArrangementOffsets(string arrangement, int count, string furnitureType)
    {
        Vector2Int[] offsets = new Vector2Int[count];

        // Default: all at same position (will collide, but collision detection will handle it)
        for (int i = 0; i < count; i++)
        {
            offsets[i] = Vector2Int.zero;
        }

        if (string.IsNullOrEmpty(arrangement) || count <= 1)
        {
            return offsets;
        }

        int spacing = furnitureType == "chair" ? 3 : 4; // Spacing between items

        switch (arrangement.ToLower())
        {
            case "row":
                // Place in a row along X axis
                for (int i = 0; i < count; i++)
                {
                    offsets[i] = new Vector2Int(i * spacing, 0);
                }
                break;

            case "around_table":
                // Place around a central table (offsets relative to table anchor)
                if (count >= 1) offsets[0] = new Vector2Int(1, -3);   // South
                if (count >= 2) offsets[1] = new Vector2Int(1, 5);    // North
                if (count >= 3) offsets[2] = new Vector2Int(-3, 1);   // West
                if (count >= 4) offsets[3] = new Vector2Int(6, 1);    // East (adjusted for large table)
                // Additional chairs spread out
                for (int i = 4; i < count; i++)
                {
                    offsets[i] = new Vector2Int((i - 4) * spacing, -3);
                }
                break;

            case "along_wall":
                // Distribute evenly (simple linear distribution)
                for (int i = 0; i < count; i++)
                {
                    offsets[i] = new Vector2Int(i * spacing, 0);
                }
                break;

            case "scattered":
                // Pseudo-random offsets for variety
                for (int i = 0; i < count; i++)
                {
                    int offsetX = (i % 3) * spacing + (i / 3);
                    int offsetZ = (i / 3) * spacing;
                    offsets[i] = new Vector2Int(offsetX, offsetZ);
                }
                break;
        }

        return offsets;
    }

    int GetChairRotationForAroundTable(int index)
    {
        // Chairs around table face inward (toward table center)
        // Chair backrest is built at +Z, so 0° = faces South, 180° = faces North
        return index switch
        {
            0 => 180,   // South chair faces North (toward table)
            1 => 0,     // North chair faces South (toward table)
            2 => 90,    // West chair faces East (toward table)
            3 => 270,   // East chair faces West (toward table)
            _ => 0
        };
    }

    void PlaceProp(PropDescription prop, RoomDescription room)
    {
        Vector3Int basePos = ResolvePosition(prop.position, prop.wall, room);
        int count = prop.count > 0 ? prop.count : 1;

        for (int i = 0; i < count; i++)
        {
            // Offset each prop slightly to spread them out
            int offsetX = (i % 3) * 3;
            int offsetZ = (i / 3) * 3;
            Vector3Int pos = new Vector3Int(basePos.x + offsetX, basePos.y, basePos.z + offsetZ);

            switch (prop.type.ToLower())
            {
                case "fireplace":
                    PlaceFireplace(pos, prop, room);
                    break;
                case "torch":
                    PlaceTorch(pos);
                    break;
                case "barrel":
                    PlaceBarrel(pos);
                    break;
                case "crate":
                    PlaceCrate(pos);
                    break;
                case "candle":
                case "candles":
                    PlaceCandles(pos);
                    break;
                case "chandelier":
                    PlaceChandelier(pos, room);
                    break;
                case "rug":
                    PlaceRug(pos, 4, 3); // Default rug size
                    break;
                case "painting":
                    PlacePainting(pos, prop.wall);
                    break;
                case "chest":
                    PlaceChest(pos);
                    break;
                default:
                    Debug.LogWarning($"Unknown prop type: {prop.type}");
                    break;
            }
        }
    }

    #region Furniture Generators

    void PlaceTable(Vector3Int pos, FurnitureDescription desc)
    {
        int blockType = (int)BlockType.FurnitureWoodLight;

        int width = 4;
        int depth = 3;
        int legHeight = 2;

        if (desc.style == "small")
        {
            width = 2;
            depth = 2;
        }
        else if (desc.style == "large" || desc.style == "tavern_long")
        {
            width = 6;
            depth = 3;
        }

        int totalHeight = legHeight + 1;

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, totalHeight, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, totalHeight, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed table at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Table collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Table legs
        for (int y = 1; y <= legHeight; y++)
        {
            SetVoxel(pos.x, y, pos.z, blockType);
            SetVoxel(pos.x + width - 1, y, pos.z, blockType);
            SetVoxel(pos.x, y, pos.z + depth - 1, blockType);
            SetVoxel(pos.x + width - 1, y, pos.z + depth - 1, blockType);
        }

        // Table top
        int topY = legHeight + 1;
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                SetVoxel(pos.x + x, topY, pos.z + z, blockType);
            }
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, totalHeight, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Table placed at ({pos.x}, {pos.z}), size {width}x{depth}");
        }
    }

    void PlaceChair(Vector3Int pos, FurnitureDescription desc)
    {
        int blockType = (int)BlockType.FurnitureWoodLight;
        int width = 2, depth = 2, height = 4;
        int rotation = desc.rotation;

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed chair at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Chair collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Chair is built relative to anchor point with rotation
        // Base offsets for a 2x2 chair (legs and seat)
        int[,] baseOffsets = { {0, 0}, {1, 0}, {0, 1}, {1, 1} };

        // Place legs (y=1) and seat (y=2)
        for (int i = 0; i < 4; i++)
        {
            var rotated = RotateOffset(baseOffsets[i, 0], baseOffsets[i, 1], rotation);
            SetVoxel(pos.x + rotated.x, 1, pos.z + rotated.y, blockType);
            SetVoxel(pos.x + rotated.x, 2, pos.z + rotated.y, blockType);
        }

        // Backrest at z+1 side (relative, rotates with chair)
        // Backrest is at offsets (0,1) and (1,1) at heights 3 and 4
        int[,] backOffsets = { {0, 1}, {1, 1} };
        for (int i = 0; i < 2; i++)
        {
            var rotated = RotateOffset(backOffsets[i, 0], backOffsets[i, 1], rotation);
            SetVoxel(pos.x + rotated.x, 3, pos.z + rotated.y, blockType);
            SetVoxel(pos.x + rotated.x, 4, pos.z + rotated.y, blockType);
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Chair placed at ({pos.x}, {pos.z}), rotation {rotation}");
        }
    }

    void PlaceBed(Vector3Int pos, FurnitureDescription desc)
    {
        int frameBlock = (int)BlockType.FurnitureWoodDark;
        int fabricBlock = (int)BlockType.FurnitureFabric;

        int length = 5;
        int width = 3;
        int height = 4;
        int rotation = desc.rotation;

        // Get rotated dimensions for collision check
        int rotLength, rotWidth;
        GetRotatedDimensions(length, width, rotation, out rotLength, out rotWidth);

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, rotLength, height, rotWidth))
        {
            var fallback = FindNearestAvailablePosition(pos, rotLength, height, rotWidth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed bed at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Bed collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Bed frame and mattress - place each voxel with rotation
        for (int x = 0; x < length; x++)
        {
            for (int z = 0; z < width; z++)
            {
                var rotated = RotateOffset(x, z, rotation);
                SetVoxel(pos.x + rotated.x, 1, pos.z + rotated.y, frameBlock);
                SetVoxel(pos.x + rotated.x, 2, pos.z + rotated.y, fabricBlock);
            }
        }

        // Headboard at x=0 (rotates with bed)
        for (int z = 0; z < width; z++)
        {
            var rotated = RotateOffset(0, z, rotation);
            SetVoxel(pos.x + rotated.x, 3, pos.z + rotated.y, frameBlock);
            SetVoxel(pos.x + rotated.x, 4, pos.z + rotated.y, frameBlock);
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, rotLength, height, rotWidth);

        if (showDebugLogs)
        {
            Debug.Log($"Bed placed at ({pos.x}, {pos.z}), rotation {rotation}");
        }
    }

    void PlaceBookshelf(Vector3Int pos, FurnitureDescription desc, RoomDescription room)
    {
        int woodBlock = (int)BlockType.FurnitureWoodDark;

        int height = 5;
        int width = desc.span == "full" ? room.width : 4;
        int depth = 2; // Extra depth for books

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed bookshelf at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Bookshelf collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Back panel of bookshelf
        for (int x = 0; x < width; x++)
        {
            for (int y = 1; y <= height; y++)
            {
                SetVoxel(pos.x + x, y, pos.z, woodBlock);
            }
        }

        // Side panels
        for (int y = 1; y <= height; y++)
        {
            SetVoxel(pos.x, y, pos.z + 1, woodBlock);
            SetVoxel(pos.x + width - 1, y, pos.z + 1, woodBlock);
        }

        // Shelves and books at y = 2, 3, 4 (leaving top and bottom for frame)
        int[] bookColors = { (int)BlockType.FurnitureFabric, (int)BlockType.FurnitureWoodLight, (int)BlockType.FurnitureWoodDark };
        int colorIndex = 0;

        for (int shelfY = 2; shelfY <= 4; shelfY++)
        {
            // Shelf board
            for (int x = 1; x < width - 1; x++)
            {
                SetVoxel(pos.x + x, shelfY, pos.z + 1, woodBlock);
            }

            // Books on shelf (row above shelf board) - only if there's room
            if (shelfY < height)
            {
                for (int x = 1; x < width - 1; x++)
                {
                    // Alternate book colors
                    int bookColor = bookColors[(colorIndex + x) % bookColors.Length];
                    SetVoxel(pos.x + x, shelfY + 1, pos.z + 1, bookColor);
                }
            }
            colorIndex++;
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Bookshelf with books placed at ({pos.x}, {pos.z}), width {width}");
        }
    }

    void PlaceDesk(Vector3Int pos, FurnitureDescription desc)
    {
        int blockType = (int)BlockType.FurnitureWoodLight;

        int width = 4;
        int depth = 2;
        int height = 3; // Including desk top

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed desk at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Desk collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Left side panel
        for (int z = 0; z < depth; z++)
        {
            for (int y = 1; y <= 2; y++)
            {
                SetVoxel(pos.x, y, pos.z + z, blockType);
            }
        }

        // Right side panel
        for (int z = 0; z < depth; z++)
        {
            for (int y = 1; y <= 2; y++)
            {
                SetVoxel(pos.x + width - 1, y, pos.z + z, blockType);
            }
        }

        // Desk top
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                SetVoxel(pos.x + x, 3, pos.z + z, blockType);
            }
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Desk placed at ({pos.x}, {pos.z})");
        }
    }

    #endregion

    #region Prop Generators

    void PlaceFireplace(Vector3Int pos, PropDescription prop, RoomDescription room)
    {
        int stoneBlock = (int)BlockType.WallStone;
        int fireBlock = (int)BlockType.FireEmbers;

        int width = 4;
        int height = 4;
        int depth = 2;

        // Check collision (using wider bounds for mantle), try fallback if needed
        if (!IsSpaceAvailable(pos.x - 1, 1, pos.z, width + 2, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width + 2, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed fireplace at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Fireplace collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Back and sides
        for (int x = 0; x < width; x++)
        {
            for (int y = 1; y <= height; y++)
            {
                SetVoxel(pos.x + x, y, pos.z, stoneBlock);
            }
        }

        // Hollow out front
        for (int x = 1; x < width - 1; x++)
        {
            for (int y = 1; y < height - 1; y++)
            {
                SetVoxel(pos.x + x, y, pos.z + 1, (int)BlockType.Air);
            }
        }

        // Fire
        SetVoxel(pos.x + 1, 1, pos.z + 1, fireBlock);
        SetVoxel(pos.x + 2, 1, pos.z + 1, fireBlock);

        // Mantle
        for (int x = -1; x <= width; x++)
        {
            SetVoxel(pos.x + x, height, pos.z + 1, stoneBlock);
        }

        // Mark as occupied
        MarkOccupied(pos.x - 1, 1, pos.z, width + 2, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Fireplace placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceTorch(Vector3Int pos)
    {
        int torchBlock = (int)BlockType.Torch;

        // Torches are wall-mounted, skip collision for simplicity
        SetVoxel(pos.x, pos.y + 2, pos.z, torchBlock);
        SetVoxel(pos.x, pos.y + 3, pos.z, torchBlock);

        if (showDebugLogs)
        {
            Debug.Log($"Torch placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceBarrel(Vector3Int pos)
    {
        int blockType = (int)BlockType.FurnitureWoodDark;
        int width = 2, height = 3, depth = 2;

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed barrel at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Barrel collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        for (int y = 1; y <= 3; y++)
        {
            SetVoxel(pos.x, y, pos.z, blockType);
            SetVoxel(pos.x + 1, y, pos.z, blockType);
            SetVoxel(pos.x, y, pos.z + 1, blockType);
            SetVoxel(pos.x + 1, y, pos.z + 1, blockType);
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Barrel placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceCrate(Vector3Int pos)
    {
        int blockType = (int)BlockType.FurnitureWoodLight;
        int width = 2, height = 2, depth = 2;

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed crate at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Crate collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        for (int x = 0; x < 2; x++)
        {
            for (int y = 1; y <= 2; y++)
            {
                for (int z = 0; z < 2; z++)
                {
                    SetVoxel(pos.x + x, y, pos.z + z, blockType);
                }
            }
        }

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Crate placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceCandles(Vector3Int pos)
    {
        int candleBlock = (int)BlockType.Candle;

        // Candles are small, skip collision for simplicity
        SetVoxel(pos.x, 1, pos.z, candleBlock);
        SetVoxel(pos.x, 2, pos.z, candleBlock);

        if (showDebugLogs)
        {
            Debug.Log($"Candle placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceChandelier(Vector3Int pos, RoomDescription room)
    {
        int metalBlock = (int)BlockType.FurnitureMetal;
        int candleBlock = (int)BlockType.Candle;

        // Chandelier hangs from ceiling
        int ceilingY = room.height + 1;
        int hangY = ceilingY - 2;

        // Central chain
        SetVoxel(pos.x, ceilingY - 1, pos.z, metalBlock);

        // Cross arms with candles
        SetVoxel(pos.x, hangY, pos.z, metalBlock);
        SetVoxel(pos.x - 1, hangY, pos.z, metalBlock);
        SetVoxel(pos.x + 1, hangY, pos.z, metalBlock);
        SetVoxel(pos.x, hangY, pos.z - 1, metalBlock);
        SetVoxel(pos.x, hangY, pos.z + 1, metalBlock);

        // Candles at ends
        SetVoxel(pos.x - 1, hangY + 1, pos.z, candleBlock);
        SetVoxel(pos.x + 1, hangY + 1, pos.z, candleBlock);
        SetVoxel(pos.x, hangY + 1, pos.z - 1, candleBlock);
        SetVoxel(pos.x, hangY + 1, pos.z + 1, candleBlock);

        if (showDebugLogs)
        {
            Debug.Log($"Chandelier placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceRug(Vector3Int pos, int width, int depth)
    {
        int carpetBlock = (int)BlockType.FloorCarpet;

        // Rug is placed on floor (y=0) as an overlay
        // Actually, floor is at y=0, so we place rug slightly above or replace floor
        // For simplicity, just mark as carpet at floor level
        for (int x = 0; x < width; x++)
        {
            for (int z = 0; z < depth; z++)
            {
                SetVoxel(pos.x + x, 0, pos.z + z, carpetBlock);
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"Rug placed at ({pos.x}, {pos.z}), size {width}x{depth}");
        }
    }

    void PlacePainting(Vector3Int pos, string wall)
    {
        int frameBlock = (int)BlockType.FurnitureWoodDark;
        int canvasBlock = (int)BlockType.FurnitureFabric;

        int width = 3;
        int height = 2;
        int baseY = 3; // Above eye level

        // Determine wall z position
        bool onWall = !string.IsNullOrEmpty(wall);

        // Simple 3x2 painting with frame
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Frame on edges, canvas inside
                int block = (x == 0 || x == width - 1 || y == 0 || y == height - 1) ? frameBlock : canvasBlock;
                SetVoxel(pos.x + x, baseY + y, pos.z, block);
            }
        }

        if (showDebugLogs)
        {
            Debug.Log($"Painting placed at ({pos.x}, {pos.z})");
        }
    }

    void PlaceChest(Vector3Int pos)
    {
        int woodBlock = (int)BlockType.FurnitureWoodDark;
        int metalBlock = (int)BlockType.FurnitureMetal;

        int width = 2, height = 2, depth = 2;

        // Check collision before placing, try fallback if needed
        if (!IsSpaceAvailable(pos.x, 1, pos.z, width, height, depth))
        {
            var fallback = FindNearestAvailablePosition(pos, width, height, depth);
            if (fallback.HasValue)
            {
                int dx = fallback.Value.x - pos.x;
                int dz = fallback.Value.z - pos.z;
                Debug.Log($"Placed chest at offset ({dx}, {dz}) from requested position due to collision");
                pos = fallback.Value;
            }
            else
            {
                string msg = $"Chest collision at ({pos.x}, {pos.z}), no fallback available, skipping";
                Debug.LogWarning(msg);
                placementFailures.Add(msg);
                return;
            }
        }

        // Chest body
        for (int x = 0; x < width; x++)
        {
            for (int y = 1; y <= height; y++)
            {
                for (int z = 0; z < depth; z++)
                {
                    SetVoxel(pos.x + x, y, pos.z + z, woodBlock);
                }
            }
        }

        // Metal clasp on front
        SetVoxel(pos.x, 2, pos.z + 1, metalBlock);
        SetVoxel(pos.x + 1, 2, pos.z + 1, metalBlock);

        // Mark as occupied
        MarkOccupied(pos.x, 1, pos.z, width, height, depth);

        if (showDebugLogs)
        {
            Debug.Log($"Chest placed at ({pos.x}, {pos.z})");
        }
    }

    #endregion

    #region Collision Detection

    void InitializeOccupancyGrid(RoomDescription room)
    {
        gridWidth = room.width + 2;
        gridHeight = room.height + 2;
        gridDepth = room.depth + 2;
        occupancyGrid = new bool[gridWidth, gridHeight, gridDepth];

        // Store room dimensions for cutaway view
        currentRoomWidth = room.width;
        currentRoomDepth = room.depth;
        currentRoomHeight = room.height;
    }

    void MarkOccupied(int startX, int startY, int startZ, int w, int h, int d)
    {
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                for (int z = 0; z < d; z++)
                {
                    int gx = startX + x;
                    int gy = startY + y;
                    int gz = startZ + z;
                    if (gx >= 0 && gx < gridWidth && gy >= 0 && gy < gridHeight && gz >= 0 && gz < gridDepth)
                    {
                        occupancyGrid[gx, gy, gz] = true;
                    }
                }
            }
        }
    }

    bool IsSpaceAvailable(int startX, int startY, int startZ, int w, int h, int d, int buffer = 0)
    {
        // Check with optional buffer around the object (horizontal only)
        for (int x = -buffer; x < w + buffer; x++)
        {
            for (int y = 0; y < h; y++)
            {
                for (int z = -buffer; z < d + buffer; z++)
                {
                    int gx = startX + x;
                    int gy = startY + y;
                    int gz = startZ + z;
                    if (gx < 0 || gx >= gridWidth || gy < 0 || gy >= gridHeight || gz < 0 || gz >= gridDepth)
                    {
                        return false; // Out of bounds
                    }
                    if (occupancyGrid[gx, gy, gz])
                    {
                        return false; // Already occupied
                    }
                }
            }
        }
        return true;
    }

    /// <summary>
    /// Finds the nearest available position using a spiral search pattern.
    /// Returns null if no position found within maxDistance.
    /// </summary>
    Vector3Int? FindNearestAvailablePosition(Vector3Int target, int width, int height, int depth, int maxDistance = 5)
    {
        // Direction offsets: N, S, E, W, NE, NW, SE, SW
        int[] dx = { 0, 0, 1, -1, 1, -1, 1, -1 };
        int[] dz = { 1, -1, 0, 0, 1, 1, -1, -1 };

        // Try each distance from 1 to maxDistance
        for (int dist = 1; dist <= maxDistance; dist++)
        {
            // Try each direction at this distance
            for (int dir = 0; dir < 8; dir++)
            {
                int newX = target.x + dx[dir] * dist;
                int newZ = target.z + dz[dir] * dist;

                if (IsSpaceAvailable(newX, 1, newZ, width, height, depth, 1))
                {
                    return new Vector3Int(newX, target.y, newZ);
                }
            }
        }

        return null; // No available position found
    }

    #endregion

    #region Rotation Helpers

    /// <summary>
    /// Rotates an offset (dx, dz) around the origin based on rotation angle.
    /// </summary>
    Vector2Int RotateOffset(int dx, int dz, int rotation)
    {
        return rotation switch
        {
            90 => new Vector2Int(-dz, dx),
            180 => new Vector2Int(-dx, -dz),
            270 => new Vector2Int(dz, -dx),
            _ => new Vector2Int(dx, dz)  // 0 degrees
        };
    }

    /// <summary>
    /// Gets the rotated dimensions (width, depth) based on rotation.
    /// For 90 and 270, width and depth are swapped.
    /// </summary>
    void GetRotatedDimensions(int width, int depth, int rotation, out int rotWidth, out int rotDepth)
    {
        if (rotation == 90 || rotation == 270)
        {
            rotWidth = depth;
            rotDepth = width;
        }
        else
        {
            rotWidth = width;
            rotDepth = depth;
        }
    }

    #endregion

    #region Helper Methods

    Vector3Int ResolvePosition(string positionStr, string wall, RoomDescription room)
    {
        int x = room.width / 2;
        int z = room.depth / 2;
        int y = 0;

        // Handle wall-relative positions
        if (!string.IsNullOrEmpty(wall))
        {
            switch (wall.ToLower())
            {
                case "north": z = room.depth; break;
                case "south": z = 1; break;
                case "east": x = room.width; break;
                case "west": x = 1; break;
            }
        }

        // Handle position keywords
        if (!string.IsNullOrEmpty(positionStr))
        {
            switch (positionStr.ToLower())
            {
                case "center":
                    x = room.width / 2;
                    z = room.depth / 2;
                    break;
                case "north": z = room.depth; break;
                case "south": z = 1; break;
                case "east": x = room.width; break;
                case "west": x = 1; break;
                case "northeast":
                    x = room.width;
                    z = room.depth;
                    break;
                case "northwest":
                    x = 1;
                    z = room.depth;
                    break;
                case "southeast":
                    x = room.width;
                    z = 1;
                    break;
                case "southwest":
                    x = 1;
                    z = 1;
                    break;
            }
        }

        return new Vector3Int(x, y, z);
    }

    int GetBlockTypeForMaterial(string material)
    {
        if (string.IsNullOrEmpty(material)) return (int)BlockType.Stone;

        switch (material.ToLower())
        {
            // Walls
            case "stone":
            case "stone_brick":
                return (int)BlockType.WallStone;
            case "brick":
                return (int)BlockType.WallBrick;
            case "plaster":
            case "white":
                return (int)BlockType.WallPlaster;
            case "wood_panels":
            case "wood":
                return (int)BlockType.WallWoodPanels;

            // Floors
            case "wood_planks":
            case "wood_light":
                return (int)BlockType.FloorWoodLight;
            case "wood_dark":
                return (int)BlockType.FloorWoodDark;
            case "stone_floor":
                return (int)BlockType.FloorStone;
            case "tile":
                return (int)BlockType.FloorTile;
            case "carpet":
                return (int)BlockType.FloorCarpet;

            default:
                Debug.LogWarning($"Unknown material: {material}, defaulting to stone");
                return (int)BlockType.Stone;
        }
    }

    void SetVoxel(int x, int y, int z, int blockType)
    {
        if (useOffsetMode && targetVoxelData != null)
        {
            // Apply offsets and write directly to voxel data
            int worldX = x + offsetX;
            int worldY = y + offsetY;
            int worldZ = z + offsetZ;

            if (targetVoxelData.IsInBounds(worldX, worldY, worldZ))
            {
                targetVoxelData.Set(worldX, worldY, worldZ, (BlockType)blockType);
            }
        }
        else
        {
            voxelChunk.SetVoxelDirect(x, y, z, blockType);
        }
    }

    /// <summary>
    /// Returns a list of placement failures from the last room generation.
    /// </summary>
    public List<string> GetPlacementFailures()
    {
        return new List<string>(placementFailures);
    }

    #endregion
}
