# Circuit Crates

Circuit Crates is a 2D puzzle game about restoring power to a workshop by pushing crates onto marked sockets. I wanted the player to work through a problem at their own pace, so there is no timer or combat. A wrong push can block the route, but undo gives you a way to try a different approach without starting over.

The game has six workshops with different layouts. Completing one unlocks the next, and the fewest moves used on each puzzle are saved locally.

## Controls

- W / A / S / D or arrow keys to move and push crates
- Z to undo a move
- R to reset the current puzzle
- Enter to advance after solving a level
- 1–6 to replay unlocked workshops

## Development

I represented the levels as character grids and kept the crate positions, walls and targets separate from the rendering code. Each successful move stores a snapshot, which makes undo straightforward. I also made the pixel-art tiles, crates and player from small textures generated in C# to give the project its own workshop style.

## Getting started

Open the project in Unity 2022.3 LTS, then open `Assets/Scenes/Game.unity` and press Play. No external assets or additional packages are required.
