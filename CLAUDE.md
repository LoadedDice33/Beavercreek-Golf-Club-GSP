# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

A playable recreation of **Beavercreek Golf Club (Beavercreek, Ohio)** for the **GSPro** golf simulator, built on the **OPCD V4 BaseProject** (Open Platform Course Design toolset, release notes dated 2025_12_02, see `Tools > Release Notes`). It is a Unity project, not a normal Unity game: nothing is "run" in Play mode. The deliverable is an encrypted course bundle (`.gspcrse`) that GSPro loads, plus the `.GKD` GreenKeeper file.

- **Unity 2018.2.8f1 is mandatory** (the OPCD requirement). It is installed at `C:/Program Files/Unity/Hub/Editor/2018.2.8f1/Editor/Unity.exe`. Unity 6 editors are also installed; never open or upgrade the project with them, because GSPro cannot load bundles from other Unity versions.
- C# is limited to what Unity 2018.2 supports (.NET 4.x runtime, about C# 6). Avoid newer syntax and APIs. For example, terrain uses `SplatPrototype`/`SetAlphamaps`, not TerrainLayers.
- The project was taken over (with permission) from a previous owner, whose AI agent built it from LiDAR/GIS data with a Python pipeline that is **not** included. The course is now edited directly in Unity.
- Git repo on `main` with Git LFS. Images, models, `.dll`, terrain data and course meshes are in LFS (see `.gitattributes`). Editor settings: Visible Meta Files + Force Text. **Always move or rename assets together with their `.meta`** (or through Unity), or references break.

### Root-level files
- `BeavercreekGolfClubOH.GKD`: GreenKeeper course data (JSON): 18 holes, par 72, 5 tee types (Black/Green/Blue/Yellow/White), 4 pins per hole, 9 hazards, `pOOB` (OB polygon). GSPro reads it alongside the course. Tracked in git.
- `BeavercreekGolfClubOH.gspcrse`: an older built bundle from the handoff (the pre-rename `_R17` scene). Git-ignored build output.

### Archive (outside the repo)
`C:/Dev/Beavercreek_Golf_Club_GSP_archive/` holds everything that was cleaned out:
- the original `Assets/BCGC/` folder, including the raw construction data (`Construction/v3/`: heights, splat/detail maps, tree/rock/building CSVs), the original LiDAR heightmap `Terrain/BCGC_DTM_2049.raw`, the R18 experiment, old scenes, unused Payne's Valley assets, and the previous agent's 33 `BCGC*` editor scripts (they hard-code `D:/OPCD/...`)
- the handoff `BeavercreekGolfClubOH_v18.unitypackage`
- `reorganize_log.txt`, which maps every old `Assets/BCGC/...` path to its new path

Look there for history; don't restore anything into `Assets/` without a reason.

## GSPro / OPCD rules (big picture)

The standard OPCD workflow is LiDAR, then QGIS heightmap, then Inkscape trace using the OPCD palette, then the OPCD Web App/Blender add-on, which conforms the surface meshes to the terrain. Next comes Unity assembly, then GreenKeeper (produces the `.GKD`), then `GSP > Build Course`, and finally playtesting in GSPro. Community guide: https://tpl.realitysportsonline.com/articles/guides/building-gspro-courses. The authoritative rules live in the OPCD Discord/BaseProject. **In practice the build tool's own checks (`Assets/Editor/BuildCourse.cs`) are the spec**:

- **Playable surfaces are meshes whose GameObject name contains `Spline_`.** Each needs a MeshFilter with a mesh and a **MeshCollider**. Its parent GameObject must contain *only* a Transform, with no other components.
- **Every non-terrain collider must have a GSP physics material** from `Assets/Resources/Physics/`: `GSPrough, GSPsemirough, GSPfairway, GSPtee, GSPgreen, GSPsand, GSPconcrete, GSPwater, GSPdeeprough, GSPwood, GSPstone, GSPleaves, GSPpinestraw, GSPtimber`. The physics material decides how the ball plays. The render material is only visual.
- The build deletes the GreenKeeper visualization holders `TEMP HOLDER FOR OOB AND HAZARDS` / `TEMP HOLDER FOR TEES AND PINS` (from `Tools > GKD - Add Tees, Pins, OB, Hazards`) before bundling.
- **The scene filename becomes the GSPro course folder name.** The scene is `Beavercreek Golf Club`, so don't rename it casually. The build checks the name against a remote list of courses already in GSPro.
- The build warns if the bundled scene exceeds **4 GB uncompressed**. Build logs go to `Assets/BuildLogs/` (git-ignored).
- Default output dir: `C:/GSProV1/Core/GSP/Courses`, stored in `Resources/OPCDThemes/Store/BuildCourseSaveLocation`.
- Required scene objects: `Main Camera` (the only active camera), exactly one active `Directional Light`, `SceneWindZone`, `ArboreumWindActivator`, `PostProcessingVolume`, `DeferredRendering`, `CourseOverrides` (`Tools > Course Overrides Editor`).

Everything in `Assets/` except `Assets/Beavercreek/` is the OPCD BaseProject and its bundled asset libraries. Don't modify it. The OPCD tools load parts of `Resources/` by name, so "unused by the scene" does not mean safe to delete. `AATools/GKDClasses.cs` defines the `GKD.Root` classes for parsing `.GKD` JSON.

## Course content: `Assets/Beavercreek/`

Holds only assets the course scene actually depends on. It was built from `AssetDatabase.GetDependencies`, including those referenced from the binary terrain data.
- `Scenes/Beavercreek Golf Club.unity`: **the course scene** (single terrain, 1,826 `Spline_` surface objects, GreenKeeper marker holder).
- `CourseMeshes/`: playable surface meshes (`Fairway`, `Green`, `Tee`, `Collar`, `Rough`, `Semi Rough`, `Deep Rough`, `Bunker`, `Water`, `Cart Path`, `OB Ground`, `Water Visual N`). The scene splits them into `Spline_` chunks.
- `Terrain/Beavercreek Terrain.asset`: binary TerrainData (heights, splat paint, tree and detail placement). Terrain trees come from `Vegetation/Prefabs` (Elm, Sycamore) plus the OPCD `Trees/` and `TreeShare/` libraries.
- `Materials/Course/`: 344 materials with numeric names (`0000.mat`…), cloned by the previous pipeline; their names carry no meaning. `Materials/Props/`: prop materials.
- `Models/`: `Props/` (golf carts, mossy rocks, stump), `Buildings/`, `Backdrop/` (horizon skirt), `EdgeRibbons/` and `PathRibbons/` (visual-only strips 3.5 cm above the terrain, no colliders).
- `Textures/`: `Aerial/` (2023 NAIP photo used as the terrain base, plus treeline backdrop strips), `Ground/`, `PBR/`.
- `Vegetation/`: Payne's Valley rocks, trees and grass. The rocks are Quixel Megascans (`Aset_*`). **Check their licence before public release.**
- `PostProcessing/`, `Shaders/` (`BCGCLeafCutout2S`, a two-sided leaf cutout used by the vegetation).
- `Editor/`: `BeavercreekValidator` and `BeavercreekBuilder` (see Commands).

Likenesses of real people that the previous owner had placed (22 figure props) were removed on purpose. Don't re-add props depicting real people.

Known pre-existing issue: 5 course materials (`0009, 0018, 0041, 0051, 0075`) reference 3 textures that were never in the handoff package (normal-map slots), so they render without them.

## Commands

Close the Unity editor before running batch mode, because Unity refuses to open a project that's already open.

```bash
UNITY="C:/Program Files/Unity/Hub/Editor/2018.2.8f1/Editor/Unity.exe"
PROJ="C:/Dev/Beavercreek_Golf_Club_GSP"

# Validate the course scene. Report: Logs/validation.txt; exit code 1 on failure.
# Checks: Spline_ colliders + GSP physics materials, required OPCD objects, 90 tee markers on GSPtee,
# 72 pin markers on GSPgreen, and a 4 m raycast grid inside the GKD OB ring always hitting a course collider.
"$UNITY" -batchmode -projectPath "$PROJ" -executeMethod BeavercreekValidator.Validate -logFile "$PROJ/Logs/validate_unity.log"

# Headless GSPro build (no pre-checks: validate first). Output: $BCGC_GSPRO_COURSES_DIR or C:/GSProV1/Core/GSP/Courses
"$UNITY" -batchmode -projectPath "$PROJ" -executeMethod BeavercreekBuilder.BuildLocal -logFile "$PROJ/Logs/build.log"
```

Check the Unity log for `error CS` compile errors first: a compile error in any editor script makes every `-executeMethod` fail.

In the editor: `Tools > Beavercreek > Validate Course Scene`, `GSP > Build Course` (interactive build with pre-checks), `GSP > Add OPCD Meshes` (imports Blender FBX meshes), `GSP > Post Processing Selector`, `Tools > GKD - Add Tees, Pins, OB, Hazards`, `Tools > Course Overrides Editor`.

Editor log: `%LOCALAPPDATA%/Unity/Editor/Editor.log`. Known noise that is not from project code:
- A `NullReferenceException at EditorToolsDLL.EULA..cctor` on each domain reload. It comes from the OPCD DLL; the EULA is already accepted.
- Shader-fallback and `Arb_PostProcessingHelper.dll` "broken assembly" messages, which appear only during a fresh Library import.

The machine has no Python, so use bash/grep or PowerShell for scripting. `gh` is not installed.

There are no automated tests. "Testing" means running the validator, then playing the course in GSPro: every hole from each tee set, green speeds and slopes, bunker/water/OB penalties, and frame rate.
