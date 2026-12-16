using UnityEngine;
using UnityEditor;
using System.IO;
using System;
using System.Security.Cryptography;
using DefaultObjectScriptsDLL;


    class ReleaseNotes : EditorWindow
    {

    Vector2 scrollPosition = Vector2.zero;


    [MenuItem("Tools/Release Notes", false, -10)]

        static void Init()
        {

        UnityEditor.EditorWindow releasenotes = GetWindow(typeof(ReleaseNotes));
        releasenotes.position = new Rect(100, 100, 1100, 550);
        releasenotes.Show();
    }

    private void OnGUI()
    {

       
        EditorGUIUtility.labelWidth = 980;
        scrollPosition = GUILayout.BeginScrollView(scrollPosition, false, false, GUILayout.Height(500));

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 2025_12_02 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Stix Grass Shader 2.10 support");

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 2025_11_17 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Add OPCD Meshes Tool: New tool to add OPCD Meshes to scene, automating previous method");
        EditorGUILayout.LabelField(" Build Course Tool: International decimal formatting fix");
        EditorGUILayout.LabelField(" Build Tool DLL: Improved Memory Management during build process, improved Encryption speeds");
        EditorGUILayout.LabelField(" GSP - Post Processing Selector Tool - New tool to allow the easy choosing of PPV and quick edit shortcuts");
        EditorGUILayout.LabelField(" Dir Light and TOD defaults set more neutral to midday time of day to reduce in/out of sun variance");
        EditorGUILayout.LabelField(" v4 Sunny Pop Post Process Volume (PPV) added and set as default for a 'richer'stock look when at new TOD");
        EditorGUILayout.LabelField(" v4 Sunny Bright Post Process Volume (PPV) added as an option to push the brightness even further");
        EditorGUILayout.LabelField(" v4 Golden Hour Post Process Volume (PPV) added as an demostration of the possibilities of PPV");
        EditorGUILayout.LabelField(" Blue Sky Bright Skybox Material Added and set as default to compliment adjusted PPV");
        EditorGUILayout.LabelField(" Aborist Helper: Updated to Nov8-2025 version (latest at time of update) incorporate Import Veg Positions and PPV Import/Export");
        EditorGUILayout.LabelField(" Multi Distance Measure Tool - Material Instancing and Color Updates for sphere and line renderer");
        EditorGUILayout.LabelField(" Course Overrides - Default Pin texture added to reduce 'blowout'");
        EditorGUILayout.LabelField(" New Water Fountain Asset");
        EditorGUILayout.LabelField(" Minor Material setting tweaks and bug fixes");

        GUILayout.Space(20);

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 2025_09_24 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Wander AI: Trigger Exit Bug fix");
        EditorGUILayout.LabelField(" Collider Hit Script:  Animation delay added to prevent exit trigger cancelling animations before they ran");
        EditorGUILayout.LabelField(" Tee and Green Checker: Stimp Checker Shader and Values adjusted in line with new GK values");
        EditorGUILayout.LabelField(" DeereFence Tag amended");
        EditorGUILayout.LabelField(" Aborist Helper: Updated to Aug3-2025 version (latest at time of update");
        EditorGUILayout.LabelField(" Build Course Tool: .unity3d file release for deletion logic adjusted");
        EditorGUILayout.LabelField(" Build Course Tool: Master Course List web server address updated, courtesty of pakgolfstudios.com");



        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 2025_07_19 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Directional Light strength down to 1.4, and an increase in the Exposure within the Sunny Glow Post Processing Volume up to 2.5");

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 2025_06_24 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Build Course Tool: Bug fix to account for Biome Mask from Mesh naming conventions causing a build tool hang");

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 2025_06_21 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Directional Light Prefab: Shadow Bias Setting adjusted to improve shadow accuracy, default colour set to 255,255,241");
        EditorGUILayout.LabelField(" Directional Light Prefab: Intensity adjusted to 1.7 to account for Time Adjust change and more stylised default lighting");
        EditorGUILayout.LabelField(" Directional Light Prefab: Shadow Intensity adjusted to 0.85 to account for lighting changes and more stylised default lighting");
        EditorGUILayout.LabelField(" Directional Light Prefab: Volumetric Light support re-added at subtle default value. Experiment with caution");
        EditorGUILayout.LabelField(" Time Adjust: Values altered for longer time of day and default set to 1000 for more stylised default lighting");
        EditorGUILayout.LabelField(" VertStreamsEditor: Fix to recalculate Normals on Bake vertex painting to account for Vert Paint Deform function mesh adjustments");
        EditorGUILayout.LabelField(" VertStreamsEditor: Addition of Checkbox for the above to disable in the event of custom Normal work having been completed");
        EditorGUILayout.LabelField(" Mesh Conform Tools: Fix to recalculate Normals on Conform Mesh to Terrain mesh adjustments");
        EditorGUILayout.LabelField(" SetMeshMaterials: Minor Bug Fixes");
        EditorGUILayout.LabelField(" SetMeshMaterials: Pot Bunker Blend Set Default Materials fixed");
        EditorGUILayout.LabelField(" SetMeshMaterials: Auto Generated Outer Meshes GUI field for allowing user set Material and Physics settings");
        EditorGUILayout.LabelField(" SetMeshMaterials: Change to default BlendTo Materials via dropdown now creates new Material with correct name and associated SO");
        EditorGUILayout.LabelField(" ShowVertexColors Editor: Fix to prevent double clicking the Show Vertex Colors from locking in the VertPaintPreview Material");
        EditorGUILayout.LabelField(" ShowVertexColors Editor: Additional checks for GameObject materials before applying VertPaintPreview Material");
        EditorGUILayout.LabelField(" Vertex Instance Streams: Update Mesh After Import and Bake Paint to Mesh now allow multi object selection and application");
        EditorGUILayout.LabelField(" Build Course Tool: Terrain search now finds all terrains and allows disable/enable of colliders for all");
        EditorGUILayout.LabelField(" Build Course Tool: Pre build check for missing colliders, physics and meshes on GameObjects");
        EditorGUILayout.LabelField(" Build Course Tool: Pre build check for Parent Object Rogue Components");
        EditorGUILayout.LabelField(" Build Course Tool: Pre build check for missing 3DG materials");
        EditorGUILayout.LabelField(" Build Course Tool: Existing Course Name check via Pakman JSON");
        EditorGUILayout.LabelField(" Build Course Tool: Compression Method changed for improved load times at the expense of file size (estimated 50% load time gain, 30% file size gain");
        EditorGUILayout.LabelField(" Build Course Tool: Improved Error logging and addition of BuildLogs for post build evaluation");
        EditorGUILayout.LabelField(" Buildings: Ranches and House 3 and House 4 source FBXs adjusted to allow proper 1 1 1 scaling for instancing");
        EditorGUILayout.LabelField(" Human Height Indicator: Scale Factor reduced slighly to reduce size of height indicator to 6ft");
        EditorGUILayout.LabelField(" Main Camera Camera Control Script: Modified to improve remote working and normalise functionality with Sceneview, GreenKeeper and GSPro");
        EditorGUILayout.LabelField(" Main Camera Camera Volume Light Renderer: Addtional script for Volumetric Light support");
        EditorGUILayout.LabelField(" Waterfall: Waterfall prefab and Custom modified AA scroll shaders added");
        EditorGUILayout.LabelField(" GKD - Add tees, pins, hazards, OOB:  Update to reflect Course Overrides Tee Marker Width Setting");
        EditorGUILayout.LabelField(" GKD - Add tees, pins, hazards, OOB:  Additional functionality courtesty of @lachneran ");
        EditorGUILayout.LabelField(" VehicleToWaypoint:  Added a check to avoid bug from repetitively adding a destination if a vehicle has a delay on it");
        EditorGUILayout.LabelField(" VehicleToWaypoint:  Changed Delayed start routine so time delay if based on time level was load not game started");
        EditorGUILayout.LabelField(" Overhead Image Creator:  New and Improved tool. How to Video in the Overhead Image Generator Folder");
        EditorGUILayout.LabelField(" Texture Packer:  Labels adjusted");
        EditorGUILayout.LabelField(" ArboreumWind: Script adjusted to also be an NM Wind Activator for abailty to show effects of wind on NM shaders");
        EditorGUILayout.LabelField(" WIP - WanderAI: Updated to include new ColliderHitScript for direct meshcollider triggering of sound and animation ");
        EditorGUILayout.LabelField(" WanderAI: Deer Demo prefab, and Ball0 game ball replica updated with better settings and overall setup");
        EditorGUILayout.LabelField(" Arborist - Show Vegetation Positions: New tool to show the position of Arborist Planting positions in Editor");
        EditorGUILayout.LabelField(" MultiPoint Distance Measure Tool - new tool to allow click and measure of distances in scene view");



        GUILayout.Space(20);


        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 11_01 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Texture Packer: Forced format to PNG, dropdown option removed");
        EditorGUILayout.LabelField(" Create New Blend: Bug fix for issue that could cause missing materials on Blends if a New Blend was created that had been created previously");

        GUILayout.Space(20);

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 09_19 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" All DLL update: Debug log databases added for easier debugging");
        EditorGUILayout.LabelField(" Mesh Channel Store Update Materials: Button now forces a refesh of the Vertex Colors script to further prevent possible Race Conditions");
        GUILayout.Space(20);

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 09_07 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" SetMeshMaterials: Fix for Race Condition where Show Vertex Colors still detected original imported materials on mesh after a Setmesh causing Vert Paint Issues on 1st run");
        GUILayout.Space(20);

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 09_01 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" SetMeshMaterials: Fix for Outer Meshs set to Concrete - Physics wasnt being set");
        EditorGUILayout.LabelField(" SetMeshMaterials: Removed Blend Materials slots, unneeded as functionality handled by Drop Down selection boxes");
        EditorGUILayout.LabelField(" Blend Material Names: All default Blend Material names now reflect the Blend From and Blend To Materials as they would if created by the Create New Blend button");
        EditorGUILayout.LabelField("                                  This prevents a rare bug on Update Materials, and also ensures better material cohesion after a Set Default Materials function use");
        EditorGUILayout.LabelField(" Show Vertex Colors Script: Fix for Show Vertex Colors not updating Mesh Materials correctly resulting in meshes reverting to incorrect materials");
        EditorGUILayout.LabelField(" Show Vertex Colors Script: Fix for Show Vertex Colors retaining Vertex Preview Colors when Opening Vert Painter when Show Vertex Colors was selected");
        EditorGUILayout.LabelField(" Course Overrides: Addition of New Tee Marker Width variable allowing the setting of the distance between markers. Note all markers will be affected, can be seen in preview");
        EditorGUILayout.LabelField(" Tools - GKD Add Tees, Pins, OB, Hazards: Addition of ability to import Hazard and OB spline locations from existing GKD file");
        EditorGUILayout.LabelField(" Tools - GKD Add Tees, Pins, OB, Hazards: Addition of ability to Plant Red Hazard and White OB Stakes at Marker positions from GKD Splines");
        EditorGUILayout.LabelField(" Set Default Materials: Bridge Woood Type 1 Wall Material fixed to assign correct material, Wood instead of Stone");
        EditorGUILayout.LabelField(" Set Default Materials: Now automatically updates or creates new blends as required and automatically does Update Materials functionality for SO generation");
        EditorGUILayout.LabelField(" Stix 3DG Auto Mod: Bug fix for issue that prevented Layer to be changed from the auto assigned layer 18 to users chosen layer");
        EditorGUILayout.LabelField(" Fountain Prefab: WaterSplash Renderer Order Layer set to 5 to prevent clipping with Water Planes");
        EditorGUILayout.LabelField(" OPCD MAHS Fairway-default Material: Red Channel Color Tint fixed to provide clearer difference between Fairway and Green");
        EditorGUILayout.LabelField(" GSP - Build Course: Attempt to recover from a build error and have tool recover and repair SceneWindZone and ArboreumWindActivator even in the event of a build failure");
        GUILayout.Space(20);

        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 07_01 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Terrain - Export Terrain to OBJ...: Tool overhaul to provide more consistent position data of Outer Terrains for use with OPCD Tools");
        EditorGUILayout.LabelField(" Show Vertex Color Script: Fix for if Vertex Painter is closed when on a different mesh to what it was opened on, and that mesh was not activated for vertex painting");
        EditorGUILayout.LabelField(" Vertex Painter: Warning Popup if a non mesh is selected in heirachy when Vertex Painter is open, prevents a null error and possible lock out of Painter tool");
        EditorGUILayout.LabelField(" Vertex Painter: Refresh Preview Button/ Automation when selecting another mesh with the Painter open. If mesh was previously painted will need to click Refresh Button ");
        EditorGUILayout.LabelField(" NVOcean: Late notice - Open Source Ocean Shader and Prefabs added to project previously - NVOcean Folder in Assets (Note animation only occurs at runtime/playmode) ");
        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 06_12 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Tools - Force Stix 3DG Tool Update: New Window that allows manual forced update/fix of Stix 3DG tools if broken");
        EditorGUILayout.LabelField(" Show Vertex Color Script: Removal of debugging tools ");
        EditorGUILayout.LabelField(" GSP - Build Course: Build Course Window set to fixed size to prevent unity scaling issue ");
        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 06_09 - Release Notes: ",EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" Tools - Release Notes: New Window that shows Release Notes for Base Project versions");
        EditorGUILayout.LabelField(" Tools - GKD Add Tees and Pins: New Tool to visualise GKD set pins, tees and range positions ");
        EditorGUILayout.LabelField(" Set Mesh Materials: Terrain Size can now be decimal values, not just whole numbers");
        EditorGUILayout.LabelField(" Vertex Painter: Show 3d Preview -  New methodology, improved performance");
        GUILayout.Space(20);
        EditorGUILayout.LabelField(" 06_01 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" EULA Agreement: Terms and Conditions agreement system on Project open");
        EditorGUILayout.LabelField(" Show Vertex Color Script: Buttons disabled when Vertex Painter is open ");
        EditorGUILayout.LabelField(" Show Vertex Color Script: Hide Vertex Painting button now clears all objects Vertex Color previews");
        EditorGUILayout.LabelField(" Set Mesh Materials: SO Creation bug realting to OuterMesh meshes fixed");
        EditorGUILayout.LabelField(" Set Mesh Materials: Window scaling adjustment to allow 125% scaling support");
        EditorGUILayout.LabelField(" OPCD MAHS Materials: Material tweaks, Slope power values set to more usuable defaults and blends matched");
        EditorGUILayout.LabelField(" Vertex Painter: Brush Visualisation bug fix");
        
        GUILayout.Space(20);
        EditorGUILayout.LabelField(" Version 05_09 - Release Notes: ", EditorStyles.boldLabel);
        EditorGUILayout.LabelField(" V4 Secure Base Project DLL Based scripts implemented ");
        EditorGUILayout.LabelField(" Minor Bug Fixes ");

        GUILayout.EndScrollView();
        GUILayout.Space(20);
        



    }
    }

