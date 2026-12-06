# The Mist WayFinder

**English** | [ภาษาไทย](README.th.md)

A [BepInEx](https://github.com/BepInEx/BepInEx) mod for **Hollow Knight: Silksong** that marks the correct exit in **The Mist** maze. You don't need to play the Needolin to make the moths show you the way.

## Features

- An **EXIT ▼** marker above the correct door when it's on screen
- An arrow at the screen edge (→ ↗ ↑ …) that points to the correct door when it's off screen
- A status line in the top-left corner that shows how many correct doors are left
- Press **F8** to turn the guide on or off while you play
- Hides itself while the game is paused, while you change rooms, and while the map or inventory is open
- Turns itself off safely after a game update that breaks it, instead of crashing or flooding the log
- Doesn't patch game code. The mod only reads game state and draws on top of the screen.

## How it works

When each room of the maze loads, the game's `MazeController` links the doors and decides which ones are correct. The moths that fly when you play the Needolin go toward those same doors. The mod reads the answer directly from the game:

| Game API | Used for |
|---|---|
| `MazeController.NewestInstance` | Finds the maze controller for the current room |
| `IsDoorLinkComplete` | Waits until the doors are linked |
| `EnumerateCorrectDoors()` | Gets the correct door(s) |
| `CorrectDoorsLeft` | Counts the correct doors left |

Every 0.25 s the mod refreshes the list of correct doors. Each frame it converts their positions to screen space and draws the markers. If the game picks a different route on a later visit, the mod follows that route, because it doesn't store the path.

## Requirements

- Hollow Knight: Silksong, game version **1.0.30000** (the version this build was tested on)
- [BepInEx 5](https://github.com/BepInEx/BepInEx/releases) x64 (tested with 5.4.23)

## Installation

1. Install BepInEx 5 (x64) into the game folder.
2. Download the latest zip from the **Releases** page.
3. Extract it into the game folder, so you get `BepInEx/plugins/MistWayFinder/MistWayFinder.dll`.
4. Start the game. **The Mist WayFinder** should appear in the BepInEx plugin list.

## Configuration

The config file `BepInEx/config/com.mistwayfinder.silksong.cfg` is created the first time you start the game. If you have the Configuration Manager mod installed, you can also change the settings in game.

| Setting | Default | Description |
|---|---|---|
| `Enabled` | `true` | Turns the guide on or off |
| `ShowStatus` | `true` | Shows how many correct doors are left |
| `HideWhenNotPlaying` | `true` | Hides the markers while the game is paused, changing rooms, in a cutscene, or while your controls are locked (map, inventory, dialogue) |
| `ToggleKey` | `F8` | Key that turns the guide on or off in game |

## Building from source

You need the .NET SDK 8 or newer. The game references come from the `Silksong.GameLibs` NuGet package, so you can build without the game installed.

```
dotnet build src/MistWayFinder/MistWayFinder.csproj -c Release
```

To copy the DLL into your game after each build, create `src/MistWayFinder/SilksongPath.props`. Git ignores this file.

```xml
<Project>
  <PropertyGroup>
    <SilksongPath>C:\Program Files (x86)\Steam\steamapps\common\Hollow Knight Silksong</SilksongPath>
  </PropertyGroup>
</Project>
```

`Silksong.GameLibs` must match your game version. When the game updates, update the package version in `MistWayFinder.csproj`.

## CI / Releases

GitHub Actions (`.github/workflows/build.yml`) builds every push and pull request and uploads a zip as an artifact. When you push a tag like `v0.1.0`, the workflow creates a GitHub Release with the zip attached.

BepInEx 5 only accepts plain `X.Y.Z` plugin versions. CI uses the full version, for example `0.1.0-ci.12`, in the zip name and writes only the numeric part into the DLL.

## Known limitations

- Game updates can rename or remove `MazeController` and its methods. If that happens, the mod logs one error to `BepInEx/LogOutput.log` and turns itself off until it is updated.
- The game has no public flag for "map open" or "inventory open". The mod hides the markers while your controls are locked instead, so they also hide during dialogue and other moments when you can't move.
