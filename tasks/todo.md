# Task: Phase 2 - Scene Integration Improvements

## Goal
Fix issues identified after Phase 1 terrain/room integration:
1. Cutaway mode should only affect rooms, not terrain
2. Add scene test cases to avoid API calls
3. Allow refinement prompts in all modes
4. Document GenerationMode and ViewMode

## Plan

### Todo Items
- [x] Fix cutaway mode in VoxelMeshBuilder.cs
  - Changed from position-based to block-type-based checking
  - Only walls (10-19) and floors (20-29) can be hidden
  - Terrain blocks (0-9), furniture (30-39), effects (40-49) never hidden

- [x] Create TestScenesUnity.json with scene test cases
  - Cabin by Lake (south lake, near_water placement)
  - Tower on Hill (north hill, on_hill placement)
  - Cottage in Clearing (center clearing, in_clearing placement)
  - Dungeon Entrance (north valley, on_hill placement)

- [x] Update TestRoomLoader.cs to support scene tests
  - Added TestMode enum (Room, Scene)
  - T key toggles between Room and Scene mode
  - Added SceneGenerator reference
  - Added scene loading and navigation methods

- [x] Add refinement support for all modes in AIGenerator.cs
  - Added currentTerrain tracking variable
  - Added currentScene tracking variable
  - Restructured OnGenerateClicked() to check refinement in all modes
  - Added RefineTerrain() and RefineScene() coroutines
  - Added BuildTerrainRefinementPrompt() and BuildSceneRefinementPrompt() methods
  - Store currentTerrain in ApplyWorldSettings()
  - Store currentScene in ProcessSceneResponse()

- [x] Update PROJECT_STATE.md with Phase 2 changes

## Files Modified
- VoxelMeshBuilder.cs - Cutaway fix
- TestRoomLoader.cs - Scene mode support
- AIGenerator.cs - Refinement in all modes
- PROJECT_STATE.md - Documentation

## Files Created
- Assets/Resources/TestData/TestScenesUnity.json - Scene test cases

## Review

### Summary of Changes

**VoxelMeshBuilder.cs:**
- `ShouldHideStructural()` now checks block type first
- Added `IsStructuralBuildingBlock()` helper - returns true only for walls (10-19) and floors (20-29)
- Terrain, furniture, and effects are never hidden by cutaway mode

**TestRoomLoader.cs:**
- Added `TestMode` enum with `Room` and `Scene` values
- T key toggles between modes
- Added scene navigation (][ keys work for both modes)
- Added `SceneGenerator` reference and scene generation methods

**AIGenerator.cs:**
- Added `currentTerrain` and `currentScene` tracking variables
- `OnGenerateClicked()` checks `IsRefinementPrompt()` for all modes
- New coroutines: `RefineTerrain()`, `RefineScene()`
- New prompts: `BuildTerrainRefinementPrompt()`, `BuildSceneRefinementPrompt()`
- `ApplyWorldSettings()` stores terrain for refinement
- `ProcessSceneResponse()` stores scene for refinement

**TestScenesUnity.json:**
Contains 4 complete scene test cases with terrain config, features, and detailed structure interiors.

### Explanations Requested by User

**GenerationMode (VoxelChunk.cs):**
The `GenerationMode` enum controls what type of content the VoxelChunk generates:
- `Terrain`: Generates natural landscape using Perlin noise
- `Room`: Generates interior rooms with walls, floors, furniture
- `Scene`: Generates combined terrain + structures (set by SceneGenerator)

**ViewMode (TestRoomLoader.cs):**
The `RoomViewMode` enum controls which parts of structures are visible:
- `Full`: All voxels visible
- `NoCeiling`: Ceiling blocks hidden
- `Cutaway`: Ceiling + south wall + east wall hidden (isometric view)
- `WallsHidden`: All walls and ceiling hidden (floor + contents only)

---

# Task: Bug Fixes + First-Person Play Mode

## Goal
1. Fix spiral fallback collision issue (objects placed inside walls)
2. Fix input focus issue (hotkeys fire while typing)
3. Add first-person exploration mode

## Plan

### Todo Items
- [x] Create InputFocusHelper.cs utility
- [x] Update TestRoomLoader.cs with input focus check
- [x] Update VoxelChunk.cs with input focus check
- [x] Fix collision buffer in RoomGenerator.cs
- [x] Create FirstPersonController.cs
- [x] Create PlayModeManager.cs
- [x] Add MeshCollider to VoxelChunk.RebuildMesh()
- [x] Update PROJECT_STATE.md

## Files Modified
- RoomGenerator.cs - Added buffer parameter to IsSpaceAvailable(), used in spiral fallback
- VoxelChunk.cs - Added input focus check, added MeshCollider to RebuildMesh()
- TestRoomLoader.cs - Added input focus check
- PROJECT_STATE.md - Documented new features

## Files Created
- Assets/Scripts/Utils/InputFocusHelper.cs - Static utility for input focus detection
- Assets/Scripts/Player/FirstPersonController.cs - WASD + mouse look controller
- Assets/Scripts/Player/PlayModeManager.cs - Mode switching manager

## Review

### Summary of Changes

**Bug Fix 1: Collision Buffer**
- Modified `IsSpaceAvailable()` in RoomGenerator.cs to accept optional `buffer` parameter
- When buffer=1, checks 1 voxel beyond the object dimensions in X/Z directions
- `FindNearestAvailablePosition()` now uses buffer=1 to ensure fallback positions have clearance
- Objects will no longer be placed directly touching walls

**Bug Fix 2: Input Focus**
- Created `InputFocusHelper.cs` with static `IsInputFieldFocused()` method
- Checks EventSystem.current.currentSelectedGameObject for TMP_InputField
- Added guard at start of Update() in TestRoomLoader.cs and VoxelChunk.cs
- Hotkeys (Space, R, C, T, [, ]) now ignored while typing in AI prompt field

**Feature: First-Person Play Mode**
- `FirstPersonController.cs`: CharacterController-based movement with WASD, mouse look, jump, sprint
- `PlayModeManager.cs`: Manages switching between Overview (orbital) and Play (first-person) modes
- Press P to toggle modes, ESC to return to Overview
- Calculates spawn position based on generation mode (room center or terrain ground level)
- Cursor locked in Play mode, unlocked in Overview
- MeshCollider added to VoxelChunk for player collision with voxel geometry

### Scene Setup Required
To use the Play Mode feature, the following scene setup is needed:
1. Create empty GameObject with PlayModeManager component
2. Create Player GameObject with CharacterController (height=4.5, radius=0.4, stepOffset=0.5)
3. Add FirstPersonController to Player, assign camera as child
4. Wire up references in PlayModeManager (orbitCamera, firstPersonController, voxelChunk, roomGenerator)
5. Optionally add crosshair UI and mode indicator TextMeshPro

---

# Task: Fix UI Scaling and Mouse Lock Bugs

## Goal
1. Fix mouse staying locked when opening Save/Load dialogs in Play mode
2. Document UI scaling settings (Canvas scene setup)

## Plan

### Todo Items
- [x] Add PlayModeManager reference to SaveLoadUI.cs
- [x] Create helper methods for cursor management
- [x] Update ShowSavePanel() to unlock cursor
- [x] Update ShowLoadPanel() to unlock cursor
- [x] Update ShowConfirmDialog() to unlock cursor
- [x] Update HideAllPanels() to restore cursor based on game mode
- [x] Document Canvas Scaler settings for UI scaling fix

## Implementation Notes
- PlayModeManager uses `CameraMode.Overview` and `CameraMode.Play`
- In Play mode: cursor locked, invisible
- In Overview mode: cursor unlocked, visible
- SaveLoadUI already has HideAllPanels() as central close method

## Files Modified
- SaveLoadUI.cs - Added cursor management for dialogs

## Review

### Summary of Changes

**SaveLoadUI.cs:**
- Added `playModeManager` field, found via `FindFirstObjectByType<PlayModeManager>()` in Start()
- Added `UnlockCursor()` helper - sets cursor to unlocked and visible
- Added `RestoreCursorState()` helper - re-locks cursor only if PlayModeManager is in Play mode
- `ShowSavePanel()` now calls `UnlockCursor()` after hiding other panels
- `ShowLoadPanel()` now calls `UnlockCursor()` after hiding other panels
- `ShowConfirmDialog()` now calls `UnlockCursor()` before showing dialog
- `HideAllPanels()` now calls `RestoreCursorState()` to properly restore cursor

### Canvas Scaler Settings (Manual Unity Setup)

To fix UI being too small at 1920x1080, configure the Canvas Scaler component:

1. Select your Canvas object in the scene hierarchy
2. In the Canvas Scaler component:
   - **UI Scale Mode:** Scale With Screen Size
   - **Reference Resolution:** 1920 x 1080
   - **Screen Match Mode:** Match Width Or Height
   - **Match:** 0.5

3. Recommended minimum element sizes:
   - Buttons: 160x40 pixels
   - Input fields: 40 pixels height
   - Body text: 18-20 font size
   - Header text: 24-28 font size
   - Panel padding: 20px minimum
