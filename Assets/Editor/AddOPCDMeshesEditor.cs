using UnityEngine;
using UnityEditor;
using System.IO;

public class AddOPCDMeshesEditor : EditorWindow
{
    private string selectedFolder = "";

    [MenuItem("GSP/Add OPCD Meshes", false, 1)]
    public static void ShowWindow()
    {
        GetWindow<AddOPCDMeshesEditor>("Add OPCD Meshes");
    }

    void OnGUI()
    {
        EditorGUILayout.LabelField("Select Folder Containing FBX Files", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        if (GUILayout.Button("Select Folder"))
        {
            string path = EditorUtility.OpenFolderPanel("Select Folder with FBX Files", "Assets", "");
            if (!string.IsNullOrEmpty(path))
            {
                if (path.StartsWith(Application.dataPath))
                {
                    selectedFolder = "Assets" + path.Substring(Application.dataPath.Length);
                }
                else
                {
                    EditorUtility.DisplayDialog("Invalid Folder", "Please select a folder inside your project's Assets directory.", "OK");
                }
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Selected Folder:", selectedFolder);
        EditorGUILayout.Space();

        GUI.enabled = !string.IsNullOrEmpty(selectedFolder);
        if (GUILayout.Button("Add OPCD Meshes"))
        {
            AddMeshes();
        }
        GUI.enabled = true;
    }

    private void AddMeshes()
    {
        if (string.IsNullOrEmpty(selectedFolder))
        {
            EditorUtility.DisplayDialog("No Folder Selected", "Please select a valid folder containing FBX files.", "OK");
            return;
        }

        string[] fbxFiles = Directory.GetFiles(selectedFolder, "*.fbx", SearchOption.AllDirectories);
        if (fbxFiles.Length == 0)
        {
            EditorUtility.DisplayDialog("No FBX Files Found", "No .fbx files were found in the selected folder.", "OK");
            return;
        }

        // Find an available name (case-insensitive)
        string baseName = "OPCD Meshes";
        string finalName = GetUniqueName(baseName);

        // Create parent GameObject
        GameObject parent = new GameObject(finalName);
        parent.transform.position = Vector3.zero;
        Undo.RegisterCreatedObjectUndo(parent, "Create OPCD Meshes Parent");

        foreach (string filePath in fbxFiles)
        {
            string relativePath = filePath.Replace("\\", "/");
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(relativePath);
            if (prefab != null)
            {
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                if (instance != null)
                {
                    instance.transform.SetParent(parent.transform);
                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.identity;
                }
            }
        }

        EditorUtility.DisplayDialog("Success", $"Added all FBX meshes under '{finalName}' in the scene.", "OK");
    }

    private string GetUniqueName(string baseName)
    {
        int counter = 1;
        string newName = baseName;

        while (true)
        {
            bool exists = false;
            GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
            foreach (GameObject obj in allObjects)
            {
                if (obj.name.Equals(newName, System.StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists) break;

            counter++;
            newName = baseName + " (" + counter + ")";
        }

        return newName;
    }
}
