using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;


[ExecuteInEditMode]
public class CourseOverridesEditor : EditorWindow
{
    GameObject tee;
    GameObject pin;
    string[] _choices = new[] { "Default", "Black Tee Marker", "Blue Tee Marker", "White Tee Marker", "Yellow Tee Marker", "Green Tee Marker", "Red Tee Marker", "Junior Tee Marker", "Par3 Tee Marker" };
    int _choiceIndex = 0;
    static string selectedtee;
    static float TeeMarkerWidth;
    static GameObject BlackTeeMarker;
    static GameObject BlueTeeMarker;
    static GameObject GreenTeeMarker;
    static GameObject WhiteTeeMarker;
    static GameObject YellowTeeMarker;
    static GameObject RedTeeMarker;
    static GameObject JuniorTeeMarker;
    static GameObject Par3TeeMarker;
    static Texture2D FlagTexture; //512x512
    static Texture2D FlagPoleTexture; //32x32
    static Color FlagWrapColor;
    static GameObject ExampleTee;
   


    





    [MenuItem("Tools/Course Overrides Editor")]
    static void Init()
    {
        CourseOverridesEditor window = (CourseOverridesEditor)GetWindow(typeof(CourseOverridesEditor));
        window.position = new Rect(0, 80, 500, 700);
        window.Show();

        GameObject CourseOverridesGO;
        CourseOverridesGO = GameObject.Find("CourseOverrides");

        if (CourseOverridesGO == null)

        {
            CourseOverridesGO = Instantiate(Resources.Load<GameObject>("CourseOverrides"));
            CourseOverridesGO.name = "CourseOverrides";
            CourseOverridesGO.transform.position = new Vector3(0, 0, 0);
            

            


        }
        TeeMarkerWidth = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerWidth;
        BlackTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerBlack;
        BlueTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerBlue;
        GreenTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerGreen;
        WhiteTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerWhite;
        YellowTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerYellow;
        RedTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerRed;
        JuniorTeeMarker =  CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerJunior;
        Par3TeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerPar3;
        FlagTexture = CourseOverridesGO.GetComponent<CourseOverrides>().FlagTexture;
        FlagPoleTexture = CourseOverridesGO.GetComponent<CourseOverrides>().FlagPoleTexture;
        FlagWrapColor =  CourseOverridesGO.GetComponent<CourseOverrides>().FlagPoleRingColor;


        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

    }
    void OnGUI()
    {
        GUILayout.Space(5);
        GUILayout.Label("Select GameObjects you wish to override the in game Tees and Pin", EditorStyles.boldLabel);
        
        BlackTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 40, position.width - 6, 20), "Black Tee Marker", BlackTeeMarker, typeof(GameObject), true);
        BlueTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 60, position.width - 6, 20), "Blue Tee Marker", BlueTeeMarker, typeof(GameObject), true);
        GreenTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 80, position.width - 6, 20), "Green Tee Marker", GreenTeeMarker, typeof(GameObject), true);
        WhiteTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 100, position.width - 6, 20), "White Tee Marker", WhiteTeeMarker, typeof(GameObject), true);
        YellowTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 120, position.width - 6, 20), "Yellow Tee Marker", YellowTeeMarker, typeof(GameObject), true);
        RedTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 140, position.width - 6, 20), "Red Tee Marker", RedTeeMarker, typeof(GameObject), true);
        JuniorTeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 160, position.width - 6, 20), "Junior Tee Marker", JuniorTeeMarker, typeof(GameObject), true);
        Par3TeeMarker = (GameObject)EditorGUI.ObjectField(new Rect(3, 180, position.width - 6, 20), "Par3 Tee Marker", Par3TeeMarker, typeof(GameObject), true);
        FlagTexture = (Texture2D)EditorGUI.ObjectField(new Rect(3, 210, position.width - 300, 60), "Flag Texture", FlagTexture, typeof(Texture2D), true);
        FlagPoleTexture = (Texture2D)EditorGUI.ObjectField(new Rect(3, 280, position.width -300, 60), "Flag Pole Texture", FlagPoleTexture, typeof(Texture2D), true);
        FlagWrapColor = EditorGUI.ColorField(new Rect(3, 350, position.width - 6, 20),"Flag Wrap Color", FlagWrapColor);
        TeeMarkerWidth = EditorGUI.FloatField(new Rect(3, 380, position.width - 6, 20), "Tee Marker Width", TeeMarkerWidth);




        GUILayout.Space(380);
        GUILayout.Label("** YOU MUST PRESS UPDATE BELOW AFTER MAKING CHANGES **", EditorStyles.largeLabel);
        GUILayout.Space(5);
        if (GUILayout.Button("Update Course Overrides"))
        {
            SetExampleTee();
            UpdateCourseOverrides();
            
            
        }
        GUILayout.Space(20);
        GUILayout.Label("** Select Tee Box Marker to Preview **", EditorStyles.largeLabel);
        GUILayout.Space(5);
        _choiceIndex = EditorGUILayout.Popup(_choiceIndex, _choices);

        selectedtee = (_choices[_choiceIndex]);
        

        GUILayout.Space(40);
        if (GUILayout.Button("Add Tees and Pin Examples"))
        {
            SetExampleTee();
            UpdateCourseOverrides();
            AddTee();
        }

        if (GUILayout.Button("Clear Tees and Pin Examples"))
        {
            ClearTee();
        }
    }

    void OnInspectorUpdate()//refreshes inspector window upon change of Gameobject
    {

        Repaint();
        

        
    }

    void SetExampleTee()

    {
        if (selectedtee == ("Default"))
        {
            ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (selectedtee == ("Black Tee Marker"))
        {
            if (BlackTeeMarker == null)
            {
                Debug.Log("Black Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
            ExampleTee = BlackTeeMarker;
        }
        if (selectedtee == ("Blue Tee Marker"))
        {
            if (BlueTeeMarker == null)
            {
                Debug.Log("Blue Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = BlueTeeMarker;
        }
        if (selectedtee == ("Green Tee Marker"))
        {
            if (GreenTeeMarker == null)
            {
                Debug.Log("Green Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = GreenTeeMarker;
        }
        if (selectedtee == ("White Tee Marker"))
        {
            if (WhiteTeeMarker == null)
            {
                Debug.Log("White Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = WhiteTeeMarker;
        }
        if (selectedtee == ("Yellow Tee Marker"))
        {
            if (YellowTeeMarker == null)
            {
                Debug.Log("Yellow Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = YellowTeeMarker;
        }
        
        if (selectedtee == ("Red Tee Marker"))
        {
            if (RedTeeMarker == null)
            {
                Debug.Log("Red Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = RedTeeMarker;
        }
        if (selectedtee == ("Junior Tee Marker"))
        {
            if (JuniorTeeMarker == null)
            {
                Debug.Log("Junior Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = JuniorTeeMarker;
        }
        if (selectedtee == ("Par3 Tee Marker"))
        {
            if (Par3TeeMarker == null)
            {
                Debug.Log("Par3 Tee Marker has not been selected in Course Overrides - Default Tee Marker has been loaded");
                ExampleTee = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
            }
            else
                ExampleTee = Par3TeeMarker;
        }

    }

    void UpdateCourseOverrides()
    {
        

        GameObject[] allObjects = UnityEngine.Object.FindObjectsOfType<GameObject>();
        string goName;
        

        foreach (GameObject go in allObjects)
        {
            goName = go.name;

            if(goName == "CourseOverrides")
            {
                go.GetComponent<CourseOverrides>().TeeMarkerBlack = BlackTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerBlue = BlueTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerGreen = GreenTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerWhite = WhiteTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerYellow = YellowTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerRed = RedTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerJunior = JuniorTeeMarker;
                go.GetComponent<CourseOverrides>().TeeMarkerPar3 = Par3TeeMarker;
                go.GetComponent<CourseOverrides>().FlagTexture = FlagTexture;
                go.GetComponent<CourseOverrides>().FlagPoleTexture = FlagPoleTexture;
                go.GetComponent<CourseOverrides>().FlagPoleRingColor = FlagWrapColor;
                go.GetComponent<CourseOverrides>().ExampleTee = ExampleTee;
                go.GetComponent<CourseOverrides>().TeeMarkerWidth = TeeMarkerWidth;

                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            }




        }
    }


    void AddTee()

    {
        GameObject[] opcdmeshes;
        opcdmeshes = FindObjectsOfType<GameObject>();

        if (opcdmeshes.Length > 0)
        {
            foreach (GameObject Tees in opcdmeshes)
            {
                if (Tees.name.Contains("Blend"))
                    {

                }

                else if (Tees.name.Contains("Tee") && Tees.GetComponent<MeshCollider>() != null && Tees.GetComponent<MeshCollider>().sharedMaterial.name.Contains("tee"))
                {

                    Vector3 IndvTee = Tees.GetComponent<MeshRenderer>().bounds.center;
                    tee = (GameObject)Instantiate(Resources.Load("TeeMarker"));
                    tee.transform.position = IndvTee;
                }
            }

            foreach (GameObject Greens in opcdmeshes)
            {
                if (Greens.name.Contains("Blend"))
                {

                }

                else if (Greens.name.Contains("Green") && Greens.GetComponent<MeshCollider>() != null && Greens.GetComponent<MeshCollider>().sharedMaterial.name.Contains("green"))
                {
                    if (Greens.name.Contains("GreenFringe"))
                    {

                    }
                    else
                    {
                        Vector3 IndvGreen = Greens.GetComponent<MeshRenderer>().bounds.center;
                        pin = (GameObject)Instantiate(Resources.Load("FlagAssembly"));
                        pin.transform.position = IndvGreen;

                    }
                }
            }


        }
    }

    void ClearTee()

    {
        GameObject[] CreatedObjects;
        CreatedObjects = FindObjectsOfType<GameObject>();

        if (CreatedObjects.Length > 0)
        {
            foreach (var Objects in CreatedObjects)
            {
                if (Objects.name.Contains("TeeMarker") ||  Objects.name.Contains("FlagAssembly"))
                {

                    DestroyImmediate(Objects);
                }
            }

            


        }


    }
}
