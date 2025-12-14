# VoxelWorldBuilder - Project State

## Overview
A Unity-based voxel world builder with AI-powered generation. Uses Claude API to convert natural language descriptions into voxel worlds with terrain and structures.

## Directory Structure
```
Assets/
├── Editor/
│   └── VoxelworldSetup.cs           # Editor menu tools for scene setup
├── Scripts/
│   ├── AI_Integration/
│   │   └── AIGenerator.cs          # AI prompt handling and API communication
│   ├── Camera/
│   │   └── OrbitCamera.cs          # Orbital camera for Overview mode
│   ├── Core/
│   │   └── ServiceLocator.cs       # Service locator for cross-manager references
│   ├── Generation/
│   │   ├── BlockTypes.cs           # Block type enum and color configuration
│   │   ├── RoomDataClasses.cs      # Data structures for room descriptions
│   │   ├── RoomGenerator.cs        # Room/structure generation logic
│   │   ├── SceneDataClasses.cs     # Data structures for scene descriptions
│   │   ├── SceneGenerator.cs       # Combined terrain + structure orchestrator
│   │   ├── StructurePlacer.cs      # Structure placement algorithms
│   │   ├── TerrainGenerator.cs     # Terrain generation (noise-based, with feature hints)
│   │   ├── TerrainSettings.cs      # Terrain configuration
│   │   ├── TestRoomLoader.cs       # Test room loading and keyboard controls
│   │   ├── VoxelChunk.cs           # Main voxel container and orchestrator
│   │   ├── VoxelData.cs            # Low-level voxel storage
│   │   └── VoxelMeshBuilder.cs     # Mesh generation from voxel data
│   ├── Player/
│   │   ├── FirstPersonController.cs # WASD + mouse look first-person controller
│   │   └── PlayModeManager.cs       # Switches between Overview/Play modes
│   ├── SaveLoad/
│   │   ├── SaveData.cs              # Data structures for save files
│   │   ├── SaveManager.cs           # Core save/load/delete logic
│   │   └── SaveLoadUI.cs            # UI panels and hotkey handling
│   └── Utils/
│       └── InputFocusHelper.cs      # Prevents hotkeys while typing in input fields
└── Resources/
    └── TestData/
        ├── TestRoomsUnity.json     # Test room definitions
        └── TestScenesUnity.json    # Test scene definitions
```

## Core Infrastructure

### ServiceLocator.cs
Simple service locator pattern for cross-manager references. Services register in `Awake()`, consumers look up in `Start()`.

**Methods:**
- `Services.Register<T>(service)`: Register a service instance
- `Services.Get<T>()`: Get a service (returns null if not found)
- `Services.Has<T>()`: Check if a service is registered
- `Services.Clear()`: Clear all registered services

**Usage Pattern:**
```csharp
// In Awake() - register
Services.Register(this);

// In Start() - consume
var chunk = Services.Get<VoxelChunk>();
```

**Registered Services:**
- VoxelChunk, RoomGenerator, SceneGenerator, AIGenerator
- OrbitCamera, FirstPersonController, PlayModeManager
- SaveManager, SaveLoadUI, TestRoomLoader

---

## Key Classes

### RoomDataClasses.cs
Data structures for JSON serialization:

**RoomDescription**
- `width`, `depth`, `height`: Room dimensions (int)
- `style`: Room style string (medieval, rustic, fantasy, etc.)
- `walls`, `floor`, `ceiling`: Material strings
- `furniture`: List<FurnitureDescription>
- `props`: List<PropDescription>
- `openings`: List<OpeningDescription>

**FurnitureDescription**
- `type`: table, chair, bed, bookshelf, desk
- `style`: small, large, tavern_long, simple, ornate, etc.
- `position`: center, north, south, east, west, corners
- `wall`: north, south, east, west (for wall-relative placement)
- `rotation`: 0, 90, 180, 270 (degrees)
- `count`: Number of items to place
- `arrangement`: around_table, row, along_wall, scattered
- `span`: full, partial (for bookshelves)

**PropDescription**
- `type`: fireplace, torch, barrel, crate, candle, chandelier, rug, painting, chest
- `position`, `wall`: Same as furniture
- `state`: lit, unlit (for fireplace)
- `count`: Number of props

**OpeningDescription**
- `type`: door, window
- `wall`: north, south, east, west
- `position`: center, left, right
- `style`: single, double, archway (doors) / small, medium, large, arched (windows)
- `width`, `height`: Optional override dimensions

### SceneDataClasses.cs (NEW)
Data structures for combined terrain + structure scenes:

**SceneDescription**
- `terrain`: TerrainConfig (terrain settings + feature hints)
- `structures`: List<StructurePlacement>

**TerrainConfig**
- All TerrainSettings fields (noiseScale, maxTerrainHeight, etc.)
- `features`: List<TerrainFeatureHint> (lake, hill, clearing, valley)
- `ToTerrainSettings()`: Converts to TerrainSettings

**TerrainFeatureHint**
- `type`: lake, hill, clearing, valley
- `location`: north, south, east, west, center, etc.
- `intensity`: 0.0-1.0

**StructurePlacement**
- `type`: cabin, tower, dungeon_entrance, etc.
- `placement`: PlacementHint
- `rotation`: 0, 90, 180, 270
- `interior`: RoomDescription

**PlacementHint**
- `constraint`: near_water, on_hill, in_clearing, at_coordinates
- `preference`: north, south, center, etc.
- `x`, `z`: Optional explicit coordinates

### SceneGenerator.cs (NEW)
Orchestrates combined terrain + structure generation.

**Key Methods:**
- `GenerateScene(SceneDescription)`: Main entry point
- `GenerateTerrain()`: Generates terrain with feature hints
- `PlaceStructure()`: Places structure using StructurePlacer
- `GenerateSceneFromJson(string)`: Parses JSON and generates

### StructurePlacer.cs (NEW)
Handles structure placement in terrain.

**Key Methods:**
- `FindLocation(PlacementHint, width, depth)`: Finds suitable position
- `ClearVegetation(x, z, width, depth, height)`: Removes trees/rocks
- `CalculateFoundationLevel(x, z, width, depth)`: Gets highest terrain point
- `FlattenTerrain(x, z, width, depth, targetY)`: Levels ground

**Placement Algorithms:**
- `FindNearWater()`: Finds position adjacent to water blocks
- `FindOnHill()`: Finds elevated terrain position
- `FindInClearing()`: Finds flat area

### RoomGenerator.cs
Main room builder with collision detection and furniture placement.

**Key Methods:**
- `GenerateRoom(RoomDescription)`: Entry point for room generation
- `GenerateRoomAtPosition(room, data, baseX, baseY, baseZ)`: For scene generation (NEW)
- `GenerateFloor/Walls/Ceiling`: Shell generation
- `GenerateOpenings`: Carves door/window holes in walls
- `PlaceFurniture`: Handles count and arrangement patterns
- `PlaceTable/Chair/Bed/Bookshelf/Desk`: Furniture generators
- `PlaceFireplace/Torch/Barrel/Crate/Candle/Chandelier/Rug/Painting/Chest`: Prop generators

**Collision Detection:**
- `occupancyGrid`: 3D bool array tracking occupied voxels
- `IsSpaceAvailable()`: Checks if bounding box is clear
- `MarkOccupied()`: Marks area as used

**Rotation System:**
- `RotateOffset(dx, dz, rotation)`: Rotates offset by 0/90/180/270 degrees
- `GetRotatedDimensions()`: Swaps width/depth for 90/270 rotation

### VoxelMeshBuilder.cs
Converts voxel data to Unity mesh with cutaway view support.

**Key Methods:**
- `BuildMesh(data, colorConfig)`: Basic mesh generation
- `BuildMesh(data, colorConfig, viewMode, roomWidth, roomDepth, roomHeight)`: With view mode filtering
- `ShouldHideStructural()`: Determines if voxel should be hidden by view mode
- `IsStructuralBuildingBlock()`: Returns true only for walls (10-19) and floors (20-29)

**Cutaway Behavior:**
- Only hides structural building blocks (walls 10-19, floors 20-29)
- Never hides terrain (0-9), furniture (30-39), or effects (40-49)
- Works correctly in scene mode where terrain and structures coexist

### VoxelChunk.cs
Main MonoBehaviour managing voxel data and rendering.

**Room View Fields:**
- `viewMode`: RoomViewMode enum (Full, NoCeiling, Cutaway, WallsHidden)
- `roomWidth/Depth/Height`: Current room dimensions for cutaway calculation

**Key Methods:**
- `RebuildMesh()`: Regenerates mesh from voxel data
- `CycleViewMode()`: Cycles through view modes (C key)
- `SetRoomDimensions()`: Sets room bounds for cutaway

### TerrainGenerator.cs
Generates terrain with Perlin noise and feature hints.

**Key Methods:**
- `Generate(data, settings)`: Basic terrain generation
- `Generate(data, settings, features)`: With feature hints (NEW)
- `ApplyFeatureHints(noise, x, z)`: Modifies noise for features (NEW)
- `IsInClearingZone(x, z)`: Checks if position is in clearing (NEW)

**Feature Hint Effects:**
- `lake`: Lowers terrain (creates water-filled depression)
- `hill`: Raises terrain
- `clearing`: Flattens terrain and prevents tree generation
- `valley`: Lowers terrain

### AIGenerator.cs
Handles AI communication for terrain, room, and scene generation.

**Modes (AIGenerationMode enum):**
- `Terrain`: Generates terrain settings
- `Room`: Generates room descriptions
- `Scene`: Generates combined terrain + structures (NEW)

**Key Methods:**
- `BuildTerrainSystemPrompt()`: System prompt for terrain
- `BuildRoomSystemPrompt()`: System prompt for rooms
- `BuildSceneSystemPrompt()`: System prompt for scenes (NEW)
- `GenerateTerrain/Room/Scene()`: API call coroutines
- `RefineTerrain/Room/Scene()`: Refinement coroutines for all modes
- `ProcessSceneResponse()`: Parses scene JSON (NEW)
- `IsRefinementPrompt()`: Detects refinement keywords (add, remove, change, etc.)

**Refinement Support:**
Works in all modes (Terrain, Room, Scene). Tracks current state:
- `currentTerrain`: WorldParameters for terrain refinement
- `currentRoom`: RoomDescription for room refinement
- `currentScene`: SceneDescription for scene refinement

**Save/Load Support (NEW):**
- `GetCurrentState()`: Returns SaveData with current mode and state
- `RestoreState(SaveData)`: Restores mode/state and regenerates world

## Save/Load System (NEW)

### SaveData.cs
Data structures for serialization:

**SaveData**
- `saveName`: User-provided name
- `timestamp`: ISO 8601 format datetime
- `description`: Optional user notes
- `mode`: AIGenerationMode (Terrain, Room, Scene)
- `roomData`: RoomDescription (populated if mode=Room)
- `sceneData`: SceneDescription (populated if mode=Scene)
- `terrainData`: WorldParameters (populated if mode=Terrain)

**SaveFileInfo**
- Metadata for UI display (fileName, saveName, timestamp, description, mode)

### SaveManager.cs
Core save/load logic with file I/O.

**Key Methods:**
- `Save(name, description)`: Saves current state to .voxelworld file
- `Load(saveName)`: Loads file and restores state via AIGenerator.RestoreState()
- `DeleteSave(saveName)`: Deletes a save file
- `GetSaveFiles()`: Returns List<SaveFileInfo> for UI display
- `SaveExists(name)`: Checks for existing save
- `GetSaveDirectory()`: Returns Application.persistentDataPath/Saves/

**Events:**
- `OnSaveComplete(string)`: Fired after successful save
- `OnLoadComplete(string)`: Fired after successful load
- `OnError(string)`: Fired on any error

**File Format:**
- Extension: `.voxelworld`
- Content: JSON (via JsonUtility)
- Location: `Application.persistentDataPath/Saves/`

### SaveLoadUI.cs
UI controller for save/load dialogs.

**UI Panels:**
- **Save Panel**: Name input, description input, Save/Cancel buttons, error text
- **Load Panel**: Scrollable list of saves, Load/Delete buttons per item, Cancel
- **Confirm Dialog**: Yes/No for overwrite and delete confirmations

**Hotkeys:**
- `F5`: Open save panel
- `F9`: Open load panel

**List Item Prefab Structure:**
```
SaveListItem
├── NameText (TextMeshProUGUI)
├── DateText (TextMeshProUGUI)
├── ModeText (TextMeshProUGUI)
├── LoadButton (Button)
└── DeleteButton (Button)
```

### TestRoomLoader.cs
Loads and cycles through test rooms and scenes.

**Test Modes:**
- `Room`: Tests from TestRoomsUnity.json
- `Scene`: Tests from TestScenesUnity.json

**Controls:**
- `T`: Toggle between Room and Scene test modes
- `]` / `[`: Next/Previous room or scene
- `R`: Reload current room or scene
- `C`: Cycle cutaway view mode

## Block Types (BlockTypes.cs)

### Terrain (0-9)
- Air=0, Stone=1, Dirt=2, Grass=3, Sand=4, Water=5, Wood=6, Leaves=7, Rock=8

### Walls (10-19)
- WallStone=10, WallBrick=11, WallPlaster=12, WallWoodPanels=13

### Floors (20-29)
- FloorWoodLight=20, FloorWoodDark=21, FloorStone=22, FloorTile=23, FloorCarpet=24

### Furniture (30-39)
- FurnitureWoodLight=30, FurnitureWoodDark=31, FurnitureFabric=32, FurnitureMetal=33, FurnitureGlass=34

### Effects (40-49)
- Fireplace=40, FireEmbers=41, Torch=42, Candle=43

## Room Generation Flow
```
User Prompt → AIGenerator (Room mode)
                 ↓
         Claude API (JSON response)
                 ↓
         RoomDescription parsed
                 ↓
         RoomGenerator.GenerateRoom()
           ├─ InitializeOccupancyGrid
           ├─ GenerateFloor
           ├─ GenerateWalls (marks walls occupied)
           ├─ GenerateCeiling
           ├─ GenerateOpenings (carves holes)
           ├─ PlaceFurniture (with collision checking)
           ├─ PlaceProps (with collision checking)
           └─ VoxelChunk.RebuildMesh()
                 ↓
         VoxelMeshBuilder creates Unity Mesh
                 ↓
         Rendered in scene
```

## Scene Generation Flow (NEW)
```
User Prompt ("a cabin by a lake") → AIGenerator (Scene mode)
                 ↓
         Claude API (JSON response)
                 ↓
         SceneDescription parsed
                 ↓
         SceneGenerator.GenerateScene()
           ├─ Calculate required chunk size
           ├─ Initialize VoxelData
           │
           ├─ TerrainGenerator.Generate(features)
           │    ├─ ApplyFeatureHints (lake lowers terrain, hill raises)
           │    ├─ GenerateTerrain (Perlin noise + biomes)
           │    ├─ GenerateWater (fills below waterLevel)
           │    └─ GenerateStructures (trees/rocks, skip clearings)
           │
           └─ For each structure:
                ├─ StructurePlacer.FindLocation()
                ├─ StructurePlacer.ClearVegetation()
                ├─ StructurePlacer.CalculateFoundationLevel()
                └─ RoomGenerator.GenerateRoomAtPosition()
                 ↓
         VoxelChunk.RebuildMesh()
                 ↓
         Rendered in scene
```

## View Modes
- **Full**: All voxels visible
- **NoCeiling**: Ceiling hidden
- **Cutaway**: Ceiling + south wall + east wall hidden (3/4 isometric view)
- **WallsHidden**: All walls and ceiling hidden

## Test Data

### Test Rooms (TestRoomsUnity.json)
1. Opening Test Room - Tests doors and windows
2. Chairs Around Table - Tests count and arrangement
3. Rotated Furniture Test - Tests rotation system
4. New Props Showcase - Tests new prop types
5. Medieval Tavern - Full featured room
6. Grand Library - Large room with full-wall bookshelves
7. Simple Bedroom - Basic room layout
8. Dungeon Cell - Minimal dark room

### Test Scenes (TestScenesUnity.json)
1. Cabin by Lake - Lake in south, cabin placed near_water
2. Tower on Hill - Hill in north, tower placed on_hill
3. Cottage in Clearing - Clearing in center, cottage placed in_clearing
4. Dungeon Entrance - Valley in north, stone dungeon on_hill

## Play Mode System

### Camera Modes
- **Overview**: Orbital camera, mouse-driven rotation/zoom/pan
- **Play**: First-person, WASD movement, mouse look

### Controls
- `P`: Toggle between Overview and Play mode
- `ESC`: Return to Overview from Play mode
- `WASD`: Move (Play mode)
- `Mouse`: Look around (Play mode)
- `Space`: Jump (Play mode)
- `Shift`: Sprint (Play mode)

### FirstPersonController.cs
CharacterController-based first-person movement.

**Settings:**
- `walkSpeed`: 5 units/second
- `runSpeed`: 8 units/second
- `jumpHeight`: 1.2 units
- `mouseSensitivity`: 2.0
- `verticalLookLimit`: 85 degrees

**Key Methods:**
- `SetPosition(Vector3)`: Teleports player (disables/enables CharacterController)
- `ResetLook()`: Resets camera pitch to horizontal

### PlayModeManager.cs
Orchestrates mode switching.

**References Required:**
- `orbitCamera`: OrbitCamera component
- `firstPersonController`: FirstPersonController component
- `voxelChunk`: VoxelChunk for generation mode detection
- `roomGenerator`: RoomGenerator for room dimensions
- `promptPanel`: UI to hide in Play mode
- `crosshair`: UI to show in Play mode
- `modeIndicator`: TextMeshPro for mode display

**Spawn Position Logic:**
- Room mode: Center of room floor (uses currentRoomWidth/Depth)
- Scene/Terrain mode: Center of chunk, finds ground level

### InputFocusHelper.cs
Static utility to prevent hotkeys while typing.

```csharp
if (InputFocusHelper.IsInputFieldFocused()) return;
```

Used in: VoxelChunk.Update(), TestRoomLoader.Update(), PlayModeManager.Update()

## Collision System

### Furniture Collision Buffer
The `IsSpaceAvailable()` method in RoomGenerator supports an optional buffer parameter:
- `buffer=0`: Exact dimensions only (default for direct placement)
- `buffer=1`: 1-voxel gap required around object (used by spiral fallback)

This prevents objects from being placed directly touching walls or other objects.

### Mesh Collision
VoxelChunk.RebuildMesh() automatically adds/updates a MeshCollider for first-person collision with the voxel world.

---

## Editor Tools

### VoxelworldSetup.cs
Editor utility for automating scene setup. Creates and wires all required GameObjects and components.

**Menu Items (Voxelworld menu):**
| Menu Item | Description |
|-----------|-------------|
| Setup All | Complete scene setup (runs all setup methods) |
| Setup Core | Creates VoxelChunk, RoomGenerator, SceneGenerator, AIGenerator |
| Setup Player | Creates OrbitCamera, FirstPersonController, PlayModeManager |
| Setup UI | Creates Canvas, PromptPanel, ModeIndicator, Crosshair |
| Setup Save System | Creates SaveManager, SaveLoadUI, Save/Load UI panels |
| Setup Test Loader | Creates TestRoomLoader, assigns test JSON files |
| Validate Setup | Checks all components and references exist |
| Organize Hierarchy | Groups objects into World/Player/Managers hierarchy |

**Key Features:**
- Automatically finds or creates missing components
- Wires UI references between components
- Creates proper UI hierarchy (Canvas, panels, input fields, buttons)
- Validates setup and reports missing references
- Supports undo for all operations

---

## All Hotkeys

| Key | Action | Context |
|-----|--------|---------|
| **Mode Switching** |||
| P | Toggle Play/Overview mode | Always |
| ESC | Return to Overview mode | Play mode |
| **Movement (Play Mode)** |||
| W/A/S/D | Move forward/left/back/right | Play mode |
| Mouse | Look around | Play mode |
| Space | Jump | Play mode |
| Shift | Sprint | Play mode |
| **Camera (Overview Mode)** |||
| Right Mouse | Rotate camera | Overview mode |
| Middle Mouse | Pan camera | Overview mode |
| Scroll Wheel | Zoom in/out | Overview mode |
| **View Modes** |||
| C | Cycle view mode (Full → NoCeiling → Cutaway → WallsHidden) | Overview mode |
| **Testing** |||
| T | Toggle Room/Scene test mode | Testing |
| ] | Next test room/scene | Testing |
| [ | Previous test room/scene | Testing |
| R | Reload current test | Testing |
| **Save/Load** |||
| F5 | Open save panel | Always |
| F9 | Open load panel | Always |
