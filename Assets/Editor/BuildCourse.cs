using UnityEngine;
using UnityEditor;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using DefaultObjectScriptsDLL;
using System.Linq;
using SetMeshRuntimeDLL;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System.Globalization;




namespace BuildCourseDLL
{
    class BuildCourse : EditorWindow
    {

        public BuildCourseSaveLocation SaveLocation;
        public SceneAsset MyScene;
        string MyScenenametext;
        string Myscenenamepath;
        // string coursepath;
        public string gspdir;
        string coursepathnew;
        private bool BuildError = false;
        public static int TerrainCount = 0;
        public static int Terrainposition = 0;
        public static string []TerrainNameTxt;

        public static bool[] TerrainToggles;

        public static Terrain[] Terrains;



        [MenuItem("GSP/Build Course", false, 3)]

        static void Init()
        {
            UnityEditor.EditorWindow buildwindow = GetWindow(typeof(BuildCourse));
            buildwindow.position = new Rect(100, 100, 450, 600);
            buildwindow.Show();

            Terrains = FindObjectsOfType<Terrain>();


            if (Terrains.Length > 0)
            {
                TerrainCount = Terrains.Length;
                TerrainToggles = new bool[Terrains.Length];
                TerrainNameTxt = new string[Terrains.Length];

                for (int i = 0; i < TerrainCount; i++)
                {
                    TerrainToggles[i] = true;
                    TerrainNameTxt[i] = Terrains[i].gameObject.name;
                    Encryption.Terrains = Terrains;
                    
                }


            }
        }



        private void OnGUI()
        {

            SaveLocation = Resources.Load("OPCDThemes/Store/BuildCourseSaveLocation", typeof(BuildCourseSaveLocation)) as BuildCourseSaveLocation;
            EditorUtility.SetDirty(SaveLocation);
            gspdir = SaveLocation.GSPCoursesDirectory;
            GUILayout.Space(10);

            EditorGUI.LabelField(new Rect(3, 10, position.width - 10, 20), "Course Directory", SaveLocation.GSPCoursesDirectory);

            GUILayout.Space(30);
            if (GUILayout.Button("Change Save Location"))
            {
                gspdir = EditorUtility.OpenFolderPanel("Course Directory", gspdir, "");
                SaveLocation.GSPCoursesDirectory = gspdir;
                EditorUtility.SetDirty(SaveLocation);
            }
            if (GUILayout.Button("Restore Default Location"))
            {
                gspdir = "C:/GSProV1/Core/GSP/Courses";
                SaveLocation.GSPCoursesDirectory = gspdir;
                EditorUtility.SetDirty(SaveLocation);
            }

            MyScene = (SceneAsset)EditorGUI.ObjectField(new Rect(3, 140, position.width - 10, 20), "Scene File", MyScene, typeof(SceneAsset), true);
            //MyScene = (SceneAsset)EditorGUILayout.ObjectField(MyScene, typeof(SceneAsset), true);
            if (!MyScene)
            {
                GUILayout.Space(120);
                GUILayout.Label("                                    No Scene Selected");
                GUILayout.Space(20);
                EditorGUILayout.LabelField(" Please drag your Unity Scene from the Project Folder into the slot");
                EditorGUILayout.LabelField(" above or alternatively click the radio button to the right ");
                EditorGUILayout.LabelField(" of where it says None and select your Scene File ");
                GUILayout.Space(50);
                if (GUILayout.Button("Cancel"))
                {
                    EditorWindow.GetWindow<BuildCourse>().Close();
                }
                return;
            }

           


            GUILayout.Space(150);
            GUILayout.Label("                                    Terrain Colliders", EditorStyles.boldLabel);

            if (Terrains.Length > 0)
            {

                for (int i = 0; i < TerrainCount; i++)
                {

                    Terrainposition = (i * 20) + 260;

                   

                    TerrainToggles[i] = EditorGUI.ToggleLeft(new Rect(110, Terrainposition, position.width - 6, 20), "Disable " + TerrainNameTxt[i] + " Collider", TerrainToggles[i]);



                }

            }


            GUILayout.Space(220);




            if (GUILayout.Button("Build Course"))
            {
                try
                {
                    int step = 0;
                    int totalSteps = 8; // Number of progress steps

                    // STEP 1 - Remote course name check
                    EditorUtility.DisplayProgressBar("Build Course", "Pre Build Checks In Progress...", ++step / (float)totalSteps);
                    WWW www = new WWW("https://pakgolfstudios.com/wp-json/coursefolder-extractor/v1/extract ");
                    while (!www.isDone) { } // wait for www to finish

                    if (!string.IsNullOrEmpty(www.error))
                    {
                        if (EditorUtility.DisplayDialog("WARNING " + www.error,
                            "Unable to Complete Course Name Check Service.\nThere is a risk the current Course name and associated folder is already in use in GSPro. Please try to resolve connectivity issues prior to building final version to ensure there is no clash with an existing course",
                            "Continue"))
                        {
                            // continue if user clicks Continue
                        }
                        else
                        {
                            // user cancelled, stop build
                            return;
                        }
                    }
                    else
                    {
                        string currentfolder = MyScene.name;
                        string coursenamesinuse = www.text;
                        RootObject rootobject = JsonUtility.FromJson<RootObject>(coursenamesinuse);
                        string[] usednames = rootobject.folders;

                        EditorUtility.DisplayProgressBar("Build Course", "Verifying Course Folder/Name Not In Use...", ++step / (float)totalSteps);

                        foreach (string foldername in usednames)
                        {
                            if (foldername.ToLower() == currentfolder.ToLower())
                            {
                                if (EditorUtility.DisplayDialog("Course Name Already In Use",
                                    "The selected Scene name is already in use in GSPro.\nOnly Continue if you are updating an existing Released Course, else please save your scene as a different file name before attempting to rebuild",
                                    "Exit Build Course Tool", "Course Update - Continue"))
                                {
                                    EditorWindow.GetWindow<BuildCourse>().Close();
                                    return;
                                }
                                else
                                {
                                    // user chose to continue updating existing course
                                }
                            }
                        }
                    }

                    // STEP 3 - Validate splines
                    EditorUtility.DisplayProgressBar("Build Course", "Validating Splines...", ++step / (float)totalSteps);

                    List<GameObject> splines = FindObjectsOfType<GameObject>().Where(a => a.name.Contains("Spline_") && a.GetComponent<MeshFilter>() != null).ToList();
                    List<string> ErrorSplines = new List<string>();
                    GameObject parentFolder = null;
                    List<GameObject> parentFolders = new List<GameObject>();
                    List<string> ErrorParents = new List<string>();

                    foreach (GameObject spline in splines)
                    {
                        if (spline.transform.parent != null)
                        {
                            parentFolder = spline.transform.parent.gameObject;
                            if (parentFolder != null)
                            {
                                if (!parentFolders.Contains(parentFolder))
                                {
                                    parentFolders.Add(parentFolder);
                                }
                            }
                        }
                        // Check for null mesh
                        MeshFilter mf = spline.GetComponent<MeshFilter>();
                        if (mf.sharedMesh == null)
                        {
                            Debug.LogError("Missing mesh on " + spline.name, spline);
                            ErrorSplines.Add(spline.name + " has no Mesh assigned to its Mesh Filter");
                        }

                        // Check for mesh collider
                        MeshCollider col = spline.GetComponent<MeshCollider>();
                        if (col == null)
                        {
                            Debug.LogError("Missing mesh collider on " + spline.name, spline);
                            ErrorSplines.Add(spline.name + " has no Mesh Collider assigned");
                        }
                    }

                    if (ErrorSplines.Count > 0)
                    {
                        if (ErrorSplines.Count <= 25)
                        {
                            string result = string.Join("\n", ErrorSplines);
                            if (EditorUtility.DisplayDialog("OPCD Spline Errors", "The following Splines have the following errors:\n\n" + result, "Cancel Build", "Ignore and Build"))
                            {
                                return;
                            }
                        }
                        else
                        {
                            if (EditorUtility.DisplayDialog("Spline Errors", "There are " + ErrorSplines.Count + " splines with errors.\nPlease check Scene and Console and assign meshes or colliders as detailed", "Ignore and Build", "Cancel Build"))
                            {
                                // continue
                            }
                            else
                            {
                                return;
                            }
                        }

                        if (EditorUtility.DisplayDialog("WARNING", "Are you sure? There are " + ErrorSplines.Count + " splines with errors, this could cause severe game issues", "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }
                    }

                    // STEP 4 - Validate mesh parents
                    EditorUtility.DisplayProgressBar("Build Course", "Checking Mesh Parents...", ++step / (float)totalSteps);

                    if (parentFolders.Count > 0)
                    {
                        foreach (GameObject parent in parentFolders)
                        {
                            Component[] components = parent.GetComponents<Component>();
                            if (components.Length > 1)
                            {
                                Debug.LogError("Extra components on " + parent.name, parent);
                                ErrorParents.Add(parent.name + " has additional components that need to be removed");
                            }
                        }
                    }

                    if (ErrorParents.Count > 0)
                    {
                        string result = string.Join("\n", ErrorParents);
                        if (EditorUtility.DisplayDialog("OPCD Mesh Parent Errors", "The following Mesh Parents have the following errors:\n\n" + result, "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }
                        if (EditorUtility.DisplayDialog("WARNING", "Are you sure? There are " + ErrorParents.Count + " Mesh Parents with errors, this could cause severe game issues", "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }
                    }

                    // STEP 5 - Validate colliders
                    EditorUtility.DisplayProgressBar("Build Course", "Checking Scene Colliders...", ++step / (float)totalSteps);

                    Collider[] SceneColliders = FindObjectsOfType<Collider>();
                    List<string> ErrorGOs = new List<string>();
                    List<GameObject> ErrorGameObjects = new List<GameObject>();

                    foreach (Collider TestCol in SceneColliders)
                    {
                        if (TestCol.GetType() != typeof(TerrainCollider) && TestCol.GetType() != typeof(CharacterController))
                        {
                            if (TestCol.sharedMaterial == null)
                            {
                                ErrorGOs.Add(TestCol.gameObject.name);
                                ErrorGameObjects.Add(TestCol.gameObject);
                            }
                        }
                    }

                    if (ErrorGOs.Count > 0)
                    {
                        foreach (var ErrorObj in ErrorGameObjects)
                        {
                            Debug.LogError(ErrorObj.name + " collider has no Physics Material set on its Collider", ErrorObj);
                        }
                    }

                    if (ErrorGOs.Count > 25)
                    {
                        if (EditorUtility.DisplayDialog("Collider Errors", "There are " + ErrorGOs.Count + " Colliders missing Physic Materials.\nPlease check Scene and assign Physics Materials", "Ignore and Build", "Cancel Build"))
                        {
                            // continue
                        }
                        else
                        {
                            return;
                        }
                    }

                    if (ErrorGOs.Count > 0 && ErrorGOs.Count <= 25)
                    {
                        string result = string.Join("\n", ErrorGOs);
                        if (EditorUtility.DisplayDialog("Collider Errors", "The following objects have colliders with missing physics materials:\n\n" + result, "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }

                        if (EditorUtility.DisplayDialog("WARNING", "Are you sure? There are " + ErrorGOs.Count + " colliders with missing physics materials, this could cause severe game issues", "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }
                    }

#if STIX_GRASS_SHADER
                    // STEP 6 - Validate grass shader materials
                    EditorUtility.DisplayProgressBar("Build Course", "Checking Grass Renderer Materials...", ++step / (float)totalSteps);

                    StixGames.GrassShader.GrassRenderer[] GrassRenderers = FindObjectsOfType<StixGames.GrassShader.GrassRenderer>();
                    List<string> ErrorRends = new List<string>();
                    List<GameObject> ErrorRendsGameObjects = new List<GameObject>();

                    foreach (var GrassRend in GrassRenderers)
                    {
                        if (GrassRend.Material == null)
                        {
                            ErrorRends.Add(GrassRend.gameObject.name);
                            ErrorRendsGameObjects.Add(GrassRend.gameObject);
                        }
                    }

                    if (ErrorRends.Count > 0)
                    {
                        foreach (var ErrorRendObj in ErrorRendsGameObjects)
                        {
                            Debug.LogError(ErrorRendObj.name + " Grass Renderer is Missing a 3DG Material", ErrorRendObj);
                        }

                        string result = string.Join("\n", ErrorRends);
                        if (EditorUtility.DisplayDialog("3DG Errors", "The following objects have Grass Renderers with no 3DG Material set:\n\n" + result, "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }

                        if (EditorUtility.DisplayDialog("WARNING", "Are you sure? There are " + ErrorRends.Count + " Grass Renderers with missing 3DG materials, this could cause severe game issues", "Cancel Build", "Ignore and Build"))
                        {
                            return;
                        }
                    }
#endif

                    // STEP 7 - Clean temporary holders
                    EditorUtility.DisplayProgressBar("Build Course", "Cleaning Temporary Objects...", ++step / (float)totalSteps);

                    GameObject TempOOBHaz = GameObject.Find("TEMP HOLDER FOR OOB AND HAZARDS");
                    GameObject TempTeePin = GameObject.Find("TEMP HOLDER FOR TEES AND PINS");
                    if (TempOOBHaz != null)
                    {
                        DestroyImmediate(TempOOBHaz);
                    }
                    if (TempTeePin != null)
                    {
                        DestroyImmediate(TempTeePin);
                    }

                    // STEP 8 - Build bundle
                    EditorUtility.DisplayProgressBar("Build Course", "Building bundle...", ++step / (float)totalSteps);

                    Encryption.MyScene = MyScene;
                    Encryption.gspdir = gspdir;
                    Encryption.TerrainToggles = TerrainToggles;
                    Encryption.DisableTerrains();

#if VEGETATION_STUDIO_PRO
        AwesomeTechnologies.ColliderSystem.ColliderSystemPro collidersystem = FindObjectOfType<AwesomeTechnologies.ColliderSystem.ColliderSystemPro>();
        if (collidersystem != null)
            collidersystem.enabled = true;
#endif

                    AssetBundleLogSaver.StartLogging();

                    bool BuildError = false;

                    try
                    {
                        Encryption.BuildBundle();
                    }
                    catch
                    {
                        GameObject ArbWind = GameObject.Find("ArboreumWindActivator");
                        GameObject SceneWindZone = (GameObject)Instantiate(Resources.Load<GameObject>("SceneWindZone"), new Vector3(0, 0, 0), Quaternion.identity);
                        SceneWindZone.name = "SceneWindZone";

                        ArbWind.GetComponent<ArboreumWind>().FindWindZone();
                        Debug.LogError("Course Build Process Failed. See Log for details.");
                        BuildError = true;
                    }

                    ParseEditorLogForLastSceneSize();

#if VEGETATION_STUDIO_PRO
        AwesomeTechnologies.VegetationSystem.VegetationSystemPro vegetationSystempro = FindObjectOfType<AwesomeTechnologies.VegetationSystem.VegetationSystemPro>();
        if (vegetationSystempro != null)
        {
            vegetationSystempro.SelectedWindZone = FindObjectOfType<WindZone>();
            vegetationSystempro.UpdateWindSettings();
            vegetationSystempro.RefreshVegetationSystem();
        }
#endif
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    System.GC.Collect();
                    Encryption.CleanUpDirectory();

                 

                    EditorWindow.GetWindow<BuildCourse>().Close();

                    if (!BuildError)
                    {
                        Debug.Log("Course Build Completed");
                    }
                    else
                    {
                        Debug.Log("Course Build Error - See Log: " + AssetBundleLogSaver.logFilePath);
                    }

                    AssetBundleLogSaver.StopLogging();
                    AssetBundleLogSaver.PrintLogFilePath();
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }
            }



        }

        [System.Serializable]
        public class RootObject
        {

            public string [] folders;
            

        }

        private static void ParseEditorLogForLastSceneSize()
        {
            // Locate the Editor.log file
            string logPath = GetEditorLogPath();
            if (string.IsNullOrEmpty(logPath) || !File.Exists(logPath))
            {
                Debug.LogError("Editor.log file not found.");
                return;
            }

            // Read the log content safely
            string logContent = SafeReadEditorLog(logPath);

            if (string.IsNullOrEmpty(logContent))
            {
                Debug.LogError("Editor.log content could not be read.");
                return;
            }



            // Regex to find "Level 0" scene size entries, allowing GB or MB
            string pattern = @"Level 0 '([^']+)' uses ([\d\.]+) (GB|MB) compressed / ([\d\.]+) (GB|MB) uncompressed\.";
            Regex regex = new Regex(pattern);

            // Apply regex and debug matches
            MatchCollection matches = regex.Matches(logContent);

            if (matches.Count == 0)
            {
                Debug.LogWarning("No matches found! Check if the line formatting in the log file is consistent with the regex.");
                return;
            }

            Match lastMatch = null;
            foreach (Match match in matches)
            {
                // Keep track of the last match
                lastMatch = match;
            }

            if (lastMatch != null)
            {
                string scenePath = lastMatch.Groups[1].Value;

                // Compressed size
                float compressedSize = float.Parse(lastMatch.Groups[2].Value, CultureInfo.InvariantCulture);
                string compressedUnit = lastMatch.Groups[3].Value;
                if (compressedUnit == "MB") compressedSize /= 1024f;  // Normalize to GB

                // Uncompressed size
                float uncompressedSize = float.Parse(lastMatch.Groups[4].Value, CultureInfo.InvariantCulture);
                string uncompressedUnit = lastMatch.Groups[5].Value;
                if (uncompressedUnit == "MB") uncompressedSize /= 1024f;  // Normalize to GB

                // Warning if uncompressed size exceeds 4GB
                if (uncompressedSize > 4.0f)
                {
                    Debug.LogWarning("Warning: Scene " + scenePath + " exceeds 4GB Uncompressed size!");
                    Debug.LogWarning("SceneName = " + scenePath + " :Compressed Size = " + compressedSize.ToString("F2") + "GB" + " :Uncompressed Size = " + uncompressedSize.ToString("F2") + "GB");
                }
                else
                {
                    Debug.Log("SceneName " + scenePath + " file size check completed, Uncompressed size does not exceed 4GB");
                    Debug.Log("SceneName = " + scenePath + " :Compressed Size = " + compressedSize.ToString("F2") + "GB" + " :Uncompressed Size = " + uncompressedSize.ToString("F2") + "GB");
                }
            }
        }

        private static string SafeReadEditorLog(string logPath)
        {
            try
            {
                using (FileStream fileStream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader reader = new StreamReader(fileStream))
                {
                    return reader.ReadToEnd();
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Failed to read Editor.log file: {ex.Message}");
                return string.Empty;
            }
        }

        private static string GetEditorLogPath()
        {
            string logPath = string.Empty;

            if (Application.platform == RuntimePlatform.WindowsEditor)
            {
                logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Unity"
                );
                logPath = Path.Combine(logPath, "Editor");
                logPath = Path.Combine(logPath, "Editor.log");
            }
            else if (Application.platform == RuntimePlatform.OSXEditor)
            {
                logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Personal),
                    "Library"
                );
                logPath = Path.Combine(logPath, "Logs");
                logPath = Path.Combine(logPath, "Unity");
                logPath = Path.Combine(logPath, "Editor.log");
            }

            return logPath;
        }

        public static class AssetBundleLogSaver
        {
            private static string timeStamp = System.DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            public static string logFilePath = Path.Combine(Application.dataPath, "BuildLogs", "CourseBuildLog_"+timeStamp+".txt");

            // Start logging
            public static void StartLogging()
            {
                // Ensure the BuildLogs directory exists
                string directoryPath = Path.GetDirectoryName(logFilePath);
                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                }

                Application.logMessageReceived += LogToFileHandler;
                
            }

            // Stop logging
            public static void StopLogging()
            {
                Application.logMessageReceived -= LogToFileHandler;

#if UNITY_EDITOR
                UnityEditor.AssetDatabase.Refresh();
#endif

            }

            // Log handler
            private static void LogToFileHandler(string logString, string stackTrace, LogType type)
            {
                File.AppendAllText(logFilePath, $"{System.DateTime.Now} [{type}] {logString}\n");
            }

            // Helper to print the log file path
            public static void PrintLogFilePath()
            {
                Debug.Log($"Log file saved at: {logFilePath}");
            }
        }

    }

   
}
