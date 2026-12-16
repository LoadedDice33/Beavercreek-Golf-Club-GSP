using System;
using System.IO;
using BuildCourseDLL;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Headless equivalent of GSP > Build Course (without its interactive pre-checks: run BeavercreekValidator first).
// Output folder: env BCGC_GSPRO_COURSES_DIR, else the OPCD default C:/GSProV1/Core/GSP/Courses.
//   Unity.exe -batchmode -projectPath . -executeMethod BeavercreekBuilder.BuildLocal -logFile Logs/build.log
// Note: the build removes the TEMP HOLDER marker objects from the open scene; it does not save the scene.
public static class BeavercreekBuilder
{
    public static void BuildLocal()
    {
        string outputRoot = Environment.GetEnvironmentVariable("BCGC_GSPRO_COURSES_DIR");
        if (string.IsNullOrEmpty(outputRoot)) outputRoot = "C:/GSProV1/Core/GSP/Courses";
        Directory.CreateDirectory(outputRoot);

        string scenePath = BeavercreekValidator.ScenePath;
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath);
        if (sceneAsset == null) throw new FileNotFoundException("Course scene not found.", scenePath);

        var terrains = UnityEngine.Object.FindObjectsOfType<Terrain>();
        if (terrains.Length == 0) throw new InvalidDataException("The course scene has no terrain.");

        BuildCourse.Terrains = terrains;
        BuildCourse.TerrainCount = terrains.Length;
        BuildCourse.TerrainToggles = new bool[terrains.Length];
        BuildCourse.TerrainNameTxt = new string[terrains.Length];
        for (int i = 0; i < terrains.Length; i++)
        {
            BuildCourse.TerrainToggles[i] = true;
            BuildCourse.TerrainNameTxt[i] = terrains[i].name;
        }

        foreach (var holder in new[] { "TEMP HOLDER FOR OOB AND HAZARDS", "TEMP HOLDER FOR TEES AND PINS" })
        {
            var go = GameObject.Find(holder);
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        Encryption.MyScene = sceneAsset;
        Encryption.gspdir = outputRoot.Replace('\\', '/');
        Encryption.Terrains = terrains;
        Encryption.TerrainToggles = BuildCourse.TerrainToggles;
        Encryption.DisableTerrains();
        Encryption.BuildBundle();
        Encryption.CleanUpDirectory();

        Debug.Log("Beavercreek GSPro course bundle built in " + outputRoot);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
