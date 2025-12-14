using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Builds meshes from voxel data. Handles face culling and vertex colors.
/// </summary>
public class VoxelMeshBuilder
{
    private List<Vector3> vertices;
    private List<int> triangles;
    private List<Color> colors;

    private float voxelSize;
    private BlockColorConfig colorConfig;

    public VoxelMeshBuilder(float voxelSize = 1f)
    {
        this.voxelSize = voxelSize;
        vertices = new List<Vector3>();
        triangles = new List<int>();
        colors = new List<Color>();
    }

    /// <summary>
    /// Builds a mesh from voxel data.
    /// </summary>
    public Mesh BuildMesh(VoxelData data, BlockColorConfig colorConfig)
    {
        return BuildMesh(data, colorConfig, RoomViewMode.Full, new List<VoxelChunk.RoomBounds>());
    }

    /// <summary>
    /// Builds a mesh from voxel data with view mode filtering for rooms.
    /// </summary>
    public Mesh BuildMesh(VoxelData data, BlockColorConfig colorConfig, RoomViewMode viewMode, List<VoxelChunk.RoomBounds> roomBoundsList)
    {
        this.colorConfig = colorConfig;

        vertices.Clear();
        triangles.Clear();
        colors.Clear();

        // Loop through all voxels
        for (int x = 0; x < data.Width; x++)
        {
            for (int y = 0; y < data.Height; y++)
            {
                for (int z = 0; z < data.Depth; z++)
                {
                    int blockType = data.Get(x, y, z);

                    // Skip air
                    if (blockType == (int)BlockType.Air) continue;

                    // Skip structural elements based on view mode
                    // Only hide building blocks (walls/floors), never terrain
                    if (viewMode != RoomViewMode.Full && ShouldHideStructural(x, y, z, (BlockType)blockType, viewMode, roomBoundsList))
                    {
                        continue;
                    }

                    // Add faces for this voxel
                    AddVoxelFaces(data, x, y, z, blockType);
                }
            }
        }

        // Create mesh
        Mesh mesh = new Mesh();

        if (vertices.Count > 65535)
        {
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.colors = colors.ToArray();
        mesh.RecalculateNormals();

        return mesh;
    }

    /// <summary>
    /// Determines if a structural voxel should be hidden based on view mode.
    /// Only building blocks (walls/floors) can be hidden, never terrain.
    /// </summary>
    private bool ShouldHideStructural(int x, int y, int z, BlockType blockType, RoomViewMode viewMode, List<VoxelChunk.RoomBounds> roomBoundsList)
    {
        // Never hide terrain blocks (0-9), furniture (30-39), or effects (40-49)
        // Only walls (10-19) and floors (20-29) can be hidden
        if (!IsStructuralBuildingBlock(blockType))
            return false;

        bool isInAnyRoom = false;

        // Check if voxel is inside ANY designated room
        if (roomBoundsList != null && roomBoundsList.Count > 0)
        {
            foreach (var bounds in roomBoundsList)
            {
                // Convert world position to room-local position
                int localX = x - bounds.x;
                int localY = y - bounds.y;
                int localZ = z - bounds.z;

                // Check if position is within THIS room's bounds (including walls)
                bool inRoomBounds = localX >= 0 && localX <= bounds.width + 1 &&
                                    localY >= 0 && localY <= bounds.height + 1 &&
                                    localZ >= 0 && localZ <= bounds.depth + 1;

                if (inRoomBounds)
                {
                    isInAnyRoom = true;

                    // Use local coordinates for wall detection
                    int ceilingY = bounds.height + 1;
                    bool isCeiling = (localY == ceilingY);
                    bool isNorthWall = (localZ == bounds.depth + 1);
                    bool isSouthWall = (localZ == 0);
                    bool isEastWall = (localX == bounds.width + 1);
                    bool isWestWall = (localX == 0);

                    switch (viewMode)
                    {
                        case RoomViewMode.NoCeiling:
                            if (isCeiling) return true;
                            break;

                        case RoomViewMode.Cutaway:
                            // Hide ceiling, south wall, and east wall for 3/4 view
                            if (isCeiling || isSouthWall || isEastWall) return true;
                            break;

                        case RoomViewMode.WallsHidden:
                            // Hide all walls and ceiling
                            if (isCeiling || isNorthWall || isSouthWall || isEastWall || isWestWall) return true;
                            break;
                    }
                }
            }
            
            // If it was in a room, and we didn't return true (hidden) by now, it implies it should be visible *for that room logic*.
            // But we need to be careful: what if it's in two overlapping rooms?
            // The current logic: returns true ASAP if hidden by ANY room rule.
            // If it's in a room but not hidden by that room's rule, we continue.
            // If it's not in any room, we fall through to the "Scene mode" default behavior below?
            // Actually, if we are in "Scene" mode but we have bounds, we probably only want to hide things that match the bounds criteria.
            // If it's outside all known room bounds, we should probably show it (it's some other structure or terrain).
            
            if (isInAnyRoom)
            {
                return false; // In a room, but didn't trigger hiding condition
            }
        }
        else
        {
            // Backward compatibility / Fallback for when no bounds are set but view mode is active
            // (Old Scene behavior: hide everything structural)
             switch (viewMode)
            {
                case RoomViewMode.NoCeiling:
                case RoomViewMode.Cutaway:
                case RoomViewMode.WallsHidden:
                    return true;  // Hide all wall/floor blocks if we don't know where rooms are
                default:
                    return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Check if a block type is a structural building block (walls or floors).
    /// </summary>
    private bool IsStructuralBuildingBlock(BlockType blockType)
    {
        int t = (int)blockType;
        // Walls are 10-19, Floors are 20-29
        return (t >= 10 && t <= 29);
    }

    private void AddVoxelFaces(VoxelData data, int x, int y, int z, int blockType)
    {
        Vector3 voxelPos = new Vector3(x, y, z) * voxelSize;
        Color blockColor = colorConfig.GetColor((BlockType)blockType, x, y, z);

        // Top face (Y+)
        if (data.IsAir(x, y + 1, z))
            AddTopFace(voxelPos, blockColor);

        // Bottom face (Y-)
        if (data.IsAir(x, y - 1, z))
            AddBottomFace(voxelPos, blockColor);

        // Front face (Z+)
        if (data.IsAir(x, y, z + 1))
            AddFrontFace(voxelPos, blockColor);

        // Back face (Z-)
        if (data.IsAir(x, y, z - 1))
            AddBackFace(voxelPos, blockColor);

        // Right face (X+)
        if (data.IsAir(x + 1, y, z))
            AddRightFace(voxelPos, blockColor);

        // Left face (X-)
        if (data.IsAir(x - 1, y, z))
            AddLeftFace(voxelPos, blockColor);
    }

    private void AddTopFace(Vector3 pos, Color color)
    {
        int vertexIndex = vertices.Count;

        vertices.Add(pos + new Vector3(0, voxelSize, 0));
        vertices.Add(pos + new Vector3(0, voxelSize, voxelSize));
        vertices.Add(pos + new Vector3(voxelSize, voxelSize, voxelSize));
        vertices.Add(pos + new Vector3(voxelSize, voxelSize, 0));

        AddQuadColors(color);
        AddQuadTriangles(vertexIndex);
    }

    private void AddBottomFace(Vector3 pos, Color color)
    {
        int vertexIndex = vertices.Count;

        vertices.Add(pos + new Vector3(0, 0, 0));
        vertices.Add(pos + new Vector3(voxelSize, 0, 0));
        vertices.Add(pos + new Vector3(voxelSize, 0, voxelSize));
        vertices.Add(pos + new Vector3(0, 0, voxelSize));

        AddQuadColors(color);
        AddQuadTriangles(vertexIndex);
    }

    private void AddFrontFace(Vector3 pos, Color color)
    {
        int vertexIndex = vertices.Count;

        vertices.Add(pos + new Vector3(0, 0, voxelSize));
        vertices.Add(pos + new Vector3(voxelSize, 0, voxelSize));
        vertices.Add(pos + new Vector3(voxelSize, voxelSize, voxelSize));
        vertices.Add(pos + new Vector3(0, voxelSize, voxelSize));

        AddQuadColors(color);
        AddQuadTriangles(vertexIndex);
    }

    private void AddBackFace(Vector3 pos, Color color)
    {
        int vertexIndex = vertices.Count;

        vertices.Add(pos + new Vector3(0, 0, 0));
        vertices.Add(pos + new Vector3(0, voxelSize, 0));
        vertices.Add(pos + new Vector3(voxelSize, voxelSize, 0));
        vertices.Add(pos + new Vector3(voxelSize, 0, 0));

        AddQuadColors(color);
        AddQuadTriangles(vertexIndex);
    }

    private void AddRightFace(Vector3 pos, Color color)
    {
        int vertexIndex = vertices.Count;

        vertices.Add(pos + new Vector3(voxelSize, 0, 0));
        vertices.Add(pos + new Vector3(voxelSize, voxelSize, 0));
        vertices.Add(pos + new Vector3(voxelSize, voxelSize, voxelSize));
        vertices.Add(pos + new Vector3(voxelSize, 0, voxelSize));

        AddQuadColors(color);
        AddQuadTriangles(vertexIndex);
    }

    private void AddLeftFace(Vector3 pos, Color color)
    {
        int vertexIndex = vertices.Count;

        vertices.Add(pos + new Vector3(0, 0, 0));
        vertices.Add(pos + new Vector3(0, 0, voxelSize));
        vertices.Add(pos + new Vector3(0, voxelSize, voxelSize));
        vertices.Add(pos + new Vector3(0, voxelSize, 0));

        AddQuadColors(color);
        AddQuadTriangles(vertexIndex);
    }

    private void AddQuadColors(Color color)
    {
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
        colors.Add(color);
    }

    private void AddQuadTriangles(int vertexIndex)
    {
        triangles.Add(vertexIndex + 0);
        triangles.Add(vertexIndex + 1);
        triangles.Add(vertexIndex + 2);

        triangles.Add(vertexIndex + 0);
        triangles.Add(vertexIndex + 2);
        triangles.Add(vertexIndex + 3);
    }
}
