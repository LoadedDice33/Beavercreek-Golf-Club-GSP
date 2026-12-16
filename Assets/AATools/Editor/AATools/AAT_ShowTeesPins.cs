using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;

public class AAT_ShowTeesPins : EditorWindow
{
    public string path = "C:/GSProV1/Core/GSP/Courses";		// GSPro course folder
    public GKD.Root rootGKD;                                // Variable to hold GKD once it's read
    public bool HasRange;
    public GameObject parent;
    public GameObject oobparent;
    public GameObject oobstakeparent;
    public GameObject hazardstakeparent;
    public GameObject pin;
    public static List<GameObject> holepins  = new List<GameObject>();
    static GameObject BlackTeeMarker;
    static GameObject BlueTeeMarker;
    static GameObject WhiteTeeMarker;
    static GameObject YellowTeeMarker;
    static GameObject GreenTeeMarker;
    static GameObject RedTeeMarker;
    static GameObject JuniorTeeMarker;
    static GameObject Par3TeeMarker;
    static GameObject RangeTeeMarker;
    static float TeeMarkerWidth = 4f;
    public bool OOBShowing = false;
    public bool TeesShowing = false;
    public bool OOBStakes = false;
    public bool HazardStakes = false;
    public bool UseGDKPosForHazardStakes = false;
    public bool RandomizeHazardStakes = true;
    public float RandomizationAngleHazard = 5.0f;
    public float StakeSpacing = 5.0f;
    public float runningdistance = 0.0f;
    public bool UseGDKPosForOOBStakes = false;
    public bool RandomizeOOBStakes = true;
    public float RandomizationAngleOOB = 5.0f;
    public bool DeleteTempHolderAfterPlanting = false;

    public enum pinDayOptions
    {
        Thursday = 0,
        Friday = 1,
        Saturday = 2,
        Sunday = 3
    }

    public pinDayOptions pinDay = 0;

    [MenuItem("Tools/GKD - Add Tees, Pins, OB, Hazards")]
    static void Init()
    {
        EditorWindow.GetWindow<AAT_ShowTeesPins>().Show();
    }

    private void OnGUI()
    {
        GUILayout.Space(10);
        if (!Directory.Exists(path))
         path = "C:/GSPro/Core/GSP/Courses";		
        if (!Directory.Exists(path))
         path = "D:/GSProV1/Core/GSP/Courses";		
        if (!Directory.Exists(path))
         path = "D:/GSPro/Core/GSP/Courses";		
        path = (string)EditorGUI.TextField(new Rect(3, 10, position.width - 10, 20), "Course Directory", path);
        GUILayout.Space(30);
        if (GUILayout.Button("Select GSPro Courses Folder"))
        {
            path = EditorUtility.OpenFolderPanel("Course Directory", path, "");
        }
        pinDay = (pinDayOptions)EditorGUILayout.EnumPopup("Pin Placement", pinDay);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        if (GUILayout.Button("Show Tees and Pins"))
        {
            if (!OOBShowing)
            {
                getGOs();
                parseGKD();
            }
            createTempEmpty();
            addPins();
            addTeeMarkers();
            addRangeMarkers();
            TeesShowing = true;
        }
        if (GUILayout.Button("Clear Tees and Pins"))
        {
            DestroyImmediate(GameObject.Find("TEMP HOLDER FOR TEES AND PINS"));
            TeesShowing = false;
        }
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        if (GUILayout.Button("Show OOB and Hazard Lines"))
        {
            if (!TeesShowing)
            {
                getGOs();
                parseGKD();
            }
            createTempEmptyOOB();
            addOB();
            addHazards();
            OOBShowing = true;
        }
        if (GUILayout.Button("Clear OOB and Hazard Lines"))
        {
            DestroyImmediate(GameObject.Find("TEMP HOLDER FOR OOB AND HAZARDS"));
            OOBShowing = false;
        }
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        if (GUILayout.Button("Plant White Stakes for OOB"))
        {
            OOBStakes = true;
            if (!TeesShowing)
            {
                getGOs();
                parseGKD();
            }
            DestroyImmediate(GameObject.Find("OOB STAKES"));
            oobstakeparent = new GameObject();
            oobstakeparent.name = "OOB STAKES";

            createTempEmptyOOB();
            addOB();
            OOBShowing = true;
            if (DeleteTempHolderAfterPlanting)
            {
                DestroyImmediate(GameObject.Find("TEMP HOLDER FOR OOB AND HAZARDS"));
                OOBShowing = false;

            }
             
        }

        EditorGUIUtility.labelWidth = 260;
        UseGDKPosForOOBStakes = (bool)EditorGUI.Toggle(new Rect(3, 245, 320, 20), "Use GKD Pos for OOB Stakes", UseGDKPosForOOBStakes);
        RandomizeOOBStakes = (bool)EditorGUI.Toggle(new Rect(3, 260, 320, 20), "Randomize OOB Stakes", RandomizeOOBStakes);
        EditorGUI.LabelField(new Rect(3, 275, 320, 20), "Randomization Angle OOB:");
        RandomizationAngleOOB = EditorGUI.Slider(new Rect(200, 275, 320, 15), RandomizationAngleOOB, 1f, 10f);
        GUILayout.Space(60);

        if (GUILayout.Button("Plant Stakes for Hazard Lines"))
        {
            HazardStakes = true;
            if (!TeesShowing)
            {
                getGOs();
                parseGKD();
            }
            DestroyImmediate(GameObject.Find("HAZARD STAKES"));
            hazardstakeparent = new GameObject();
            hazardstakeparent.name = "HAZARD STAKES";

            createTempEmptyOOB();
            addHazards();
            OOBShowing = true;
            if (DeleteTempHolderAfterPlanting)
             DestroyImmediate(GameObject.Find("TEMP HOLDER FOR OOB AND HAZARDS"));
        }
       
        UseGDKPosForHazardStakes = (bool)EditorGUI.Toggle(new Rect(3, 330, 320, 20), "GKD Pos for Hazard Stakes", UseGDKPosForHazardStakes);
        RandomizeHazardStakes = (bool)EditorGUI.Toggle(new Rect(3, 345, 320, 20), "Randomize Hazard Stakes", RandomizeHazardStakes);
        EditorGUI.LabelField(new Rect(3, 360, 320, 20), "Randomization Angle Hazards:");
        RandomizationAngleHazard = EditorGUI.Slider(new Rect(200, 360, 320, 15), RandomizationAngleHazard, 1f, 10f);
        StakeSpacing = (float)EditorGUI.FloatField(new Rect(3, 375, 290, 15), "Stake Spacing (OOB & Hazards)", StakeSpacing);
        EditorGUI.LabelField(new Rect(320, 375, 250, 20), "(used if GKD Pos is unchecked)");
        DeleteTempHolderAfterPlanting = (bool)EditorGUI.Toggle(new Rect(3, 390, 320, 20), "Clear OOB and Hazard Lines After Planting ", DeleteTempHolderAfterPlanting);
        

        GUILayout.Space(90);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        if (GUILayout.Button("Delete All Planted OOB Stakes"))
        {
            OOBStakes = false;
            DestroyImmediate(GameObject.Find("OOB STAKES"));
        }

        if (GUILayout.Button("Delete All Planted Hazard Stakes"))
        {
            HazardStakes = false;
            DestroyImmediate(GameObject.Find("HAZARD STAKES"));
        }
       
        
    }

    private void getGOs()
    {
        GameObject CourseOverridesGO;
        CourseOverridesGO = GameObject.Find("CourseOverrides");

        if (CourseOverridesGO != null)
        {
            BlackTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerBlack;
            BlueTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerBlue;
            WhiteTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerWhite;
            YellowTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerYellow;
            GreenTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerGreen;
            RedTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerRed;
            JuniorTeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerJunior;
            Par3TeeMarker = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerPar3;
            TeeMarkerWidth = CourseOverridesGO.GetComponent<CourseOverrides>().TeeMarkerWidth;
            RangeTeeMarker = Resources.Load("DRTeeNew", typeof(GameObject)) as GameObject;
        }
        if (BlackTeeMarker == null) {
            BlackTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (BlueTeeMarker == null) {
            BlueTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (WhiteTeeMarker == null) {
            WhiteTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (YellowTeeMarker == null)
        {
            YellowTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (GreenTeeMarker == null)
        {
            GreenTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (RedTeeMarker == null)
        {
            RedTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (JuniorTeeMarker == null)
        {
            JuniorTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (Par3TeeMarker == null)
        {
            Par3TeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
        if (RangeTeeMarker == null)
        {
            RangeTeeMarker = Resources.Load("DefaultMarker", typeof(GameObject)) as GameObject;
        }
    }

    private void parseGKD()
    {
        // Read in GKD file from courses folder
        string coursename = SceneManager.GetActiveScene().name;
        string filename = path + "\\" + coursename + "\\" + coursename + ".GKD";
        StreamReader file = new StreamReader(filename);
        string jsonString = file.ReadToEnd();
        file.Close();

        // Parse GKD to JSON
        rootGKD = JsonUtility.FromJson<GKD.Root>(jsonString);
    }

    public void createTempEmpty()
    {
        // Create temporary gameobject empty to hold all of the tees and pins
        DestroyImmediate(GameObject.Find("TEMP HOLDER FOR TEES AND PINS"));
        parent = new GameObject();
        parent.name = "TEMP HOLDER FOR TEES AND PINS";
        holepins = new List<GameObject>();
    }

    public void createTempEmptyOOB()
    {
        // Create temporary gameobject empty to hold the OOB and Hazard nodes
        DestroyImmediate(GameObject.Find("TEMP HOLDER FOR OOB AND HAZARDS"));
        oobparent = new GameObject();
        oobparent.name = "TEMP HOLDER FOR OOB AND HAZARDS";
    }
    
    private void addPins()
    {
        foreach (GKD.Hole hole in rootGKD.Holes)
        {
            foreach (GKD.Pin temppin in hole.Pins)
            {
                if (temppin.Day == pinDay.ToString())
                {
                    GKD.Coord position = temppin.Position;
                    pin = (GameObject)Instantiate(Resources.Load("FlagAssembly", typeof(GameObject)) as GameObject);
                    pin.transform.parent = parent.transform;
                    Vector3 pos = new Vector3(position.x, position.y, position.z);

                    Ray ray = new Ray(pos + new Vector3(0, 1000, 0), Vector3.down);

                    var hits = Physics.RaycastAll(ray).OrderBy(h => h.distance).ToArray();
                    for (int i = 0; i <= hits.Length - 1; i++)
                    {
                        if (hits[i].collider is MeshCollider)
                        {
                            float y = hits[i].point.y - .25f;
                            Vector3 newpos = new Vector3(pos.x, y, pos.z);
                            pin.transform.position = newpos;
                            break;
                        }
                    }
                    holepins.Add(pin);
                }
            }
        }
    }

    private void addTeeMarkers()
    {
        foreach (GKD.Hole hole in rootGKD.Holes)
        {
            // Get first aimpoint
            GameObject aimpoint = new GameObject();
            aimpoint.transform.parent = parent.transform;
            if (hole.Par == 3)
            {
                // Aim point should be pin selected
                aimpoint.transform.position = holepins[hole.HoleNumber - 1].transform.position;
            } else
            {
                foreach (GKD.Tee tee in hole.Tees)
                {
                    if (tee.TeeType == "AimPoint1")
                    {
                        aimpoint.transform.position = new Vector3(tee.Position.x, tee.Position.y, tee.Position.z);
                    }
                }
            }
            foreach (GKD.Tee tee in hole.Tees)
            {
                GKD.Coord position = tee.Position;
                if (position.x != null)
                {
                    GameObject markerType;

                    switch (tee.TeeType)
                    {
                        case "Black":
                            markerType = BlackTeeMarker;
                            break;
                        case "White":
                            markerType = WhiteTeeMarker;
                            break;
                        case "Green":
                            markerType = GreenTeeMarker;
                            break;
                        case "Blue":
                            markerType = BlueTeeMarker;
                            break;
                        case "Yellow":
                            markerType = YellowTeeMarker;
                            break;
                        case "Red":
                            markerType = RedTeeMarker;
                            break;
                        case "Junior":
                            markerType = JuniorTeeMarker;
                            break;
                        case "Par3":
                            markerType = Par3TeeMarker;
                            break;
                        default:
                            markerType = null;
                            break;
                    }
                    Debug.Log("TeeType: "+BlackTeeMarker);
                    if (markerType != null)
                    {
                        GameObject marker = new GameObject();
                        GameObject markerL = (GameObject)Instantiate(markerType);
                        GameObject markerR = (GameObject)Instantiate(markerType);

                        // Set individual parent to main gameobject
                        markerL.transform.parent = marker.transform;
                        markerR.transform.parent = marker.transform;

                        // Set individual rotation to 0,0,0
                        markerL.transform.rotation = Quaternion.identity;
                        markerR.transform.rotation = Quaternion.identity;

                        // Set individual positions to provide separation
                        markerL.transform.position = new Vector3((TeeMarkerWidth/2)*-1, 0f, 0f);
                        markerR.transform.position = new Vector3(TeeMarkerWidth/2, 0f, 0f);

                        marker.transform.position = new Vector3(position.x, position.y, position.z);
                        marker.transform.parent = parent.transform;
                        marker.name = "Hole" + hole.HoleNumber.ToString() + "-" + tee.TeeType + " Tee Marker";

                        // Rotate both tees in unison to face the aimpoint
                        if (markerType == JuniorTeeMarker || markerType == Par3TeeMarker)
                        {
                            marker.transform.LookAt(holepins[hole.HoleNumber - 1].transform);
                        }
                        else
                        {
                            marker.transform.LookAt(aimpoint.transform);
                        }
                    }                    
                }
            }
            DestroyImmediate(aimpoint);
        }
    }

    private void addRangeMarkers()
    {
        GKD.Coord rangeaim = rootGKD.RangeAim;
        GKD.Coord rangetee = rootGKD.RangeTee;

        // Add range flag/aiming point
        pin = (GameObject)Instantiate(Resources.Load("FlagAssembly", typeof(GameObject)) as GameObject);
        pin.transform.parent = parent.transform;
        Vector3 pos = new Vector3(rangeaim.x, rangeaim.y, rangeaim.z);

        Ray ray = new Ray(pos + new Vector3(0, 1000, 0), Vector3.down);

        var hits = Physics.RaycastAll(ray).OrderBy(h => h.distance).ToArray();
        for (int i = 0; i <= hits.Length - 1; i++)
        {
            if (hits[i].collider is MeshCollider)
            {
                float y = hits[i].point.y - .25f;
                Vector3 newpos = new Vector3(pos.x, y, pos.z);
                pin.transform.position = newpos;
                break;
            }
        }

        // Add range tee markers
        GameObject marker = new GameObject();
        GameObject markerL = (GameObject)Instantiate(RangeTeeMarker);      // JuniorTeeMarker just because it isn't used much else
        GameObject markerR = (GameObject)Instantiate(RangeTeeMarker);

        // Set individual parent to main gameobject
        markerL.transform.parent = marker.transform;
        markerR.transform.parent = marker.transform;

        // Set individual rotation to 0,0,0
        markerL.transform.rotation = Quaternion.identity;
        markerR.transform.rotation = Quaternion.identity;

        // Set individual positions to provide separation
        markerL.transform.position = new Vector3(0f, 0f, 0f);
        markerR.transform.position = new Vector3(0f, 0f, 0f);

        marker.transform.position = new Vector3(rangetee.x, rangetee.y, rangetee.z);
        marker.transform.parent = parent.transform;
        marker.name = "Range Tee Marker";

        // Rotate both tees in unison to face the aimpoint
        marker.transform.LookAt(pin.transform);
    }

    private void addOB()
    {
        GameObject node = Resources.Load("Golf_Ball", typeof(GameObject)) as GameObject;
        if (node == null)
        {
            node = AssetDatabase.LoadAssetAtPath("Assets/OPCD Assets/Hazard Stakes/Hazard_Stake_White.prefab", typeof(GameObject)) as GameObject;
        }
        GKD.POOB poob = rootGKD.pOOB;
        List<GKD.Coord> coords = poob.coords;
        Vector3[] nodes = new Vector3[poob.pointCount];
        Vector3[] nodesLR = new Vector3[poob.pointCount];
        GameObject oob = (GameObject)Instantiate(node);
        oob.transform.parent = oobparent.transform;
        oob.name = "OOB";
        runningdistance = 0;
        LineRenderer lr;
        GameObject tempcoord;

        for (int i = 0; i < poob.pointCount; i++)
        {
            GKD.Coord coord = coords[i];
            Vector3 pos = new Vector3(coord.x, coord.y, coord.z);
            Ray ray = new Ray(pos + new Vector3(0, 1000, 0), Vector3.down);
            var hits = Physics.RaycastAll(ray).OrderBy(h => h.distance).ToArray();
            for (int j = 0; j <= hits.Length - 1; j++)
            {
                if (hits[j].collider is MeshCollider || hits[j].collider is TerrainCollider)
                {
                    float y = hits[j].point.y;
                    Vector3 newpos = new Vector3(pos.x, y, pos.z);
                    tempcoord = (GameObject)Instantiate(node);
                    tempcoord.transform.position = newpos;
                    tempcoord.transform.parent = oob.transform;
                    tempcoord.name = "OOB-Node-" + i.ToString();
                    nodes[i] = tempcoord.transform.position;
                    nodesLR[i] = new Vector3(tempcoord.transform.position.x, tempcoord.transform.position.y + 0.2f, tempcoord.transform.position.z);
                    coords[i].x = newpos.x;
                    coords[i].y = newpos.y;
                    coords[i].z = newpos.z;

                    // Plant stakes
                    if (OOBStakes == true)
                    {
                        GameObject whitestake = AssetDatabase.LoadAssetAtPath("Assets/OPCD Assets/Hazard Stakes/Hazard_Stake_White.prefab", typeof(GameObject)) as GameObject;
                        float dist = 0.0f;
                        if (UseGDKPosForOOBStakes)
                        {
 			 PlantStake(whitestake, i, newpos, oobstakeparent, tempcoord, RandomizeOOBStakes, RandomizationAngleOOB);
                        }
                        else
                        {
                        	if (i == 0)
                        	{
                            	// First node, pass
                        	} else
                        	{
                            	 PlantStakes(whitestake, newpos, new Vector3(coords[i - 1].x, coords[i - 1].y, coords[i - 1].z), oobstakeparent, tempcoord, RandomizeOOBStakes, RandomizationAngleOOB);
                        	}
                        	if (i == poob.pointCount)
                        	{
                            	 // Get distance from first point to last point
                            	 PlantStakes(whitestake, newpos, new Vector3(coords[0].x, coords[0].y, coords[0].z), oobstakeparent, tempcoord, RandomizeOOBStakes, RandomizationAngleOOB);
                        	}
                        }
                    }
                    break;
                }
            }
        }

        // Draw line between all nodes
        lr = oob.AddComponent<LineRenderer>();
        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.positionCount = poob.pointCount;
        lr.SetPositions(nodesLR);
        lr.startWidth = .3f;
        lr.loop = true;
    }

    private void RandomizeStake(GameObject stake, float RandomizationAngle)
    {
        Vector3 randomRotation = new Vector3(
            UnityEngine.Random.Range(-RandomizationAngle, RandomizationAngle),
            UnityEngine.Random.Range(-RandomizationAngle, RandomizationAngle),
            UnityEngine.Random.Range(-RandomizationAngle, RandomizationAngle)
        );

     stake.transform.Rotate(randomRotation);
    }

    private void PlantStakes(GameObject stake, Vector3 firstpos, Vector3 secondpos, GameObject parent, GameObject P1, bool RandomizeThisStake, float ThisRandomizationAngle)
    {
        float edgelength = Vector3.Distance(firstpos, secondpos);

        if (edgelength > StakeSpacing)
        {
            // Try to keep spacing at idealspacing
            float numstakes = (int)(edgelength / StakeSpacing);
            float spacing = edgelength / numstakes;

            for (int i = 0; i <= numstakes; i++)
            {
                // https://forum.unity.com/threads/find-a-point-on-a-line-between-two-vector3.140700/
                Vector3 newpos = Vector3.Lerp(firstpos, secondpos, (i * spacing) / (firstpos - secondpos).magnitude);

                if (!float.IsNaN(newpos.x) && !float.IsNaN(newpos.y) && !float.IsNaN(newpos.z))
                {
                    GameObject s = (GameObject)Instantiate(stake);
                    s.transform.position = newpos;
                    s.transform.parent = parent.transform;
                    s.name = parent.name + "_" + i.ToString();
		    if (RandomizeThisStake)
  		     RandomizeStake(s,RandomizationAngleHazard);
                }
            }
            runningdistance = 0;
        }
        else
        {
            // Add length of current edge (distance between it's vertices) to the runningdistance variable
            runningdistance += edgelength;

            // If runningdistance has reached the threshold of the spacing that was specified, add it as a new node
            while (runningdistance >= StakeSpacing)
            {
                // If the runningdistance is greater than the StakeSpacing, calculate how far past we are
                // edgelength = length of edge
                // newpointinset = How far to come in from firstpos to be equal to the spacing specified
                float diff = runningdistance - StakeSpacing;
                float newpointinset = edgelength - diff;

                // newpoint = a point on the current edge that is just the right amount of length to make runningdistance equal to spacing
                Vector3 newpoint = Vector3.Lerp(firstpos, secondpos, newpointinset / edgelength);

                // Update runningdistance to start over at 0 and be the remaining length of the current edge
                float origrunningdistance = runningdistance;
                runningdistance = newpointinset;

                // Place a stake
                GameObject s = (GameObject)Instantiate(stake);
                s.transform.position = newpoint;
                s.transform.parent = parent.transform;
                s.name = parent.name+"_stake";
    	        if (RandomizeThisStake)
  		 RandomizeStake(s,RandomizationAngleHazard);
            }
        }
    }

    private void PlantStake(GameObject stake, int stakenumber, Vector3 stakepos, GameObject parent, GameObject P1, bool RandomizeThisStake, float ThisRandomizationAngle)
    {

                if (!float.IsNaN(stakepos.x) && !float.IsNaN(stakepos.y) && !float.IsNaN(stakepos.z))
                {
                    GameObject s = (GameObject)Instantiate(stake);
                    s.transform.position = stakepos;
                    s.transform.parent = parent.transform;
                    s.name = parent.name + "_" + stakenumber.ToString();
		    if (RandomizeThisStake)
  		     RandomizeStake(s,ThisRandomizationAngle);
                }
    }

    private void addHazards()
    {
        GameObject node = Resources.Load("Golf_Ball", typeof(GameObject)) as GameObject;
        List<GKD.Root.Hazard> hazards = rootGKD.Hazards;
        int c = 0;
        runningdistance = 0;
        foreach (GKD.Root.Hazard hazard in hazards)
        {
            List<GKD.Coord> coords = hazard.coords;
            Vector3[] nodes = new Vector3[hazard.pointCount];
            Vector3[] nodesLR = new Vector3[hazard.pointCount];
            GameObject haz = (GameObject)Instantiate(node);
            haz.transform.parent = oobparent.transform;
            haz.name = "Hazard" + c.ToString();
            LineRenderer lr;
            GameObject tempcoord;
            GameObject hazparent;
            if (HazardStakes == true)
            {
                DestroyImmediate(GameObject.Find(haz.name+" Stakes"));
                hazparent = new GameObject();
                hazparent.name = haz.name+" Stakes";
                hazparent.transform.parent = hazardstakeparent.transform;
            } else
            {
                hazparent = null;
            }

            for (int i = 0; i < hazard.pointCount; i++)
            {
                GKD.Coord coord = coords[i];
                Vector3 pos = new Vector3(coord.x, coord.y, coord.z);
                Ray ray = new Ray(pos + new Vector3(0, 1000, 0), Vector3.down);
                var hits = Physics.RaycastAll(ray).OrderBy(h => h.distance).ToArray();
                for (int j = 0; j <= hits.Length - 1; j++)
                {
                    if (hits[j].collider is MeshCollider || hits[j].collider is TerrainCollider)
                    {
                        float y = hits[j].point.y;
                        Vector3 newpos = new Vector3(pos.x, y, pos.z);
                        tempcoord = (GameObject)Instantiate(node);
                        tempcoord.transform.position = newpos;
                        tempcoord.transform.parent = haz.transform;
                        tempcoord.name = "Hazard" + c.ToString() + "-Node-" + i.ToString();
                        nodes[i] = tempcoord.transform.position;
                        nodesLR[i] = new Vector3(tempcoord.transform.position.x, tempcoord.transform.position.y+ 0.2f, tempcoord.transform.position.z);
                        coords[i].x = newpos.x;
                        coords[i].y = newpos.y;
                        coords[i].z = newpos.z;
                        // Plant stakes
                        if (HazardStakes == true)
                        {
                            GameObject redstake;
                            if (hazard.innerOOB)
                            {
                             redstake = AssetDatabase.LoadAssetAtPath("Assets/OPCD Assets/Hazard Stakes/Hazard_Stake_White.prefab", typeof(GameObject)) as GameObject; 
                            }
                            else
                            {
                             redstake = AssetDatabase.LoadAssetAtPath("Assets/OPCD Assets/Hazard Stakes/Hazard_Stake_Red.prefab", typeof(GameObject)) as GameObject;
                            }
                            float dist = 0.0f;
                            if (UseGDKPosForHazardStakes)
                            {
 			     PlantStake(redstake, i, newpos, hazparent, tempcoord, RandomizeHazardStakes, RandomizationAngleHazard);
                            }
                            else
                            {
                            	if (i == 0)
                            	{
                                	// First node, pass
                            	}
                            	else
                            	{
                                	PlantStakes(redstake, newpos, new Vector3(coords[i - 1].x, coords[i - 1].y, coords[i - 1].z), hazparent, tempcoord, RandomizeHazardStakes, RandomizationAngleHazard);
                            	}
                            	if (i == hazard.pointCount)
                            	{
                                	// Get distance from first point to last point
                                	PlantStakes(redstake, newpos, new Vector3(coords[0].x, coords[0].y, coords[0].z), hazparent, tempcoord, RandomizeHazardStakes, RandomizationAngleHazard);
                            	}
                            }
                        }
                        break;
                    }
                }
            }

            if (hazard.innerOOB)
            {
                // Draw line between all nodes
                lr = haz.AddComponent<LineRenderer>();
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startColor = Color.white;
                lr.endColor = Color.red;
                lr.positionCount = hazard.pointCount;
                lr.SetPositions(nodesLR);
                lr.startWidth = .3f;
                lr.endWidth = .3f;
                lr.loop = true;
                c++;
            }

            else
            {
                // Draw line between all nodes
                lr = haz.AddComponent<LineRenderer>();
                lr.material = new Material(Shader.Find("Sprites/Default"));
                lr.startColor = Color.red;
                lr.endColor = Color.red;
                lr.positionCount = hazard.pointCount;
                lr.SetPositions(nodesLR);
                lr.startWidth = .3f;
                lr.endWidth = .3f;
                lr.loop = true;
                c++;

            }
        }
    }
}
