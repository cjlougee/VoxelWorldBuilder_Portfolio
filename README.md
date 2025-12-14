# VoxelWorldBuilder

This is my first try at using repository aware AI to create an application. I used mostly Claude Opus 4.5 via the VSCode plugin, but I also used Gemini 3 via Antigravity.

This work is intended to serve as a proof of concept for a larger project.

## Decription

A Unity-based voxel world builder with AI-powered generation. Uses Claude API to convert natural language descriptions into voxel worlds with terrain and structures.

## Features

- **AI-Powered Generation** - Describe what you want in natural language and watch it appear
- **Three Generation Modes**:
  - **Terrain** - Generate landscapes with hills, lakes, forests, and valleys
  - **Room** - Generate interior spaces with furniture and props
  - **Scene** - Combine terrain with structures (cabins, towers, dungeons)
- **Interactive Exploration** - Switch between orbital overview and first-person play mode
- **Save/Load System** - Save your creations and load them later
- **Cutaway Views** - Multiple view modes for inspecting interiors

## Screenshots

*TODO: Add screenshots*

## Requirements

- Unity 2022.3 or later
- Claude API key from [Anthropic](https://console.anthropic.com/)

## Setup

1. Clone or download this repository
2. Open the project in Unity
3. Set your Claude API key as an environment variable:
   ```
   # Windows (PowerShell)
   $env:ANTHROPIC_API_KEY = "your-api-key-here"

   # Windows (Command Prompt)
   set ANTHROPIC_API_KEY=your-api-key-here

   # macOS/Linux
   export ANTHROPIC_API_KEY=your-api-key-here
   ```
4. Open the main scene and press Play

## Controls

### Camera (Overview Mode)
| Input | Action |
|-------|--------|
| Right Mouse | Rotate camera |
| Middle Mouse | Pan camera |
| Scroll Wheel | Zoom |

### Movement (Play Mode)
| Input | Action |
|-------|--------|
| W/A/S/D | Move |
| Mouse | Look around |
| Space | Jump |
| Shift | Sprint |

### General
| Key | Action |
|-----|--------|
| P | Toggle Play/Overview mode |
| ESC | Return to Overview |
| C | Cycle view mode |
| F5 | Save |
| F9 | Load |

## Example Prompts

**Terrain:**
- "A forest with a lake in the center"
- "Rolling hills with a river"

**Room:**
- "A medieval tavern with tables and a fireplace"
- "A cozy library with bookshelves along the walls"

**Scene:**
- "A cabin by a lake surrounded by forest"
- "A stone tower on a hilltop"

## Project Structure

```
Assets/Scripts/
├── AI_Integration/    # Claude API communication
├── Generation/        # Voxel, terrain, room, and scene generation
├── Camera/            # Orbital camera controller
├── Player/            # First-person controller and mode switching
├── SaveLoad/          # Save/load system
└── Core/              # Service locator and utilities
```

## License

MIT License - see [LICENSE](LICENSE) for details.
