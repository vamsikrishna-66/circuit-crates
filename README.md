# Circuit Crates

A grid-based crate-pushing puzzle with three authored levels, undo history, move tracking and reset.

## Launch

1. Install Unity 2022.3 LTS using Unity Hub.
2. In Hub, choose Add > Add project from disk and select this directory.
3. Open `Assets/Scenes/Game.unity` and click Play. The board, camera, lighting, objects and HUD are created at runtime using built-in primitives, so external art assets are unnecessary.
4. Use the Game tab, preferably at 16:9. If Unity prompts to regenerate missing project settings, accept its defaults. The scripts use the built-in Input class, so use Input Manager (Old) or Both under Project Settings > Player > Active Input Handling.

## Controls

WASD or arrow keys: move / push. Z: undo. R: reset. Enter: next level.

## Objective

Place every gold crate on a cyan target. Crates turn cyan on their target. Walls and other crates block pushing. A completed level records its lowest move count locally, so you can try to improve it.

## Project layout

- `Assets/Scenes/Game.unity` - entry scene
- `Assets/Scripts/` - gameplay, controls, rendering and UI
- `ProjectSettings/` - editor version and build scene
- `Packages/manifest.json` - built-in dependencies

The gameplay uses simple procedural geometry and the Built-in Render Pipeline.

## Validation

The project source and structure were checked outside Unity. Editor play-mode and builds require a local Unity installation.
