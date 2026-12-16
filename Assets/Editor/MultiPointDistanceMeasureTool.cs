using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System;

public class MultiPointDistanceMeasureTool : EditorWindow
{
    private List<Vector3> points = new List<Vector3>();
    private List<GameObject> pointSpheres = new List<GameObject>();
    private GameObject toolRoot;
    private LineRenderer lineRenderer;
    private bool isActive = false;

    [MenuItem("Tools/Multi Point Distance Measure Tool")]
    public static void ShowWindow()
    {
        GetWindow<MultiPointDistanceMeasureTool>("Multi Point Distance Measure Tool");
    }

    void OnEnable()
    {
        SceneView.onSceneGUIDelegate += OnSceneGUI;
    }

    void OnDisable()
    {
        SceneView.onSceneGUIDelegate -= OnSceneGUI;
        if (!isActive)
            ClearEditorState();
    }

    void OnGUI()
    {
        GUILayout.Label("CTRL + Left Click: Add point", EditorStyles.boldLabel);
        GUILayout.Label("SHIFT + Left Click: Remove nearest point", EditorStyles.boldLabel);
        GUILayout.Label("Drag spheres in Scene to move points", EditorStyles.boldLabel);

        if (!isActive)
        {
            if (GUILayout.Button("Activate Tool"))
            {
                // Check if user has selected a saved measurement object
                if (Selection.activeGameObject != null && HasValidMeasurementStructure(Selection.activeGameObject))
                {
                    LoadMeasurement(Selection.activeGameObject);
                    isActive = true;
                }
                else
                {
                    // Start fresh
                    ClearEditorState();
                    isActive = true;
                    CreateEmptyToolRoot("DistanceTool_Temp");
                }
            }
        }
        else
        {
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Save Measurement"))
            {
                NameInputPopup.OpenPopup(name =>
                {
                    if (!string.IsNullOrEmpty(name))
                    {
                        SaveMeasurementData(name);
                        ClearEditorState();
                    }
                });
            }

            if (GUILayout.Button("Deactivate (Delete)"))
            {
                ClearPoints();
                isActive = false;
            }

            GUILayout.EndHorizontal();

            if (GUILayout.Button("Clear Points"))
            {
                ClearPoints();
            }

            GUILayout.Space(10);

            float totalDist = 0f;
            for (int i = 1; i < points.Count; i++)
            {
                float distMeters = Vector3.Distance(points[i - 1], points[i]);
                totalDist += distMeters;
                float distYards = distMeters * 1.09361f;
                GUILayout.Label(string.Format("Segment {0}: {1:F2} m ({2:F2} yd)", i, distMeters, distYards));
            }

            float totalYards = totalDist * 1.09361f;
            GUILayout.Label(string.Format("Total Distance: {0:F2} m ({1:F2} yd)", totalDist, totalYards));
        }
    }

    void OnSceneGUI(SceneView sceneView)
    {
        if (!isActive) return;

        Repaint();
        HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

        if (Event.current.type == EventType.MouseDown && Event.current.button == 0)
        {
            Ray ray = HandleUtility.GUIPointToWorldRay(Event.current.mousePosition);

            if (Event.current.control)
            {
                RaycastHit hit;
                if (Physics.Raycast(ray, out hit))
                {
                    AddPoint(hit.point);
                    Event.current.Use();
                }
            }
            else if (Event.current.shift)
            {
                if (points.Count > 0)
                {
                    int nearestIndex = -1;
                    float minDistanceToRay = 0.2f; // max distance threshold in world units
                    float closestDist = float.MaxValue;

                    for (int i = 0; i < points.Count; i++)
                    {
                        float distToRay = HandleUtility.DistancePointLine(points[i], ray.origin, ray.origin + ray.direction * 1000f);
                        if (distToRay < closestDist && distToRay < minDistanceToRay)
                        {
                            closestDist = distToRay;
                            nearestIndex = i;
                        }
                    }

                    if (nearestIndex >= 0)
                    {
                        RemovePointAt(nearestIndex);
                        Event.current.Use();
                    }
                }
            }
        }

        // Draw draggable handles for points
        for (int i = 0; i < points.Count; i++)
        {
            Vector3 newPos = Handles.PositionHandle(points[i], Quaternion.identity);
            if (newPos != points[i])
            {
                points[i] = newPos;
                if (pointSpheres[i] != null)
                    pointSpheres[i].transform.position = newPos;

                UpdateLineRenderer();
            }
        }

        // Draw labels at segment midpoints only
        for (int i = 1; i < points.Count; i++)
        {
            Vector3 midPos = (points[i - 1] + points[i]) * 0.5f + Vector3.up * 0.3f;
            Handles.Label(midPos, $"Segment {i}");
        }

        SceneView.RepaintAll();
    }

    void AddPoint(Vector3 position)
    {
        points.Add(position);
        CreateSphereAtPoint(position);
        UpdateLineRenderer();
    }

    void RemovePointAt(int index)
    {
        points.RemoveAt(index);
        if (pointSpheres[index] != null)
            DestroyImmediate(pointSpheres[index]);
        pointSpheres.RemoveAt(index);
        UpdateLineRenderer();
    }

    private Material darkGreenMat;

    void CreateSphereAtPoint(Vector3 position)
    {
        if (toolRoot == null)
            CreateEmptyToolRoot("DistanceTool_Temp");

        if (darkGreenMat == null)
        {
            darkGreenMat = new Material(Shader.Find("Standard"));
            darkGreenMat.color = new Color(0f, 0.3f, 0f);
        }

        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        
        sphere.transform.localScale = Vector3.one * 0.6f;
        sphere.transform.position = position + Vector3.up * (sphere.transform.localScale.y / 2f);
        sphere.name = "Distance Point " + pointSpheres.Count;
        sphere.transform.parent = toolRoot.transform;

        DestroyImmediate(sphere.GetComponent<Collider>());
        sphere.GetComponent<Renderer>().material = darkGreenMat;

        pointSpheres.Add(sphere);
    }

    private static Material darkRedMat;

    void UpdateLineRenderer()
    {
        if (toolRoot == null)
            CreateEmptyToolRoot("DistanceTool_Temp");

        if (points.Count < 2)
        {
            if (lineRenderer != null)
                lineRenderer.positionCount = 0;
            return;
        }

        // Create the material only once and reuse it
        if (darkRedMat == null)
        {
            darkRedMat = new Material(Shader.Find("Unlit/Color"));
            darkRedMat.color = new Color(0.5f, 0f, 0f); // Dark red
            darkRedMat.renderQueue = 3100;
        }

        if (lineRenderer == null)
        {
            GameObject lineObj = new GameObject("DistanceLine");
            lineObj.transform.parent = toolRoot.transform;
            lineRenderer = lineObj.AddComponent<LineRenderer>();

            lineRenderer.sharedMaterial = darkRedMat;
            lineRenderer.widthMultiplier = 0.1f;
            lineRenderer.positionCount = 0;

            // Optional: makes line ends and corners smoother
            lineRenderer.numCapVertices = 4;
            lineRenderer.numCornerVertices = 2;

            // Keeps line positions consistent in world space
            lineRenderer.useWorldSpace = true;
        }

        lineRenderer.positionCount = pointSpheres.Count;
        Vector3[] spherePositions = new Vector3[pointSpheres.Count];
        for (int i = 0; i < pointSpheres.Count; i++)
        {
            if (pointSpheres[i] != null)
                spherePositions[i] = pointSpheres[i].transform.position;
        }

        lineRenderer.SetPositions(spherePositions);
    }


    void CreateEmptyToolRoot(string name)
    {
        ClearPoints();
        toolRoot = new GameObject(name);
    }

    bool HasValidMeasurementStructure(GameObject obj)
    {
        if (obj == null) return false;

        Transform lineTransform = obj.transform.Find("DistanceLine");
        if (lineTransform == null) return false;

        if (lineTransform.GetComponent<LineRenderer>() == null) return false;

        bool hasPointSpheres = false;
        foreach (Transform child in obj.transform)
        {
            if (child.name.StartsWith("Distance Point"))
            {
                hasPointSpheres = true;
                break;
            }
        }

        return hasPointSpheres;
    }

    void LoadMeasurement(GameObject measurementRoot)
    {
        ClearEditorState();

        toolRoot = measurementRoot;
        lineRenderer = toolRoot.transform.Find("DistanceLine").GetComponent<LineRenderer>();

        points.Clear();
        pointSpheres.Clear();

        foreach (Transform child in toolRoot.transform)
        {
            if (child.name.StartsWith("Distance Point"))
            {
                points.Add(child.position);
                pointSpheres.Add(child.gameObject);
            }
        }
    }

    void SaveMeasurementData(string measurementName)
    {
        if (toolRoot != null)
        {
            toolRoot.name = measurementName;
            Undo.RegisterCreatedObjectUndo(toolRoot, "Saved Distance Tool");
        }
    }

    void ClearEditorState()
    {
        points.Clear();
        pointSpheres.Clear();
        lineRenderer = null;
        toolRoot = null;
        isActive = false;
    }

    void ClearPoints()
    {
        foreach (var sphere in pointSpheres)
        {
            if (sphere != null)
                DestroyImmediate(sphere);
        }

        pointSpheres.Clear();

        if (lineRenderer != null)
            DestroyImmediate(lineRenderer.gameObject);

        if (toolRoot != null)
            DestroyImmediate(toolRoot);

        points.Clear();
    }

    // --- Inner popup window class ---
    public class NameInputPopup : EditorWindow
    {
        private string inputName = "DistanceMeasurement";
        private Action<string> onSave;

        public static void OpenPopup(Action<string> onSaveCallback)
        {
            var window = ScriptableObject.CreateInstance<NameInputPopup>();
            window.position = new Rect(Screen.width / 2f, Screen.height / 2f, 250, 80);
            window.onSave = onSaveCallback;
            window.ShowPopup();
        }

        void OnGUI()
        {
            GUILayout.Label("Enter Measurement Name:");
            inputName = EditorGUILayout.TextField(inputName);

            GUILayout.Space(10);
            GUILayout.BeginHorizontal();

            if (GUILayout.Button("Save"))
            {
                onSave?.Invoke(inputName);
                Close();
            }

            if (GUILayout.Button("Cancel"))
            {
                Close();
            }

            GUILayout.EndHorizontal();
        }
    }
}
