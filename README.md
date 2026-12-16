# Beavercreek Golf Club (Beavercreek, Ohio) for GSPro

An 18-hole, par 72 recreation of Beavercreek Golf Club for the GSPro golf simulator, built with the OPCD V4 course toolset.

## Requirements
- **Unity 2018.2.8f1** exactly (the OPCD/GSPro requirement). Don't open the project in any other Unity version.
- Git LFS (`git lfs install`) before cloning. Textures, models, terrain and course meshes are stored in LFS.

## Opening
Unity Hub > Add > this folder. The first open rebuilds `Library/`, which takes a long time.
Main scene: `Assets/Beavercreek/Scenes/Beavercreek Golf Club.unity`.

## Layout
| Path | Contents |
|---|---|
| `Assets/Beavercreek/` | Everything specific to this course |
| `Assets/Beavercreek/CourseMeshes/` | Playable surface meshes (fairway, green, tee, rough, bunker, water…) |
| `Assets/Beavercreek/Terrain/` | Terrain data (heights, splat paint, tree and grass placement) |
| `BeavercreekGolfClubOH.GKD` | GreenKeeper data: tees, pins, hazards, OB, par/scorecard |
| everything else in `Assets/` | OPCD BaseProject (2025_12_02) and its bundled asset libraries |

## Building for GSPro
1. `Tools > Beavercreek > Validate Course Scene`. The report goes to `Logs/validation.txt`.
2. `GSP > Build Course`, then pick the course scene. The scene name `Beavercreek Golf Club` becomes the GSPro course folder name.

## Credits
Original build by the previous project owner, handed over with permission. Uses the OPCD toolset and its bundled assets.
