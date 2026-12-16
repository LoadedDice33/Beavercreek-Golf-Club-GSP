using UnityEngine;
using UnityEditor;
using System.Collections;
using System.IO;
using UnityEngine.Rendering.PostProcessing;

public class StimpShaderSwap : EditorWindow
{

    GameObject MainTerrain;
    GameObject PostProcessingGO;
    SlopeShader[] ActiveSlopeShaders;
    Renderer gorenderer;
    Collider gocollider;



    [MenuItem("GSP/Tee and Green Checker")]
    static void Init()// 
    {
        UnityEditor.EditorWindow window = GetWindow(typeof(StimpShaderSwap));
        window.position = new Rect(300, 80, 300, 650);
        window.Show();



        GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
        
        Component slopecheck;
        Collider col;
        string goname;






        foreach (GameObject go in allObjects)
        {
            goname = go.name;

            if (goname.Contains("Spline"))
            {

                col = go.GetComponent<Collider>();

                if (col != null)
                {

                    if (col.sharedMaterial.name.Contains("green") || col.sharedMaterial.name.Contains("tee"))
                    {

                        slopecheck = go.GetComponent<SlopeShader>();

                        if (slopecheck == null)
                        {
                            go.AddComponent<SlopeShader>();
                        }

                        go.GetComponent<SlopeShader>().ReStart();
                    }
                }

            }

        }

    }

    void OnInspectorUpdate()
    {
        Repaint();
    }

    void OnGUI()
    {
        GUILayout.Label("Set Stimp Materials", EditorStyles.boldLabel);
        EditorGUIUtility.labelWidth = 200;



        

        Terrain[] allterrains = UnityEngine.Object.FindObjectsOfType<Terrain>();
       

        foreach (Terrain terr in allterrains)
        {
            if (terr.gameObject.name.Contains("Terrain"))
            { MainTerrain = terr.gameObject; }
        }


        
        ActiveSlopeShaders = FindObjectsOfType<SlopeShader>();

        PostProcessingGO = GameObject.FindGameObjectWithTag("PostProcVol");




        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Hide Meshes To Edit Terrain", GUILayout.Width(200), GUILayout.Height(50)))
        {
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                gorenderer = goslopeshader.gameObject.GetComponent<Renderer>();
                gocollider = goslopeshader.gameObject.GetComponent<Collider>();

                gorenderer.enabled = false;
                gocollider.enabled = false;

            }
            Selection.activeGameObject = MainTerrain;
            EditorUtility.DisplayDialog("Import Unlowered Terrain", "********    VERY IMPORTANT     ********" + "\n" + "Import or restore your unlowered Main Terrain Heightmap before carrying out any Terrain Changes", "Close");
        }


        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Unhide Meshes", GUILayout.Width(180), GUILayout.Height(30)))
        {
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                gorenderer = goslopeshader.gameObject.GetComponent<Renderer>();
                gocollider = goslopeshader.gameObject.GetComponent<Collider>();

                gorenderer.enabled = true;
                gocollider.enabled = true;
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();



        GUILayout.Space(40);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Stimp 13 material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 1.7f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Stimp 12 material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 1.9f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Stimp 11 material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 2.0f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Stimp 10 material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 2.2f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Stimp 9 material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 2.5f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Stimp 8 material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 2.8f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Set Flat Material", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = false;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.MaxAngle = 0.1f;
                goslopeshader.enablegreenheighcolor();
            }

        }
        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Clear Stimp Shaders", GUILayout.Width(180), GUILayout.Height(30)))
        {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = true;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                goslopeshader.DisableHeightMap();
            }

        }


        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();
        GUILayout.Space(20);
        GUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();

        if (GUILayout.Button("Close", GUILayout.Width(180), GUILayout.Height(30)))
            {
            if (PostProcessingGO != null)
            {
                PostProcessingGO.GetComponent<PostProcessVolume>().enabled = true;
            }
            foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
            {
                gorenderer = goslopeshader.gameObject.GetComponent<Renderer>();
                gocollider = goslopeshader.gameObject.GetComponent<Collider>();

                gorenderer.enabled = true;
                gocollider.enabled = true;
                goslopeshader.DisableHeightMap();
            }

            EditorWindow.GetWindow<StimpShaderSwap>().Close();
            }

        GUILayout.FlexibleSpace();
        GUILayout.EndHorizontal();

    }

    void OnDestroy()
    {
        if (PostProcessingGO != null)
        {
            PostProcessingGO.GetComponent<PostProcessVolume>().enabled = true;
        }
        foreach (SlopeShader goslopeshader in ActiveSlopeShaders)
        {
            gorenderer = goslopeshader.gameObject.GetComponent<Renderer>();
            gocollider = goslopeshader.gameObject.GetComponent<Collider>();

            gorenderer.enabled = true;
            gocollider.enabled = true;
            goslopeshader.DisableHeightMap();
        }
    }

}

            
    