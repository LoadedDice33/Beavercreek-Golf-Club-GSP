using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Course surface rebuild ("Route A"): rebuilds the playable surface meshes from the surface classification grid
// (SourceData/Surfaces/classes_0625.u8, 0.625 m cells) with smooth edges, then show them with OPCD materials.
//
// Method (2D "surface nets" on the label grid):
//  1. Clean the labels: mode filter (removes jaggy single cells) and small-island removal.
//  2. Every label cell owns the quad between its 4 corner vertices. Vertices where labels meet are relaxed
//     along the boundary (Laplacian smoothing, each vertex kept inside its own cell-corner box), turning
//     staircases into diagonals/curves. Neighbouring surfaces share the same vertices: no gaps, no overlaps.
//  3. Heights: terrain + 1 cm (water: flat at the pond level).
//  4. Flat uniform areas are merged into blocks up to 20 m, emitted as a fan over all perimeter vertices
//     (no T-junction cracks). Per-class height tolerance keeps greens/tees at full detail.
//  5. Rebuilt in place in the course scene: the previous COURSE_SURFACES_SMOOTH and WATER_PLANES are replaced,
//     and the terrain is a fresh copy of the untouched LiDAR terrain (SourceTerrain), lowered under the surfaces.
// Re-running deletes and regenerates Assets/Beavercreek/Generated/ (meshes, materials, lowered terrain).
//   Unity.exe -batchmode -projectPath . -executeMethod BeavercreekSmoothSurfaces.Run -logFile Logs/smooth_unity.log
public static class BeavercreekSmoothSurfaces
{
    const string Root = "Assets/Beavercreek/Generated";
    public const string Scene = BeavercreekValidator.ScenePath;
    const string SourceTerrain = "Assets/Beavercreek/Terrain/Beavercreek Terrain.asset"; // never modified
    const string Data = "SourceData/Surfaces/";
    static readonly CultureInfo CI = CultureInfo.InvariantCulture;

    static readonly string[] ClassName = { "NONE", "ROUGH", "SEMIROUGH", "FAIRWAY", "TEE", "GREEN", "BUNKER", "CARTPATH", "WATER", "DEEPROUGH", "COLLAR", "OBGROUND" };
    static readonly string[] ClassPhys = { "", "GSPrough", "GSPsemirough", "GSPfairway", "GSPtee", "GSPgreen", "GSPsand", "GSPconcrete", "GSPwater", "GSPdeeprough", "GSPfairway", "GSPrough" };
    const byte WATER = 8;
    // Max height error (m) allowed when merging a flat block, per class (water is flat by construction).
    static readonly float[] Tol = { 0f, 0.08f, 0.04f, 0.03f, 0.015f, 0.01f, 0.03f, 0.04f, 1f, 0.10f, 0.02f, 0.15f };

    const int Chunk = 128;         // cells per chunk side (40 m at 0.3125 m)
    const int MaxBlock = 64;       // largest merged block side (20 m)
    const float Lift = 0.01f;
    const int SmoothIterations = 40;
    const float SnappedSmoothing = 0.2f; // per-iteration pull of already-snapped edge vertices toward their curve neighbours
    const float MaxShift = 0.9f;   // vertex may move up to this many cells from its grid corner
    const int ModePasses = 2;
    const int MinIsland = 6;       // components smaller than this (cells, ~2.3 m2) are absorbed by neighbours

    static int NX, NZ, VW;
    static float X0, Z0, H;
    static byte[] L, Widx;
    static Dictionary<int, float> Levels;
    static float[] VX, VZ, VY;
    static Log log;

    class Log
    {
        readonly List<string> lines = new List<string>();
        public void Add(string s) { lines.Add(s); Debug.Log("[Smooth] " + s); }
        public void Save() { Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/smooth_surfaces.txt", lines.ToArray()); }
    }

    [MenuItem("Tools/Beavercreek/Rebuild Course Surfaces")]
    public static void Run()
    {
        // In the editor: this opens other scenes, so offer to save the user's open scene first.
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log = new Log();
        int code = 0;
        var t0 = DateTime.Now;
        try { Build(); log.Add("DONE in " + (DateTime.Now - t0).TotalSeconds.ToString("F0") + " s"); }
        catch (Exception e) { log.Add("FAILED: " + e); code = 1; }
        log.Save();
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static byte Lab(int c, int r) { return (c < 0 || r < 0 || c >= NX || r >= NZ) ? (byte)0 : L[r * NX + c]; }
    static int Vi(int i, int j) { return j * VW + i; }

    static void Build()
    {
        LoadData();
        CleanLabels();

        SaveWaterPlanes(); // must happen before the scene's water planes are removed below
        if (AssetDatabase.IsValidFolder(Root)) AssetDatabase.DeleteAsset(Root);
        BeavercreekOpcdSurfaceTest.EnsureFolder(Root + "/CourseMeshes");
        BeavercreekOpcdSurfaceTest.EnsureFolder(Root + "/Terrain");

        // Rebuild in place: drop the previous generated surfaces and water planes (restored from the prefab below),
        // and give the terrain a fresh copy of the untouched source terrain to lower.
        var scene = EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        foreach (var name in new[] { "COURSE_SURFACES_SMOOTH", WaterRoot })
            for (var old = FindInScene(name); old != null; old = FindInScene(name)) UnityEngine.Object.DestroyImmediate(old);
        var terrain = UnityEngine.Object.FindObjectsOfType<Terrain>().Single();
        string dstTd = Root + "/Terrain/Beavercreek Terrain Lowered.asset";
        if (!AssetDatabase.CopyAsset(SourceTerrain, dstTd)) throw new Exception("Could not copy terrain data");
        var td = AssetDatabase.LoadAssetAtPath<TerrainData>(dstTd);
        terrain.terrainData = td;
        var tcol = terrain.GetComponent<TerrainCollider>();
        if (tcol != null) tcol.terrainData = td;

        RemoveOldWater();
        ApplyWaterPlanes(terrain, RestoreWaterPlanes());
        TeeMarkers = UnityEngine.Object.FindObjectsOfType<Transform>().Where(t => System.Text.RegularExpressions.Regex.IsMatch(t.name, @"^H\d+_TEE_")).Select(t => new Vector2(t.position.x, t.position.z)).ToList();
        Supersample();
        // Stray patches left by the smoothing (e.g. flecks of semi rough in the rough): turf and base classes
        // under ~25 m2 (collar ~4 m2, green ~30 m2, holes with no surface ~100 m2) are absorbed. Tees, bunkers, cart paths and water are always kept.
        AbsorbIslands(k => (k == 4 || k == 6 || k == 7) ? 0 : k == 5 ? Mathf.RoundToInt(30f / (H * H)) : k == 0 ? Mathf.RoundToInt(100f / (H * H)) : k == 10 ? Mathf.RoundToInt(4f / (H * H)) : Mathf.RoundToInt(25f / (H * H)), "fine grid", true);

        BuildVertices(terrain);
        SnapBoundaries();
        RelaxBoundaries();

        // Remove the old staircase surfaces (keep the visible water planes).
        var oldRoot = GameObject.Find("BCGC_V3_SURFACES");
        if (oldRoot != null)
            foreach (Transform child in oldRoot.transform.Cast<Transform>().ToArray())
                if (child.name.StartsWith("Surfaces_")) UnityEngine.Object.DestroyImmediate(child.gameObject);
        foreach (var name in new[] { "BCGC_EDGE_RIBBONS", "BCGC_PATH_RIBBONS" })
        {
            var go = GameObject.Find(name);
            if (go != null) go.SetActive(false);
        }

        ComputeLipDepths(terrain);
        EmitMeshes(terrain, td);
        var style = BeavercreekSurfaceStylesWindow.Active();
        if (style != null) log.Add("surface style: " + style.name + " applied to " + BeavercreekSurfaceStylesWindow.Apply(style, false) + " objects");

        Physics.SyncTransforms();
        BeavercreekOpcdSurfaceTest.Log.Length = 0;
        BeavercreekOpcdSurfaceTest.LowerTerrain(terrain, td);
        log.Add(BeavercreekOpcdSurfaceTest.Log.ToString().Trim());

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save scene");
        log.Add("scene: " + Scene);
    }

    // ------------------------------------------------------------------ water (hand-placed planes)
    // Water is hand-placed: flat planes under a WATER_PLANES group, each named Spline_Water_<n>, with a water render
    // material and a MeshCollider using GSPwater (Tools > Beavercreek > Water > Add Water Plane makes one). A plane
    // can be any size and sunk into the ground: wherever it is above the LiDAR ground (by WaterMargin) the grass is
    // cut away and the terrain lowered, so the shoreline follows the real banks. The classification grid's own water
    // and the old WaterSurface planes / invisible water colliders are not used any more.
    // The course surfaces are regenerated on every rebuild, so WATER_PLANES is saved to WaterPrefab first and restored.
    public const string WaterRoot = "WATER_PLANES";
    const string WaterPrefab = "Assets/Beavercreek/Water/Water Planes.prefab";
    const float WaterMargin = 0.05f; // grass continues this far below the water surface, so the edge has no gap

    static GameObject FindInScene(string name)
    {
        var s = EditorSceneManager.GetActiveScene();
        foreach (var go in s.GetRootGameObjects())
        {
            if (go.name == name) return go;
            var t = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);
            if (t != null) return t.gameObject;
        }
        return null;
    }

    static void SaveWaterPlanes()
    {
        if (!File.Exists(Scene)) return;
        EditorSceneManager.OpenScene(Scene, OpenSceneMode.Single);
        var go = FindInScene(WaterRoot);
        BeavercreekOpcdSurfaceTest.EnsureFolder("Assets/Beavercreek/Water");
        if (go == null)
        {
            if (File.Exists(WaterPrefab)) { AssetDatabase.DeleteAsset(WaterPrefab); log.Add("water: no " + WaterRoot + " in the course scene; saved water planes cleared"); }
            return;
        }
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(WaterPrefab);
        if (existing != null) PrefabUtility.ReplacePrefab(go, existing, ReplacePrefabOptions.ReplaceNameBased);
        else PrefabUtility.CreatePrefab(WaterPrefab, go);
        log.Add("water: saved " + go.GetComponentsInChildren<MeshCollider>(true).Length + " water planes to " + WaterPrefab);
    }

    static List<MeshFilter> RestoreWaterPlanes()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WaterPrefab);
        if (prefab == null) { log.Add("water: no saved water planes (" + WaterPrefab + ")"); return new List<MeshFilter>(); }
        var go = (GameObject)UnityEngine.Object.Instantiate(prefab); // plain copy, not linked to the prefab
        go.name = WaterRoot;
        return go.GetComponentsInChildren<MeshFilter>(true).Where(m => m.name.Contains("Spline_") && m.sharedMesh != null && m.gameObject.activeInHierarchy).ToList();
    }

    static void RemoveOldWater()
    {
        int n = 0;
        var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToList();
        foreach (var t in all)
            if (t != null && (t.name == "Water_Visual" || t.name.StartsWith("WaterSurface_"))) { UnityEngine.Object.DestroyImmediate(t.gameObject); n++; }
        log.Add("water: removed " + n + " old water visual objects");
    }

    // Marks source-grid cells as water where a plane covers them and the ground is below its surface; all other
    // water cells from the classification become rough.
    static void ApplyWaterPlanes(Terrain terrain, List<MeshFilter> planes)
    {
        var mark = new bool[NX * NZ];
        float ty = terrain.transform.position.y;
        foreach (var mf in planes)
        {
            var tr = mf.transform; var lb = mf.sharedMesh.bounds; var wb = mf.GetComponent<Renderer>().bounds;
            // surface height at any point from the plane itself, so a tilted plane (creek running downhill) works
            Vector3 p0 = tr.position, nrm = tr.up;
            if (nrm.y < 0.2f) { log.Add("water: " + mf.name + " is tilted too steeply, skipped"); continue; }
            Func<float, float, float> levelAt = (px, pz) => p0.y - (nrm.x * (px - p0.x) + nrm.z * (pz - p0.z)) / nrm.y;
            int c0 = Mathf.Max(0, Mathf.FloorToInt((wb.min.x - X0) / H)), c1 = Mathf.Min(NX - 1, Mathf.CeilToInt((wb.max.x - X0) / H));
            int r0 = Mathf.Max(0, Mathf.FloorToInt((wb.min.z - Z0) / H)), r1 = Mathf.Min(NZ - 1, Mathf.CeilToInt((wb.max.z - Z0) / H));
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                {
                    float x = X0 + (c + 0.5f) * H, z = Z0 + (r + 0.5f) * H;
                    float level = levelAt(x, z);
                    var lp = tr.InverseTransformPoint(new Vector3(x, level, z));
                    if (lp.x < lb.min.x || lp.x > lb.max.x || lp.z < lb.min.z || lp.z > lb.max.z) continue;
                    if (terrain.SampleHeight(new Vector3(x, 0, z)) + ty < level - WaterMargin) mark[r * NX + c] = true;
                }
        }
        int water = 0, removed = 0;
        for (int i = 0; i < mark.Length; i++)
        {
            if (mark[i]) { if (L[i] != WATER) L[i] = WATER; water++; }
            else if (L[i] == WATER) { L[i] = 1; removed++; }
        }
        log.Add("water: " + planes.Count + " planes -> " + water + " water cells (" + (water * H * H).ToString("F0") + " m2); " + removed + " old classified water cells turned to rough");
    }

    [MenuItem("Tools/Beavercreek/Water/Add Water Plane")]
    static void AddWaterPlane()
    {
        var root = FindInScene(WaterRoot);
        if (root == null) { root = new GameObject(WaterRoot); Undo.RegisterCreatedObjectUndo(root, "Add Water Plane"); }
        var go = GameObject.CreatePrimitive(PrimitiveType.Plane); // comes with a MeshCollider; 10 x 10 m at scale 1
        int n = 1; while (root.transform.Find("Spline_Water_" + n) != null) n++;
        go.name = "Spline_Water_" + n;
        go.transform.SetParent(root.transform, false);
        var sv = SceneView.lastActiveSceneView;
        Vector3 p = sv != null ? sv.pivot : Vector3.zero;
        var t = Terrain.activeTerrain;
        if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
        go.transform.position = p;
        go.transform.localScale = new Vector3(3f, 1f, 3f);
        go.GetComponent<MeshCollider>().sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicMaterial>("Assets/Resources/Physics/GSPwater.physicMaterial");
        var mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/OPCDWater/OPCD-ShallowWater.mat");
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Undo.RegisterCreatedObjectUndo(go, "Add Water Plane");
        Selection.activeGameObject = go;
        EditorSceneManager.MarkSceneDirty(go.scene);
    }

    // ------------------------------------------------------------------ data
    static void LoadData()
    {
        var g = File.ReadAllText(Data + "grid.txt").Trim().Split(' ');
        X0 = float.Parse(g[0], CI); Z0 = float.Parse(g[1], CI);
        NX = int.Parse(g[2]); NZ = int.Parse(g[3]); H = float.Parse(g[4], CI);
        VW = NX + 1;
        L = File.ReadAllBytes(Data + "classes_0625.u8");
        Widx = File.ReadAllBytes(Data + "water_index_0625.u8");
        if (L.Length != NX * NZ || Widx.Length != NX * NZ) throw new Exception("grid size mismatch");
        Levels = new Dictionary<int, float>();
        foreach (var line in File.ReadAllLines(Data + "water_levels.csv").Skip(1))
        {
            var p = line.Trim().Split(',');
            if (p.Length > 1) Levels[int.Parse(p[0])] = float.Parse(p[1], CI);
        }
        log.Add("grid " + NX + "x" + NZ + " cell " + H + " m, origin " + X0 + "," + Z0 + "; ponds " + Levels.Count);
    }

    static void CleanLabels()
    {
        var cnt = new int[ClassName.Length];
        for (int pass = 0; pass < ModePasses; pass++)
        {
            var src = (byte[])L.Clone();
            int changed = 0;
            for (int r = 0; r < NZ; r++)
                for (int c = 0; c < NX; c++)
                {
                    byte k = src[r * NX + c];
                    if (k == 0 || k == WATER) continue;
                    Array.Clear(cnt, 0, cnt.Length);
                    for (int dr = -1; dr <= 1; dr++)
                        for (int dc = -1; dc <= 1; dc++)
                        {
                            int cc = c + dc, rr = r + dr;
                            cnt[(cc < 0 || rr < 0 || cc >= NX || rr >= NZ) ? 0 : src[rr * NX + cc]]++;
                        }
                    if (cnt[k] >= 3) continue;           // itself + at least 2 of 8 neighbours agree
                    int best = k, bc = cnt[k];
                    for (int j = 1; j < cnt.Length; j++) if (j != WATER && cnt[j] > bc) { best = j; bc = cnt[j]; }
                    if (best != k) { L[r * NX + c] = (byte)best; changed++; }
                }
            log.Add("mode filter pass " + (pass + 1) + ": " + changed + " cells changed");
        }

        AbsorbIslands(k => k == 0 ? 0 : MinIsland, "source grid");
    }

    // Connected patches (4-connected) smaller than minCells(class) are absorbed by their most common neighbour.
    static void AbsorbIslands(Func<byte, int> minCells, string what, bool collarNeedsGreen = false)
    {
        var cnt = new int[ClassName.Length];
        var comp = new int[NX * NZ];
        for (int i = 0; i < comp.Length; i++) comp[i] = -1;
        var stack = new Stack<int>();
        var cells = new List<int>();
        int islands = 0, absorbed = 0, id = 0, strayCollars = 0;
        var perClass = new int[ClassName.Length];
        for (int start = 0; start < comp.Length; start++)
        {
            if (comp[start] >= 0) continue;
            byte k = L[start];
            cells.Clear(); stack.Push(start); comp[start] = id;
            while (stack.Count > 0)
            {
                int p = stack.Pop(); cells.Add(p);
                int c = p % NX, r = p / NX;
                if (c > 0 && comp[p - 1] < 0 && L[p - 1] == k) { comp[p - 1] = id; stack.Push(p - 1); }
                if (c < NX - 1 && comp[p + 1] < 0 && L[p + 1] == k) { comp[p + 1] = id; stack.Push(p + 1); }
                if (r > 0 && comp[p - NX] < 0 && L[p - NX] == k) { comp[p - NX] = id; stack.Push(p - NX); }
                if (r < NZ - 1 && comp[p + NX] < 0 && L[p + NX] == k) { comp[p + NX] = id; stack.Push(p + NX); }
            }
            id++;
            if (k == WATER) continue;
            bool small = cells.Count < minCells(k);
            if (!small && !(collarNeedsGreen && k == 10)) continue;
            Array.Clear(cnt, 0, cnt.Length);
            foreach (int p in cells)
            {
                int c = p % NX, r = p / NX;
                foreach (var n in new[] { Lab(c - 1, r), Lab(c + 1, r), Lab(c, r - 1), Lab(c, r + 1) }) if (n != k) cnt[n]++;
            }
            int best = 0, bc = 0;
            // Never merge into built shapes (tee, bunker, cart path; green only for collar bits): their outlines
            // come from their own smooth fields, and a merged patch would leave a notch the edge solver cannot fix.
            for (int j = 1; j < cnt.Length; j++)
                if (j != WATER && j != 4 && j != 6 && j != 7 && j != 10 && (j != 5 || k == 10) && cnt[j] > bc) { best = j; bc = cnt[j]; }
            if (best == 0) continue;
            if (!small && cnt[5] > 0) continue; // a collar that touches a green is a real collar
            if (!small) strayCollars++;
            foreach (int p in cells) L[p] = (byte)best;
            islands++; absorbed += cells.Count; perClass[k]++;
        }
        log.Add(what + ": " + islands + " islands absorbed (" + absorbed + " cells)" + (collarNeedsGreen ? ", of which " + strayCollars + " collar patches not touching a green" : "") + "; by class: " + string.Join(", ", Enumerable.Range(0, ClassName.Length).Where(c => perClass[c] > 0).Select(c => ClassName[c] + "=" + perClass[c]).ToArray()));
    }

    // Relabel on a 2x finer grid with smooth outlines, in nested layers so thin bands survive heavy smoothing.
    // Each layer is the union of a class and everything that sits inside it (e.g. "semi rough or fairway or
    // collar or green"); its 0/1 mask is Gaussian-blurred (sigma in source cells of 0.625 m) and cut at 0.5,
    // which removes wobble shorter than about 2 sigma. Layers are painted bottom to top; water is kept exactly.
    const float BaseSigma = 4f;      // rough / deep rough / OB ground / none boundaries (2.5 m)
    const float OutlineSigma = 8f;   // semi rough and fairway outlines (5 m): irons out edge wobble shorter than ~10 m
    static readonly object[][] Layers =
    {
        //            class         members (class + everything inside it)      sigma
        new object[] { (byte)2,  new byte[] { 2, 3, 10, 5 },                OutlineSigma }, // semi rough
        new object[] { (byte)3,  new byte[] { 3, 10, 5 },                   OutlineSigma }, // fairway
        new object[] { (byte)10, new byte[] { 5 },                          GreenSigma },   // collar: offset ring of the green outline
        new object[] { (byte)5,  new byte[] { 5 },                          GreenSigma },   // green
        new object[] { (byte)4,  new byte[] { 4 },                          TeeSigma },     // tee
        new object[] { (byte)6,  new byte[] { 6 },                          BunkerSigma },  // bunker
        new object[] { (byte)7,  new byte[] { 7 },                          0.8f },         // cart path
    };
    static readonly byte[] BaseClasses = { 0, 1, 9, 11 };
    // Tees: heavy smoothing (2 m) for simple flowing outlines, cut a little below 0.5 so small tees don't
    // shrink from the blur (tee markers must stay on the tee).
    const float TeeSigma = 3.2f;
    const float TeeCut = 0.4f;
    // Bunkers: strong smoothing (1.5 m) but lighter than tees so lobes and fingers survive.
    const float BunkerSigma = 2.4f;
    const float BunkerCut = 0.45f;
    // Greens: 1.5 m smoothing. The collar is the same blurred green field cut lower, i.e. the green outline
    // offset outward by the measured mean collar width, so it is an even ring rather than its own wobbly shape.
    const float GreenSigma = 2.4f;
    static float CollarCut = 0.25f;
    static float Cut(byte k) { return k == 4 ? TeeCut : k == 6 ? BunkerCut : k == 10 ? CollarCut : 0.5f; }
    static float Phi(float x)
    {
        float t = 1f / (1f + 0.3275911f * Mathf.Abs(x) / 1.41421356f);
        float erf = 1f - (((((1.061405429f * t - 1.453152027f) * t) + 1.421413741f) * t - 0.284496736f) * t + 0.254829592f) * t * Mathf.Exp(-x * x / 2f);
        return 0.5f * (1f + Mathf.Sign(x) * erf);
    }
    static void MeasureCollar()
    {
        int collar = 0, edges = 0;
        for (int r = 0; r < NZ; r++)
            for (int c = 0; c < NX; c++)
            {
                byte k = L[r * NX + c];
                if (k == 10) collar++;
                if (k != 5) continue;
                if (Lab(c + 1, r) != 5) edges++; if (Lab(c - 1, r) != 5) edges++;
                if (Lab(c, r + 1) != 5) edges++; if (Lab(c, r - 1) != 5) edges++;
            }
        // Stair-step perimeter overstates the true length by about 4/pi.
        float width = edges == 0 ? 1f : collar * H / (edges * H * (float)(Math.PI / 4));
        width = Mathf.Clamp(width, 0.6f, 2.5f);
        CollarCut = Phi(-width / (GreenSigma * H));
        log.Add("collar: mean width " + width.ToString("F2") + " m from the source grid; collar cut " + CollarCut.ToString("F3"));
    }
    // Every GreenKeeper tee marker reinforces the tee mask around it before blurring, so small forward tees
    // survive the heavy smoothing and markers stay on the tee.
    const float TeeAnchorRadius = 3f;
    static List<Vector2> TeeMarkers = new List<Vector2>();
    static void AnchorTees(float[] f)
    {
        int r = Mathf.CeilToInt(TeeAnchorRadius / H);
        foreach (var m in TeeMarkers)
        {
            int ci = Mathf.FloorToInt((m.x - X0) / H), cj = Mathf.FloorToInt((m.y - Z0) / H);
            for (int j = cj - r; j <= cj + r; j++)
                for (int i = ci - r; i <= ci + r; i++)
                {
                    if (i < 0 || j < 0 || i >= NX || j >= NZ) continue;
                    float dx = X0 + (i + 0.5f) * H - m.x, dz = Z0 + (j + 0.5f) * H - m.y;
                    if (dx * dx + dz * dz <= TeeAnchorRadius * TeeAnchorRadius && L[j * NX + i] != WATER) f[j * NX + i] = 1f;
                }
        }
        log.Add("tee mask anchored at " + TeeMarkers.Count + " tee markers (" + TeeAnchorRadius + " m)");
    }

    static void Supersample()
    {
        int n = NX * NZ, nx2 = NX * 2, nz2 = NZ * 2;
        var l2 = new byte[nx2 * nz2];
        var w2 = new byte[nx2 * nz2];

        MeasureCollar();
        // 1. Base: strongest blurred base class; everything that is not base or water counts as rough.
        var baseFields = new float[BaseClasses.Length][];
        for (int b = 0; b < BaseClasses.Length; b++)
        {
            byte k = BaseClasses[b];
            var f = new float[n];
            for (int i = 0; i < n; i++)
            {
                byte c = L[i];
                if (c == k || (k == 1 && c != WATER && Array.IndexOf(BaseClasses, c) < 0)) f[i] = 1f;
            }
            Blur(f, BaseSigma);
            baseFields[b] = f;
        }
        for (int J = 0; J < nz2; J++)
            for (int I = 0; I < nx2; I++)
            {
                int src = (J / 2) * NX + (I / 2), o = J * nx2 + I;
                w2[o] = Widx[src];
                if (L[src] == WATER) { l2[o] = WATER; continue; }
                int p00, p10, p01, p11; float tx, tz;
                Bilinear(I, J, out p00, out p10, out p01, out p11, out tx, out tz);
                byte best = 1; float bv = 0.02f;
                for (int b = 0; b < BaseClasses.Length; b++)
                {
                    var f = baseFields[b];
                    float v = (f[p00] * (1 - tx) + f[p10] * tx) * (1 - tz) + (f[p01] * (1 - tx) + f[p11] * tx) * tz;
                    if (v > bv) { bv = v; best = BaseClasses[b]; }
                }
                l2[o] = best;
            }
        BaseF = baseFields; // kept: edge vertices are later solved against these fields

        // Cart paths come from surveyed-style centrelines (straight runs, rounded bends, constant width).
        // dist = distance of each fine cell centre to the nearest centreline (capped at PathKeepAway).
        float[] dist = PathDistance(nx2, nz2, H * 0.5f);
        Dist = dist; CNX = NX; CNZ = NZ; CH = H;

        // 2. Layers, bottom to top.
        foreach (var layer in Layers)
        {
            byte k = (byte)layer[0]; var members = (byte[])layer[1]; float sigma = (float)layer[2];
            if (k == CART && dist != null)
            {
                // Classified paving far from any centreline (parking, pads) keeps its smoothed shape;
                // near a centreline only the clean constant-width strip is paved.
                var fc = new float[n];
                for (int i = 0; i < n; i++) if (L[i] == CART) fc[i] = 1f;
                Blur(fc, sigma);
                CartBlobF = fc;
                int strip = 0, blobs = 0;
                for (int J = 0; J < nz2; J++)
                    for (int I = 0; I < nx2; I++)
                    {
                        int o = J * nx2 + I;
                        if (l2[o] == WATER) continue;
                        float d = dist[o];
                        if (d <= PathWidth * 0.5f) { l2[o] = CART; strip++; continue; }
                        if (d < PathKeepAway) continue;
                        int p00, p10, p01, p11; float tx, tz;
                        Bilinear(I, J, out p00, out p10, out p01, out p11, out tx, out tz);
                        float v = (fc[p00] * (1 - tx) + fc[p10] * tx) * (1 - tz) + (fc[p01] * (1 - tx) + fc[p11] * tx) * tz;
                        if (v > 0.5f) { l2[o] = CART; blobs++; }
                    }
                log.Add("layer CARTPATH: centreline strips " + strip + " fine cells, other paving " + blobs + " fine cells");
                continue;
            }
            var f = new float[n];
            bool any = false;
            for (int i = 0; i < n; i++) if (Array.IndexOf(members, L[i]) >= 0) { f[i] = 1f; any = true; }
            if (k == 4) AnchorTees(f);
            if (!any) continue;
            Blur(f, sigma);
            LayerF[k] = f;
            int painted = 0;
            for (int J = 0; J < nz2; J++)
                for (int I = 0; I < nx2; I++)
                {
                    int o = J * nx2 + I;
                    if (l2[o] == WATER) continue;
                    int p00, p10, p01, p11; float tx, tz;
                    Bilinear(I, J, out p00, out p10, out p01, out p11, out tx, out tz);
                    float v = (f[p00] * (1 - tx) + f[p10] * tx) * (1 - tz) + (f[p01] * (1 - tx) + f[p11] * tx) * tz;
                    if (v > Cut(k)) { l2[o] = k; painted++; }
                }
            log.Add("layer " + ClassName[k] + " (sigma " + (sigma * H).ToString("F2") + " m): " + painted + " fine cells");
        }

        int changed = 0;
        for (int J = 0; J < nz2; J++)
            for (int I = 0; I < nx2; I++)
                if (l2[J * nx2 + I] != L[(J / 2) * NX + (I / 2)]) changed++;
        NX = nx2; NZ = nz2; H *= 0.5f; VW = NX + 1;
        L = l2; Widx = w2;
        log.Add("supersampled to " + NX + "x" + NZ + " cells of " + H + " m; " + changed + " fine cells differ from the source labels");
    }

    // ------------------------------------------------------------------ cart path centrelines
    const byte CART = 7;
    const float ConcreteTint = 0.8f;   // theme default is 0.41 (dark asphalt)
    const float PathWidth = 2.6f;      // metres (the centreline file's width)
    const float PathKeepAway = 3.5f;   // classified paving closer than this to a centreline is replaced by the strip
    const float PathSimplify = 0.8f;   // Douglas-Peucker tolerance: wobble below this becomes a straight run
    const float PathFillet = 6f;       // bends are rounded over up to this distance either side of the corner

    static float[] PathDistance(int nx, int nz, float h)
    {
        string file = Data + "cart_path_centrelines.csv";
        if (!File.Exists(file)) { log.Add("no " + file + ": cart paths use the classification"); return null; }
        var raw = new SortedDictionary<int, List<Vector2>>();
        foreach (var line in File.ReadAllLines(file).Skip(1))
        {
            var p = line.Split(',');
            if (p.Length < 4) continue;
            int id = int.Parse(p[0]);
            List<Vector2> pts;
            if (!raw.TryGetValue(id, out pts)) raw[id] = pts = new List<Vector2>();
            pts.Add(new Vector2(float.Parse(p[2], CI), float.Parse(p[3], CI)));
        }
        var d = new float[nx * nz];
        for (int i = 0; i < d.Length; i++) d[i] = PathKeepAway;
        int before = 0, after = 0; float length = 0;
        foreach (var pts in raw.Values)
        {
            before += pts.Count;
            var simple = Simplify(pts, PathSimplify);
            var path = Fillet(simple, PathFillet);
            after += simple.Count;
            for (int s = 0; s + 1 < path.Count; s++)
            {
                Vector2 a = path[s], b = path[s + 1];
                length += (b - a).magnitude;
                float r = PathKeepAway;
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - r - X0) / h)), i1 = Mathf.Min(nx - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + r - X0) / h));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - r - Z0) / h)), j1 = Mathf.Min(nz - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + r - Z0) / h));
                Vector2 ab = b - a; float len2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        var c = new Vector2(X0 + (i + 0.5f) * h, Z0 + (j + 0.5f) * h);
                        float t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / len2);
                        float dd = (c - (a + ab * t)).magnitude;
                        int o = j * nx + i;
                        if (dd < d[o]) d[o] = dd;
                    }
            }
        }
        log.Add("cart path centrelines: " + raw.Count + " paths, " + (length / 1000f).ToString("F2") + " km; " + before + " points simplified to " + after + " corners (tolerance " + PathSimplify + " m), bends rounded over up to " + PathFillet + " m");
        return d;
    }

    // Douglas-Peucker: keep only the points needed to stay within tol of the original line.
    static List<Vector2> Simplify(List<Vector2> pts, float tol)
    {
        if (pts.Count < 3) return new List<Vector2>(pts);
        var keep = new bool[pts.Count];
        keep[0] = keep[pts.Count - 1] = true;
        var stack = new Stack<int[]>();
        stack.Push(new[] { 0, pts.Count - 1 });
        while (stack.Count > 0)
        {
            var seg = stack.Pop();
            int a = seg[0], b = seg[1], worst = -1; float wd = tol;
            Vector2 ab = pts[b] - pts[a]; float len = ab.magnitude;
            for (int i = a + 1; i < b; i++)
            {
                Vector2 ap = pts[i] - pts[a];
                float dd = len < 1e-4f ? ap.magnitude : Mathf.Abs(ab.x * ap.y - ab.y * ap.x) / len;
                if (dd > wd) { wd = dd; worst = i; }
            }
            if (worst < 0) continue;
            keep[worst] = true;
            stack.Push(new[] { a, worst }); stack.Push(new[] { worst, b });
        }
        var result = new List<Vector2>();
        for (int i = 0; i < pts.Count; i++) if (keep[i]) result.Add(pts[i]);
        return result;
    }

    // Round each corner with a quadratic curve that starts and ends up to r before/after the corner.
    static List<Vector2> Fillet(List<Vector2> pts, float r)
    {
        if (pts.Count < 3) return pts;
        var o = new List<Vector2> { pts[0] };
        for (int i = 1; i + 1 < pts.Count; i++)
        {
            Vector2 a = pts[i - 1], p = pts[i], b = pts[i + 1];
            float ra = Mathf.Min(r, 0.45f * (p - a).magnitude), rb = Mathf.Min(r, 0.45f * (b - p).magnitude);
            Vector2 q1 = p + (a - p).normalized * ra, q2 = p + (b - p).normalized * rb;
            const int steps = 8;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                o.Add((1 - t) * (1 - t) * q1 + 2 * (1 - t) * t * p + t * t * q2);
            }
        }
        o.Add(pts[pts.Count - 1]);
        return o;
    }

    // Source-grid bilinear sample positions for the centre of fine cell (I, J).
    static void Bilinear(int I, int J, out int p00, out int p10, out int p01, out int p11, out float tx, out float tz)
    {
        float fx = (I + 0.5f) / 2f - 0.5f, fz = (J + 0.5f) / 2f - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, NX - 2), z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, NZ - 2);
        tx = Mathf.Clamp01(fx - x0); tz = Mathf.Clamp01(fz - z0);
        p00 = z0 * NX + x0; p10 = p00 + 1; p01 = p00 + NX; p11 = p01 + 1;
    }

    static void Blur(float[] f, float sigma)
    {
        int rad = Mathf.CeilToInt(sigma * 3f);
        var w = new float[2 * rad + 1];
        float sum = 0;
        for (int i = -rad; i <= rad; i++) { w[i + rad] = Mathf.Exp(-0.5f * i * i / (sigma * sigma)); sum += w[i + rad]; }
        for (int i = 0; i < w.Length; i++) w[i] /= sum;
        var tmp = new float[f.Length];
        for (int r = 0; r < NZ; r++)
        {
            int row = r * NX;
            for (int c = 0; c < NX; c++)
            {
                float a = 0;
                for (int d = -rad; d <= rad; d++) { int cc = Mathf.Clamp(c + d, 0, NX - 1); a += f[row + cc] * w[d + rad]; }
                tmp[row + c] = a;
            }
        }
        for (int r = 0; r < NZ; r++)
            for (int c = 0; c < NX; c++)
            {
                float a = 0;
                for (int d = -rad; d <= rad; d++) { int rr = Mathf.Clamp(r + d, 0, NZ - 1); a += tmp[rr * NX + c] * w[d + rad]; }
                f[r * NX + c] = a;
            }
    }

    // ------------------------------------------------------------------ vertices
    static void BuildVertices(Terrain terrain)
    {
        int n = VW * (NZ + 1);
        VX = new float[n]; VZ = new float[n]; VY = new float[n];
        float oy = terrain.transform.position.y;
        for (int j = 0; j <= NZ; j++)
            for (int i = 0; i <= NX; i++)
            {
                int v = Vi(i, j);
                VX[v] = X0 + i * H; VZ[v] = Z0 + j * H;
                // Any water cell touching this corner -> flat at that pond's level.
                int wcell = -1;
                for (int dj = -1; dj <= 0 && wcell < 0; dj++)
                    for (int di = -1; di <= 0; di++)
                        if (Lab(i + di, j + dj) == WATER) { wcell = (j + dj) * NX + (i + di); break; }
                float lv;
                if (wcell >= 0 && Levels.TryGetValue(Widx[wcell], out lv)) VY[v] = oy + lv;
                else if (wcell >= 0) VY[v] = oy + terrain.SampleHeight(new Vector3(VX[v], 0, VZ[v])) - 0.1f;
                else VY[v] = float.NaN; // land: sampled after relaxation, at the final position
            }
    }

    // ------------------------------------------------------------------ edge snapping ("curve tracing")
    // Labels were decided at fine-cell centres from smooth fields, so the true smooth outline runs between the
    // cell centres. Every vertex on an edge between exactly two (non-water) surfaces is moved onto that outline
    // by solving separator(x, z) = 0 with a few Newton steps. The edge then follows a smooth curve instead of
    // cell borders. Junction vertices go to the mean of their snapped edge neighbours.
    static float[][] BaseF;
    static readonly Dictionary<byte, float[]> LayerF = new Dictionary<byte, float[]>();
    static float[] Dist, CartBlobF;
    static int CNX, CNZ;
    static float CH;
    static bool[] Snapped;
    const float SnapLimit = 0.9f; // max move from the grid corner, in fine cells

    // Painting order: a higher rank was painted later and wins where its own field says so.
    static int Rank(byte k)
    {
        switch (k)
        {
            case 2: return 1; case 3: return 2; case 10: return 3; case 5: return 4;
            case 4: return 5; case 6: return 6; case 7: return 7;
            default: return 0; // base classes: none, rough, deep rough, OB ground
        }
    }

    static float Coarse(float[] f, float x, float z)
    {
        float fx = (x - X0) / CH - 0.5f, fz = (z - Z0) / CH - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, CNX - 2), z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, CNZ - 2);
        float tx = Mathf.Clamp01(fx - x0), tz = Mathf.Clamp01(fz - z0);
        int p = z0 * CNX + x0;
        return (f[p] * (1 - tx) + f[p + 1] * tx) * (1 - tz) + (f[p + CNX] * (1 - tx) + f[p + CNX + 1] * tx) * tz;
    }

    static float Fine(float[] f, float x, float z)
    {
        float fx = (x - X0) / H - 0.5f, fz = (z - Z0) / H - 0.5f;
        int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, NX - 2), z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, NZ - 2);
        float tx = Mathf.Clamp01(fx - x0), tz = Mathf.Clamp01(fz - z0);
        int p = z0 * NX + x0;
        return (f[p] * (1 - tx) + f[p + 1] * tx) * (1 - tz) + (f[p + NX] * (1 - tx) + f[p + NX + 1] * tx) * tz;
    }

    // Zero on the outline between surfaces hi (painted later / stronger) and lo.
    static float Separator(byte hi, byte lo, bool cartStrip, float x, float z)
    {
        if (Rank(hi) == 0)
        {
            int a = Array.IndexOf(BaseClasses, hi), b = Array.IndexOf(BaseClasses, lo);
            return Coarse(BaseF[a], x, z) - Coarse(BaseF[b], x, z);
        }
        if (hi == CART && cartStrip) return PathWidth * 0.5f - Fine(Dist, x, z);
        float[] f = hi == CART ? CartBlobF : LayerF[hi];
        return Coarse(f, x, z) - Cut(hi);
    }

    // Fallback outline for edges whose labels were changed after the smooth fields were made (island cleanup):
    // the 0.5 contour of the class's own final label mask, lightly blurred on the fine grid.
    static Dictionary<byte, float[]> fallbackF;
    static bool FallbackSnap(byte hi, float ox, float oz, float lim, ref float x, ref float z)
    {
        float[] f;
        if (!fallbackF.TryGetValue(hi, out f))
        {
            f = new float[NX * NZ];
            for (int i = 0; i < f.Length; i++) if (L[i] == hi) f[i] = 1f;
            Blur(f, 2f);
            fallbackF[hi] = f;
        }
        float px = ox, pz = oz, e = 0.02f;
        for (int it = 0; it < 8; it++)
        {
            float g = Fine(f, px, pz) - 0.5f;
            if (Mathf.Abs(g) < 1e-3f) { x = px; z = pz; return true; }
            float gx = (Fine(f, px + e, pz) - Fine(f, px - e, pz)) / (2 * e);
            float gz = (Fine(f, px, pz + e) - Fine(f, px, pz - e)) / (2 * e);
            float g2 = gx * gx + gz * gz;
            if (g2 < 1e-10f) return false;
            px = Mathf.Clamp(px - g * gx / g2, ox - lim, ox + lim); pz = Mathf.Clamp(pz - g * gz / g2, oz - lim, oz + lim);
        }
        if (Mathf.Abs(Fine(f, px, pz) - 0.5f) < 0.02f) { x = px; z = pz; return true; }
        return false;
    }

    static void SnapBoundaries()
    {
        Snapped = new bool[VW * (NZ + 1)];
        if (BaseF == null) return;
        int snapped = 0, failed = 0, junctions = 0, fallback = 0;
        fallbackF = new Dictionary<byte, float[]>();
        float lim = SnapLimit * H, e = 0.02f;
        var junctionList = new List<int>();
        var failedPairs = new Dictionary<string, int>();
        for (int j = 1; j < NZ; j++)
            for (int i = 1; i < NX; i++)
            {
                byte a = Lab(i - 1, j - 1), b = Lab(i, j - 1), c = Lab(i - 1, j), d = Lab(i, j);
                if (a == b && b == c && c == d) continue;
                byte p = a, q = 0; bool two = true, hasQ = false;
                foreach (var l in new[] { b, c, d })
                {
                    if (l == p) continue;
                    if (!hasQ) { q = l; hasQ = true; } else if (l != q) two = false;
                }
                if (p == WATER || q == WATER) continue;
                int v = Vi(i, j);
                if (!two) { junctionList.Add(v); continue; }
                byte hi = Rank(p) >= Rank(q) ? p : q, lo = hi == p ? q : p;
                if (Rank(hi) == Rank(lo) && Rank(hi) != 0) { junctionList.Add(v); continue; }
                float ox = X0 + i * H, oz = Z0 + j * H, x = ox, z = oz;
                bool strip = hi == CART && Dist != null && Fine(Dist, ox, oz) < PathKeepAway - 0.5f;
                if (hi == CART && Dist == null) { failed++; continue; }
                bool ok = false;
                for (int it = 0; it < 6; it++)
                {
                    float g = Separator(hi, lo, strip, x, z);
                    float gx = (Separator(hi, lo, strip, x + e, z) - Separator(hi, lo, strip, x - e, z)) / (2 * e);
                    float gz = (Separator(hi, lo, strip, x, z + e) - Separator(hi, lo, strip, x, z - e)) / (2 * e);
                    float g2 = gx * gx + gz * gz;
                    if (g2 < 1e-10f) break;
                    x -= g * gx / g2; z -= g * gz / g2;
                    x = Mathf.Clamp(x, ox - lim, ox + lim); z = Mathf.Clamp(z, oz - lim, oz + lim);
                    if (Mathf.Abs(g) < 1e-4f) { ok = true; break; }
                }
                if (!ok && Mathf.Abs(Separator(hi, lo, strip, x, z)) > 0.02f && FallbackSnap(hi, ox, oz, lim, ref x, ref z)) { fallback++; ok = true; }
                if (!ok && Mathf.Abs(Separator(hi, lo, strip, x, z)) > 0.02f) { failed++; VX[v] = x; VZ[v] = z; string pk = ClassName[hi] + "/" + ClassName[lo]; int pc; failedPairs.TryGetValue(pk, out pc); failedPairs[pk] = pc + 1; continue; }
                VX[v] = x; VZ[v] = z; Snapped[v] = true; snapped++;
            }
        // Junctions: mean of the edge vertices around them (most of which are now on the outlines).
        foreach (int v in junctionList)
        {
            int i = v % VW, j = v / VW;
            float sx = 0, sz = 0; int n = 0;
            foreach (int u in new[] { Vi(i + 1, j), Vi(i - 1, j), Vi(i, j + 1), Vi(i, j - 1) })
                if (Snapped[u]) { sx += VX[u]; sz += VZ[u]; n++; }
            if (n < 2) continue;
            float ox = X0 + i * H, oz = Z0 + j * H, lim2 = 0.9f * H;
            VX[v] = Mathf.Clamp(sx / n, ox - lim2, ox + lim2); VZ[v] = Mathf.Clamp(sz / n, oz - lim2, oz + lim2);
            junctions++;
        }
        foreach (int v in junctionList) Snapped[v] = true;
        log.Add("edge vertices snapped onto smooth outlines: " + snapped + " (not solvable: " + failed + " [" + string.Join(", ", failedPairs.OrderByDescending(p => p.Value).Select(p => p.Key + "=" + p.Value).ToArray()) + "]), junctions placed: " + junctions + " of " + junctionList.Count);
        log.Add("edge vertices placed on the smoothed final outline instead (labels changed by cleanup): " + fallback);
        BaseF = null; LayerF.Clear(); Dist = null; CartBlobF = null; fallbackF = null;
    }

    static void RelaxBoundaries()
    {
        // Boundary edges between label regions run along the vertex grid. A vertex on exactly two boundary
        // edges lies on a simple curve and is smoothed towards its two curve neighbours; junctions stay put.
        var movers = new List<int>(); var nbA = new List<int>(); var nbB = new List<int>(); var wt = new List<float>();
        for (int j = 0; j <= NZ; j++)
            for (int i = 0; i <= NX; i++)
            {
                byte a = Lab(i - 1, j - 1), b = Lab(i, j - 1), c = Lab(i - 1, j), d = Lab(i, j);
                if (a == b && b == c && c == d) continue;
                var nb = new List<int>(4);
                if (b != d) nb.Add(Vi(i + 1, j));   // right edge separates (i,j-1) | (i,j)
                if (a != c) nb.Add(Vi(i - 1, j));   // left edge separates (i-1,j-1) | (i-1,j)
                if (c != d) nb.Add(Vi(i, j + 1));   // up edge separates (i-1,j) | (i,j)
                if (a != b) nb.Add(Vi(i, j - 1));   // down edge separates (i-1,j-1) | (i,j-1)
                if (nb.Count != 2) continue;
                if (i == 0 || j == 0 || i == NX || j == NZ) continue;
                // Snapped vertices (already on their smooth outline) are smoothed too, gently: any leftover notch
                // becomes a soft bulge. Smoothness is preferred over exactness (each vertex stays within MaxShift).
                wt.Add(Snapped != null && Snapped[Vi(i, j)] ? SnappedSmoothing : 0.5f);
                movers.Add(Vi(i, j)); nbA.Add(nb[0]); nbB.Add(nb[1]);
            }
        var nx = new float[movers.Count]; var nz = new float[movers.Count];
        float lim = MaxShift * H;
        for (int it = 0; it < SmoothIterations; it++)
        {
            for (int m = 0; m < movers.Count; m++)
            {
                int v = movers[m];
                float tx = 0.5f * (VX[nbA[m]] + VX[nbB[m]]), tz = 0.5f * (VZ[nbA[m]] + VZ[nbB[m]]);
                int i = v % VW, j = v / VW;
                float ox = X0 + i * H, oz = Z0 + j * H;
                nx[m] = Mathf.Clamp(Mathf.Lerp(VX[v], tx, wt[m]), ox - lim, ox + lim);
                nz[m] = Mathf.Clamp(Mathf.Lerp(VZ[v], tz, wt[m]), oz - lim, oz + lim);
            }
            for (int m = 0; m < movers.Count; m++) { VX[movers[m]] = nx[m]; VZ[movers[m]] = nz[m]; }
        }
        log.Add("boundary vertices smoothed: " + movers.Count + " (" + SmoothIterations + " iterations, max shift " + lim.ToString("F2") + " m)");
    }

    static float Y(Terrain terrain, int v)
    {
        if (float.IsNaN(VY[v])) VY[v] = terrain.transform.position.y + terrain.SampleHeight(new Vector3(VX[v], 0, VZ[v])) + Lift;
        return VY[v];
    }

    // ------------------------------------------------------------------ meshes
    // Bunker lip: the sand surface sits LipDepth below the surrounding turf, joined by a vertical dirt face
    // (part of the bunker mesh, so it has the sand collider: the ball drops in and a rolling ball hits the lip).
    // The lip face uses the bunker material's Red channel (dirt); the sand itself stays sand (painting its edge
    // vertices smeared dirt across large merged triangles).
    const byte BUNKER = 6;
    static readonly Color LipPaint = new Color(1, 0, 0, 1);
    const string LipTexture = "Assets/GroundTextures/ground1";  // + _Diffuse.tga / _Normal.tga
    const float LipTile = 0.6f;    // metres per texture repeat on the lip face
    static readonly Color LipShade = new Color(0.4f, 0.42f, 0.42f, 1);  // tint: darker, less red = damper-looking soil

    // Varying lip (parkland range): deepest on the face side, where the turf rises out of the bunker, and
    // shallow on the level or entry side. Rise = LiDAR height LipProbe outside the edge minus LipProbe inside.
    const float LipMin = 0.038f, LipMax = 0.10f;      // 1.5 in .. 4 in
    const float RiseLow = 0.10f, RiseHigh = 0.80f;    // rise (m) mapped to LipMin .. LipMax
    const float LipProbe = 1.5f;
    static Dictionary<int, float> lipAt;
    static float LipAt(int v) { float d; return lipAt != null && lipAt.TryGetValue(v, out d) ? d : 0.5f * (LipMin + LipMax); }

    static void ComputeLipDepths(Terrain t)
    {
        lipAt = new Dictionary<int, float>();
        var verts = new List<int>(); var edge = new List<int>(); var isEdge = new HashSet<int>();
        int[] dc = { -1, 0, -1, 0 }, dr = { -1, -1, 0, 0 };
        var rises = new List<float>();
        for (int r = 0; r <= NZ; r++)
            for (int c = 0; c <= NX; c++)
            {
                int n = 0; float ox = 0, oz = 0;
                for (int q = 0; q < 4; q++)
                {
                    bool bunk = Lab(c + dc[q], r + dr[q]) == BUNKER;
                    if (bunk) n++;
                    float s = bunk ? -1f : 1f;
                    ox += s * (dc[q] + 0.5f); oz += s * (dr[q] + 0.5f);
                }
                if (n == 0) continue;
                int v = Vi(c, r);
                verts.Add(v);
                if (n == 4) continue;
                edge.Add(v); isEdge.Add(v);
                var dir = new Vector2(ox, oz);
                float depth = 0.5f * (LipMin + LipMax);
                if (dir.sqrMagnitude > 1e-4f)
                {
                    dir.Normalize();
                    float y0 = t.transform.position.y;
                    float hOut = t.SampleHeight(new Vector3(VX[v] + dir.x * LipProbe, 0, VZ[v] + dir.y * LipProbe));
                    float hIn = t.SampleHeight(new Vector3(VX[v] - dir.x * LipProbe, 0, VZ[v] - dir.y * LipProbe));
                    float rise = hOut - hIn;
                    rises.Add(rise);
                    depth = Mathf.Lerp(LipMin, LipMax, Mathf.InverseLerp(RiseLow, RiseHigh, rise));
                }
                lipAt[v] = depth;
            }
        // Smooth along the edge so the lip height changes gradually around the bunker.
        int[] nb = { 1, -1, VW, -VW, VW + 1, VW - 1, -VW + 1, -VW - 1 };
        for (int it = 0; it < 8; it++)
        {
            var next = new Dictionary<int, float>();
            foreach (int v in edge)
            {
                float sum = lipAt[v]; int cnt = 1;
                foreach (int o in nb) if (isEdge.Contains(v + o)) { sum += lipAt[v + o]; cnt++; }
                next[v] = sum / cnt;
            }
            foreach (var kv in next) lipAt[kv.Key] = kv.Value;
        }
        // Fill the sand interior smoothly from the edge values (Jacobi relaxation, edges fixed).
        var inner = verts.Where(v => !isEdge.Contains(v)).ToList();
        foreach (int v in inner) lipAt[v] = 0.5f * (LipMin + LipMax);
        for (int it = 0; it < 300; it++)
        {
            var next = new float[inner.Count];
            for (int m = 0; m < inner.Count; m++)
            {
                int v = inner[m]; float sum = 0; int cnt = 0; float d;
                for (int q = 0; q < 4; q++) if (lipAt.TryGetValue(v + nb[q], out d)) { sum += d; cnt++; }
                next[m] = cnt > 0 ? sum / cnt : lipAt[v];
            }
            for (int m = 0; m < inner.Count; m++) lipAt[inner[m]] = next[m];
        }
        rises.Sort();
        var depths = edge.Select(v => lipAt[v]).OrderBy(x => x).ToList();
        Func<List<float>, float, string> pct = (l, p) => l.Count == 0 ? "-" : l[Mathf.Clamp((int)(p * l.Count), 0, l.Count - 1)].ToString("F3");
        log.Add("bunker lip: " + edge.Count + " edge vertices; LiDAR rise p10/p50/p90 = " + pct(rises, 0.1f) + "/" + pct(rises, 0.5f) + "/" + pct(rises, 0.9f)
            + " m; lip depth p10/p50/p90 = " + pct(depths, 0.1f) + "/" + pct(depths, 0.5f) + "/" + pct(depths, 0.9f) + " m");
    }

    class Builder
    {
        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Color> Colors = new List<Color>();
        public readonly List<int> Tris = new List<int>();
        public readonly List<int> LipTris = new List<int>();   // bunker lip faces: second submesh, soil material
        public readonly Dictionary<int, Vector2> UV = new Dictionary<int, Vector2>();
        public readonly Dictionary<int, Vector3> Normal = new Dictionary<int, Vector3>();
        public float Offset;
        public Color Paint;
        public byte Class;
        readonly Dictionary<int, int> map = new Dictionary<int, int>();
        public int Grid(int v, Terrain t)
        {
            int id;
            if (map.TryGetValue(v, out id)) return id;
            id = Verts.Count; Verts.Add(new Vector3(VX[v], Y(t, v) + (Class == BUNKER ? -LipAt(v) : Offset), VZ[v])); map[v] = id;
            Colors.Add(Paint);
            return id;
        }
        public int Free(Vector3 p) { return Free(p, Paint); }
        public int Free(Vector3 p, Color c) { Verts.Add(p); Colors.Add(c); return Verts.Count - 1; }
    }

    static Dictionary<int, Builder> builders;
    static int fans, quads, flipped, lipFaces;

    static Builder B(int k)
    {
        Builder b;
        if (!builders.TryGetValue(k, out b))
        {
            b = new Builder { Class = (byte)k, Offset = 0f, Paint = BeavercreekOpcdSurfaceTest.DefaultPaint(ClassName[k]) };
            builders[k] = b;
        }
        return b;
    }

    // Vertical lip faces on every edge between a bunker cell and a non-bunker cell in the given cell range.
    static void Lips(Terrain t, int c0, int c1, int r0, int r1)
    {
        for (int r = r0; r < r1; r++)
            for (int c = c0; c < c1; c++)
            {
                if (Lab(c, r) != BUNKER) continue;
                var b = B(BUNKER);
                // each side: its two corner vertices and the neighbouring cell
                int[][] sides = {
                    new[] { Vi(c, r), Vi(c + 1, r), c, r - 1 }, new[] { Vi(c + 1, r), Vi(c + 1, r + 1), c + 1, r },
                    new[] { Vi(c + 1, r + 1), Vi(c, r + 1), c, r + 1 }, new[] { Vi(c, r + 1), Vi(c, r), c - 1, r } };
                foreach (var s in sides)
                {
                    if (Lab(s[2], s[3]) == BUNKER || Lab(s[2], s[3]) == 0 && (s[2] < 0 || s[3] < 0 || s[2] >= NX || s[3] >= NZ)) continue;
                    var top1 = new Vector3(VX[s[0]], Y(t, s[0]), VZ[s[0]]);
                    var top2 = new Vector3(VX[s[1]], Y(t, s[1]), VZ[s[1]]);
                    var bot1 = top1 - Vector3.up * LipAt(s[0]); var bot2 = top2 - Vector3.up * LipAt(s[1]);
                    int a = b.Free(top1, LipPaint), bb = b.Free(top2, LipPaint), cc = b.Free(bot2, LipPaint), d = b.Free(bot1, LipPaint);
                    // face the bunker interior
                    var n = Vector3.Cross(top2 - top1, bot1 - top1);
                    // inward = from the turf cell towards the bunker cell (grid-fixed, so vertex smoothing cannot flip it)
                    var toIn = new Vector3(c - s[2], 0, r - s[3]);
                    // Soil texture wrapped on the face: u along the actual edge direction (same formula for neighbouring
                    // segments of a curve, so no seams), v up the height.
                    var ed = top2 - top1; bool sameSign = ed.x * ed.z >= 0;
                    Func<Vector3, Vector2> uv = p => new Vector2((Mathf.Abs(ed.x) > 3f * Mathf.Abs(ed.z) ? p.x : Mathf.Abs(ed.z) > 3f * Mathf.Abs(ed.x) ? p.z : sameSign ? (p.x + p.z) * 0.7071f : (p.x - p.z) * 0.7071f) / LipTile, p.y / LipTile);
                    b.UV[a] = uv(top1); b.UV[bb] = uv(top2); b.UV[cc] = uv(bot2); b.UV[d] = uv(bot1);
                    // Lighting normal from the real edge direction (perpendicular, facing into the bunker), tilted up.
                    var hn = new Vector3(ed.z, 0, -ed.x).normalized; if (Vector3.Dot(hn, toIn) < 0) hn = -hn;
                    var faceN = (hn * 0.6f + Vector3.up * 0.8f).normalized;
                    b.Normal[a] = faceN; b.Normal[bb] = faceN; b.Normal[cc] = faceN; b.Normal[d] = faceN;
                    if (Vector3.Dot(new Vector3(n.x, 0, n.z), toIn) >= 0) b.LipTris.AddRange(new[] { a, bb, d, bb, cc, d });
                    else b.LipTris.AddRange(new[] { a, d, bb, bb, d, cc });
                    lipFaces++;
                }
            }
    }


    static void EmitMeshes(Terrain terrain, TerrainData td)
    {
        var theme = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(BeavercreekOpcdSurfaceTest.Theme));
        var overrides = BeavercreekOpcdSurfaceTest.NoGrassRoughMaterials(theme, Root);
        // Light concrete: the theme's concrete/asphalt material, Red channel (plain paving) lifted from dark asphalt grey.
        var concrete = new Material(theme.FindProperty("concreteMat").objectReferenceValue as Material) { name = "Cart Path Concrete" };
        concrete.SetColor("_RedBaseColorTint", new Color(ConcreteTint, ConcreteTint * 0.99f, ConcreteTint * 0.95f, 0));
        concrete.SetColor("_RedOverallColor", Color.white);
        concrete.SetFloat("_RedDetailOpacity", 0.3f);
        AssetDatabase.CreateAsset(concrete, Root + "/Materials/Cart Path Concrete.mat");
        overrides["concreteMat"] = concrete;
        // Bunker lip soil: UV-mapped Standard material (the MAHS shader projects from above and streaks on vertical faces).
        var lipSoil = new Material(Shader.Find("Standard")) { name = "Bunker Lip Soil" };
        lipSoil.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(LipTexture + "_Diffuse.tga");
        var lipNormal = AssetDatabase.LoadAssetAtPath<Texture2D>(LipTexture + "_Normal.tga");
        if (lipNormal != null) { lipSoil.SetTexture("_BumpMap", lipNormal); lipSoil.EnableKeyword("_NORMALMAP"); }
        lipSoil.color = LipShade;
        lipSoil.SetFloat("_Glossiness", 0.08f);
        AssetDatabase.CreateAsset(lipSoil, Root + "/Materials/Bunker Lip Soil.mat");
        var root = new GameObject("COURSE_SURFACES_SMOOTH");
        var parents = new Dictionary<int, Transform>();
        var assets = new Dictionary<int, Mesh>();
        var trisByClass = new int[ClassName.Length];
        int objects = 0;
        fans = 0; quads = 0; flipped = 0; lipFaces = 0;
        Vector3 org = terrain.transform.position, size = td.size;

        for (int cz = 0; cz * Chunk < NZ; cz++)
            for (int cx = 0; cx * Chunk < NX; cx++)
            {
                builders = new Dictionary<int, Builder>();
                for (int r0 = cz * Chunk; r0 < Math.Min(NZ, (cz + 1) * Chunk); r0 += MaxBlock)
                    for (int c0 = cx * Chunk; c0 < Math.Min(NX, (cx + 1) * Chunk); c0 += MaxBlock)
                        Emit(terrain, c0, r0, MaxBlock);
                Lips(terrain, cx * Chunk, Math.Min(NX, (cx + 1) * Chunk), cz * Chunk, Math.Min(NZ, (cz + 1) * Chunk));

                foreach (var kv in builders)
                {
                    int k = kv.Key; var b = kv.Value;
                    if (b.Tris.Count == 0 || k == WATER) continue; // water: the hand-placed WATER_PLANES are the water (visual + collider)
                    var mesh = new Mesh { name = "Smooth_" + ClassName[k] + "_" + cx + "_" + cz };
                    if (b.Verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(b.Verts);
                    mesh.subMeshCount = b.LipTris.Count > 0 ? 2 : 1;
                    mesh.SetTriangles(b.Tris, 0);
                    if (b.LipTris.Count > 0) mesh.SetTriangles(b.LipTris, 1);
                    var normals = b.Verts.Select((p, vi) => b.Normal.ContainsKey(vi) ? b.Normal[vi] : k == WATER ? Vector3.up : td.GetInterpolatedNormal((p.x - org.x) / size.x, (p.z - org.z) / size.z)).ToList();
                    mesh.SetNormals(normals);
                    mesh.SetUVs(0, b.Verts.Select((p, vi) => b.UV.ContainsKey(vi) ? b.UV[vi] : new Vector2(p.x / 10f, p.z / 10f)).ToList());
                    mesh.SetColors(b.Colors);
                    mesh.RecalculateBounds();

                    Mesh asset;
                    if (!assets.TryGetValue(k, out asset)) { AssetDatabase.CreateAsset(mesh, Root + "/CourseMeshes/" + ClassName[k] + ".asset"); assets[k] = mesh; }
                    else AssetDatabase.AddObjectToAsset(mesh, asset);

                    Transform parent;
                    if (!parents.TryGetValue(k, out parent))
                    {
                        parent = new GameObject("Surfaces_" + ClassName[k]).transform;
                        parent.SetParent(root.transform, false);
                        parents[k] = parent;
                    }
                    var go = new GameObject("Spline_" + ClassName[k] + "_" + cx + "_" + cz);
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    string field;
                    if (BeavercreekOpcdSurfaceTest.ThemeField.TryGetValue(ClassName[k], out field))
                    {
                        Material mat;
                        if (!overrides.TryGetValue(field, out mat)) mat = theme.FindProperty(field).objectReferenceValue as Material;
                        mr.sharedMaterial = mat;
                        if (b.LipTris.Count > 0) mr.sharedMaterials = new[] { mat, lipSoil };
                    }
                    else mr.enabled = false; // water: drawn by the existing WaterSurface_N planes
                    var mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mesh;
                    mc.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicMaterial>("Assets/Resources/Physics/" + ClassPhys[k] + ".physicMaterial");
                    if (mc.sharedMaterial == null) throw new Exception("Missing physics material " + ClassPhys[k]);
                    trisByClass[k] += b.Tris.Count / 3;
                    objects++;
                }
            }
        int total = 0;
        for (int k = 1; k < ClassName.Length; k++) { if (trisByClass[k] > 0) log.Add(ClassName[k] + " triangles=" + trisByClass[k] + " physics=" + ClassPhys[k]); total += trisByClass[k]; }
        log.Add("surface objects=" + objects + " triangles=" + total + " merged blocks=" + fans + " single cells=" + quads + " flipped cells=" + flipped + "; bunker lip faces=" + lipFaces + " (" + (LipMin * 100).ToString("F1") + "-" + (LipMax * 100).ToString("F1") + " cm)");
    }

    static void Emit(Terrain t, int c0, int r0, int s)
    {
        if (c0 >= NX || r0 >= NZ) return;
        if (s > 1)
        {
            if (CanMerge(t, c0, r0, s)) { Fan(t, c0, r0, s); return; }
            int h = s / 2;
            Emit(t, c0, r0, h); Emit(t, c0 + h, r0, h); Emit(t, c0, r0 + h, h); Emit(t, c0 + h, r0 + h, h);
            return;
        }
        byte k = Lab(c0, r0);
        if (k != 0) Quad(t, c0, r0, k);
    }

    static bool CanMerge(Terrain t, int c0, int r0, int s)
    {
        if (c0 + s > NX || r0 + s > NZ) return false;
        byte k = Lab(c0, r0);
        if (k == 0) return false;
        for (int r = r0; r < r0 + s; r++) for (int c = c0; c < c0 + s; c++) if (L[r * NX + c] != k) return false;
        if (k == WATER) return true;
        float hc = CenterY(t, c0, r0, s, k);
        float tol = Tol[k];
        for (int j = r0 + 1; j < r0 + s; j++)
            for (int i = c0 + 1; i < c0 + s; i++)
                if (Mathf.Abs(FanHeight(t, c0, r0, s, hc, i, j) - Y(t, Vi(i, j))) > tol) return false;
        return true;
    }

    static float CenterY(Terrain t, int c0, int r0, int s, byte k)
    {
        if (k == WATER) return Y(t, Vi(c0, r0));
        float x = X0 + (c0 + s * 0.5f) * H, z = Z0 + (r0 + s * 0.5f) * H;
        return t.transform.position.y + t.SampleHeight(new Vector3(x, 0, z)) + Lift;
    }

    // Height of the fan surface (centre + perimeter vertices) above grid point (i, j) inside the block.
    static float FanHeight(Terrain t, int c0, int r0, int s, float hc, int i, int j)
    {
        float half = s * 0.5f, cx = c0 + half, cz = r0 + half;
        float dx = i - cx, dz = j - cz, m = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
        if (m < 1e-4f) return hc;
        float lam = half / m, bx = cx + dx * lam, bz = cz + dz * lam, hb;
        if (Mathf.Abs(dx) >= Mathf.Abs(dz))
        {
            int ii = dx > 0 ? c0 + s : c0;
            int j0 = Mathf.Clamp(Mathf.FloorToInt(bz), r0, r0 + s - 1);
            hb = Mathf.Lerp(Y(t, Vi(ii, j0)), Y(t, Vi(ii, j0 + 1)), bz - j0);
        }
        else
        {
            int jj = dz > 0 ? r0 + s : r0;
            int i0 = Mathf.Clamp(Mathf.FloorToInt(bx), c0, c0 + s - 1);
            hb = Mathf.Lerp(Y(t, Vi(i0, jj)), Y(t, Vi(i0 + 1, jj)), bx - i0);
        }
        return hc + (hb - hc) / lam;
    }

    static void Fan(Terrain t, int c0, int r0, int s)
    {
        byte k = Lab(c0, r0);
        var b = B(k);
        int centre = b.Free(new Vector3(X0 + (c0 + s * 0.5f) * H, CenterY(t, c0, r0, s, k) + (k == BUNKER ? -LipAt(Vi(c0 + s / 2, r0 + s / 2)) : b.Offset), Z0 + (r0 + s * 0.5f) * H));
        var ring = new List<int>(4 * s);
        for (int i = c0; i < c0 + s; i++) ring.Add(b.Grid(Vi(i, r0), t));               // bottom, left -> right
        for (int j = r0; j < r0 + s; j++) ring.Add(b.Grid(Vi(c0 + s, j), t));           // right, up
        for (int i = c0 + s; i > c0; i--) ring.Add(b.Grid(Vi(i, r0 + s), t));           // top, right -> left
        for (int j = r0 + s; j > r0; j--) ring.Add(b.Grid(Vi(c0, j), t));               // left, down
        for (int n = 0; n < ring.Count; n++)
        {
            b.Tris.Add(centre); b.Tris.Add(ring[(n + 1) % ring.Count]); b.Tris.Add(ring[n]); // clockwise from above
        }
        fans++;
    }

    static float Cross(int a, int b, int c)
    {
        return (VX[b] - VX[a]) * (VZ[c] - VZ[a]) - (VZ[b] - VZ[a]) * (VX[c] - VX[a]);
    }

    static void Quad(Terrain t, int c, int r, byte k)
    {
        int a = Vi(c, r), bb = Vi(c + 1, r), cc = Vi(c + 1, r + 1), d = Vi(c, r + 1);
        var b = B(k);
        int ia = b.Grid(a, t), ib = b.Grid(bb, t), ic = b.Grid(cc, t), id = b.Grid(d, t);
        // Clockwise (from above) triangles; pick the diagonal that keeps both valid after relaxation.
        if (Cross(a, d, cc) < 0 && Cross(a, cc, bb) < 0) { b.Tris.AddRange(new[] { ia, id, ic, ia, ic, ib }); }
        else { b.Tris.AddRange(new[] { ia, id, ib, id, ic, ib }); if (!(Cross(a, d, bb) < 0 && Cross(d, cc, bb) < 0)) flipped++; }
        quads++;
    }
}



