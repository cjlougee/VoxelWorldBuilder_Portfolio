using System;
using System.Collections.Generic;

/// <summary>
/// Describes a room to be generated. Matches the JSON schema from AI.
/// </summary>
[Serializable]
public class RoomDescription
{
    public int width;
    public int depth;
    public int height;
    public string style;
    public string walls;
    public string floor;
    public string ceiling;
    public List<FurnitureDescription> furniture;
    public List<PropDescription> props;
    public List<OpeningDescription> openings;
}

/// <summary>
/// Describes a door or window opening in a wall.
/// </summary>
[Serializable]
public class OpeningDescription
{
    public string type;      // "door" or "window"
    public string wall;      // "north", "south", "east", "west"
    public string position;  // "center", "left", "right" or numeric offset
    public string style;     // door: "single", "double", "archway" | window: "small", "medium", "large", "arched"
    public int width;        // Optional override (0 = use default for style)
    public int height;       // Optional override (0 = use default for style)
}

/// <summary>
/// Describes a piece of furniture to place in a room.
/// </summary>
[Serializable]
public class FurnitureDescription
{
    public string type;
    public string style;
    public string position;
    public string wall;
    public int rotation;
    public int count;
    public string arrangement;
    public string span;  // For bookshelves: "full" or "partial"
}

/// <summary>
/// Describes a prop to place in a room.
/// </summary>
[Serializable]
public class PropDescription
{
    public string type;
    public string position;
    public string wall;
    public string state;  // e.g., "lit" for fireplace
    public int count;
}
