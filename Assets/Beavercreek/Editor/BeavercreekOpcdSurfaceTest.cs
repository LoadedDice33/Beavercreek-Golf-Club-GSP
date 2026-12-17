using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Experiment: the standard OPCD look on the existing course. Builds an isolated copy of the course scene
// (own terrain data and surface meshes, so the main scene is never touched) where:
//   - the Spline_ surface meshes are visible and use the OPCD "v4_default" theme materials,
//   - the copied meshes get black vertex colours (the MAHS shader's unpainted base channel),
//   - the copied terrain is lowered under every surface mesh (like GSP > Lower Terrain Under Meshes),
//   - the photo-era edge/path ribbons are hidden.
// Re-running deletes and rebuilds Assets/Beavercreek/Experiments/OPCD Surfaces/.
//   Unity.exe -batchmode -projectPath . -executeMethod BeavercreekOpcdSurfaceTest.Run -logFile Logs/opcd_test.log
// Optional comparison screenshots (needs a GPU, so no -nographics): BeavercreekOpcdSurfaceTest.Shots -> Logs/shots/
public static class BeavercreekOpcdSurfaceTest
{
    const string Root = "Assets/Beavercreek/Experiments/OPCD Surfaces";
    internal const string TestScene = Root + "/Beavercreek Golf Club OPCD Test.unity";
    internal const string Theme = "Assets/Resources/OPCDThemes/v4_default.asset";
    const float LowerBy = 0.10f;

    // Surface type (from Spline_<TYPE>_<n>) -> theme field. Water stays invisible: WaterSurface_N objects draw the water.
    internal static readonly Dictionary<string, string> ThemeField = new Dictionary<string, string>
    {
        { "FAIRWAY", "fairwayMat" }, { "COLLAR", "fairwayMat" }, { "GREEN", "greenMat" }, { "TEE", "teeMat" },
        { "ROUGH", "roughMat" }, { "SEMIROUGH", "semiRoughMat" }, { "DEEPROUGH", "deepRoughMat" },
        { "OBGROUND", "deepRoughMat" }, { "BUNKER", "bunkerMat" }, { "CARTPATH", "concreteMat" },
    };

    internal static readonly StringBuilder Log = new StringBuilder();

    // Default vertex paint per surface mesh file. MAHS materials pick one of 4 looks per channel:
    //   Fairway: Green = mowlines (Red would switch to the satellite image). Green: Red = striped putting turf (its Green channel is a khaki soil look).
    //   Collar uses the Fairway material unpainted (no mowlines) so it reads as fringe. Others: unpainted base.
    internal static Color DefaultPaint(string meshFile)
    {
        switch (meshFile.ToUpperInvariant())
        {
            case "FAIRWAY": return new Color(0, 1, 0, 1);
            case "GREEN":
            case "SEMIROUGH": // unpainted has a brown dirt detail
            case "CARTPATH": return new Color(1, 0, 0, 1); // unpainted is brown soil; Red is plain paving
            default: return new Color(0, 0, 0, 1);
        }
    }

    [MenuItem("Tools/Beavercreek/Experiments/Build OPCD Surfaces Test Scene")]
    public static void Run()
    {
        int code = 0;
        try { Build(); Log.AppendLine("DONE"); }
        catch (Exception e) { Log.AppendLine("FAILED: " + e); code = 1; }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/opcd_test.txt", Log.ToString());
        Debug.Log(Log.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static void Build()
    {
        if (AssetDatabase.IsValidFolder(Root)) AssetDatabase.DeleteAsset(Root);
        EnsureFolder(Root + "/CourseMeshes");
        EnsureFolder(Root + "/Terrain");

        // 1. Scene copy.
        var main = EditorSceneManager.OpenScene(BeavercreekValidator.ScenePath, OpenSceneMode.Single);
        if (!EditorSceneManager.SaveScene(main, TestScene, true)) throw new Exception("Could not copy scene");
        var scene = EditorSceneManager.OpenScene(TestScene, OpenSceneMode.Single);

        // 2. Terrain data copy.
        var terrain = UnityEngine.Object.FindObjectsOfType<Terrain>().Single();
        string srcTd = AssetDatabase.GetAssetPath(terrain.terrainData);
        string dstTd = Root + "/Terrain/Beavercreek Terrain OPCD Test.asset";
        if (!AssetDatabase.CopyAsset(srcTd, dstTd)) throw new Exception("Could not copy terrain data");
        var td = AssetDatabase.LoadAssetAtPath<TerrainData>(dstTd);
        terrain.terrainData = td;
        var tc = terrain.GetComponent<TerrainCollider>();
        if (tc != null) tc.terrainData = td;
        Log.AppendLine("terrain data: " + dstTd);

        // 3. Surface mesh copies (with black vertex colours), remapped onto the scene objects.
        var splines = UnityEngine.Object.FindObjectsOfType<MeshFilter>().Where(m => m.name.StartsWith("Spline_")).ToArray();
        var meshMap = new Dictionary<Mesh, Mesh>();
        foreach (var src in splines.Select(m => AssetDatabase.GetAssetPath(m.sharedMesh)).Distinct())
        {
            string dst = Root + "/CourseMeshes/" + Path.GetFileName(src);
            if (!AssetDatabase.CopyAsset(src, dst)) throw new Exception("Could not copy " + src);
            var copies = AssetDatabase.LoadAllAssetsAtPath(dst).OfType<Mesh>().ToDictionary(m => m.name);
            foreach (var orig in AssetDatabase.LoadAllAssetsAtPath(src).OfType<Mesh>())
            {
                var copy = copies[orig.name];
                copy.colors = Enumerable.Repeat(DefaultPaint(Path.GetFileNameWithoutExtension(src)), copy.vertexCount).ToArray();
                EditorUtility.SetDirty(copy);
                meshMap[orig] = copy;
            }
        }

        // 4. Theme materials + visible renderers.
        var theme = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(Theme));
        var overrides = NoGrassRoughMaterials(theme, Root);
        var counts = new Dictionary<string, int>();
        foreach (var mf in splines)
        {
            var copy = meshMap[mf.sharedMesh];
            mf.sharedMesh = copy;
            var mc = mf.GetComponent<MeshCollider>();
            if (mc != null) mc.sharedMesh = copy;

            string type = SurfaceType(mf.name);
            var mr = mf.GetComponent<MeshRenderer>();
            string field;
            if (mr == null || !ThemeField.TryGetValue(type, out field)) continue;
            Material mat;
            if (!overrides.TryGetValue(field, out mat)) mat = theme.FindProperty(field).objectReferenceValue as Material;
            if (mat == null) throw new Exception("Theme has no material for " + field);
            mr.sharedMaterial = mat;
            mr.enabled = true;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            counts[type + " -> " + mat.name] = (counts.ContainsKey(type + " -> " + mat.name) ? counts[type + " -> " + mat.name] : 0) + 1;
        }
        foreach (var kv in counts.OrderBy(k => k.Key)) Log.AppendLine("visible " + kv.Key + ": " + kv.Value);

        // 5. Hide the ribbons that only existed to sharpen the photo-painted terrain.
        foreach (var name in new[] { "BCGC_EDGE_RIBBONS", "BCGC_PATH_RIBBONS" })
        {
            var go = GameObject.Find(name);
            if (go != null) { go.SetActive(false); Log.AppendLine("hidden " + name); }
        }

        // 6. Lower the terrain under every surface mesh.
        Physics.SyncTransforms();
        LowerTerrain(terrain, td);

        AssetDatabase.SaveAssets();
        if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save test scene");
        Log.AppendLine("scene: " + TestScene);
    }

    // OPCD rough materials are the soil layer under Stix 3D grass (not installed here), so on their own they
    // render as cracked dirt. Stand-ins: copies of the theme's semi rough with the theme's rough-blend detail
    // settings, darker for rough and darker again for deep rough. Only the Black (unpainted) channel matters.
    internal static Dictionary<string, Material> NoGrassRoughMaterials(SerializedObject theme, string folder)
    {
        EnsureFolder(folder + "/Materials");
        var semi = theme.FindProperty("semiRoughMat").objectReferenceValue as Material;
        var result = new Dictionary<string, Material>();
        foreach (var spec in new[] { new object[] { "roughMat", "Rough (no 3D grass)", 0.66f }, new object[] { "deepRoughMat", "Deep Rough (no 3D grass)", 0.6f } })
        {
            var m = new Material(semi) { name = (string)spec[1] };
            float shade = (float)spec[2];
            m.SetFloat("_BlackBaseTiling", 50f);
            m.SetFloat("_BlackDetailIndex", 6f);
            m.SetFloat("_BlackDetailOpacity", 0.3f);
            m.SetColor("_BlackOverallColor", new Color(shade, shade * 1.05f, shade * 0.85f, 0f));
            AssetDatabase.CreateAsset(m, folder + "/Materials/" + m.name + ".mat");
            result[(string)spec[0]] = m;
        }
        return result;
    }

    static string SurfaceType(string name)
    {
        // Spline_SEMIROUGH_12 -> SEMIROUGH
        string s = name.Substring("Spline_".Length);
        int us = s.LastIndexOf('_');
        return us > 0 ? s.Substring(0, us) : s;
    }

    // Lower the terrain under the Spline_ surfaces so it never shows through them. Unity draws distant terrain
    // with simplified (LOD) triangles that can rise above the true heights, so a small gap z-fights from far
    // away (aerial/flyover views). Points fully surrounded by surface drop LowerDeep; points on the outer edge
    // of the surfaces drop only LowerBy, so no visible gap opens under a surface's outer edge.
    const float LowerDeep = 0.5f;

    internal static void LowerTerrain(Terrain terrain, TerrainData td)
    {
        int res = td.heightmapResolution;
        var h = td.GetHeights(0, 0, res, res);
        Vector3 org = terrain.transform.position, size = td.size;
        var top = new float[res * res];
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float wx = org.x + x * size.x / (res - 1), wz = org.z + z * size.z / (res - 1);
                float ty = org.y + h[z, x] * size.y;
                float t = float.NaN;
                foreach (var r in Physics.RaycastAll(new Vector3(wx, ty + 30f, wz), Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                    // ignore surfaces buried well below the ground (e.g. the hidden part of a sunk water plane under a
                    // bank), so the terrain and the trees standing on it are not dragged down there
                    if (r.collider is MeshCollider && r.collider.name.StartsWith("Spline_") && r.point.y > ty - 0.3f && (float.IsNaN(t) || r.point.y < t)) t = r.point.y;
                top[z * res + x] = t;
            }
        int lowered = 0, deep = 0;
        float maxDrop = 0;
        for (int z = 0; z < res; z++)
            for (int x = 0; x < res; x++)
            {
                float t = top[z * res + x];
                if (float.IsNaN(t)) continue;
                bool inside = true;
                for (int dz = -1; dz <= 1 && inside; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, zz = z + dz;
                        if (xx < 0 || zz < 0 || xx >= res || zz >= res || float.IsNaN(top[zz * res + xx])) { inside = false; break; }
                    }
                float ty = org.y + h[z, x] * size.y;
                float target = t - (inside ? LowerDeep : LowerBy);
                if (ty <= target) continue;
                maxDrop = Mathf.Max(maxDrop, ty - target);
                h[z, x] = Mathf.Clamp01((target - org.y) / size.y);
                lowered++; if (inside) deep++;
            }
        td.SetHeights(0, 0, h);
        terrain.Flush();
        EditorUtility.SetDirty(td);
        Log.AppendLine("terrain points lowered under meshes: " + lowered + " of " + res * res + " (" + deep + " by " + LowerDeep + " m, edges by " + LowerBy + " m; max drop " + maxDrop.ToString("F2") + " m)");
    }

    internal static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    // ---------------------------------------------------------------- comparison screenshots
    // For holes 1, 7 and 14: a tee view, a green approach view and a close green view, for both scenes.
    public static void Shots()
    {
        int code = 0;
        try
        {
            Directory.CreateDirectory("Logs/shots");
            foreach (var pair in new[] { new[] { BeavercreekValidator.ScenePath, "main" }, new[] { TestScene, "opcd" }, new[] { BeavercreekSmoothSurfaces.Scene, "smooth" } }.Where(p => File.Exists(p[0])))
            {
                EditorSceneManager.OpenScene(pair[0], OpenSceneMode.Single);
                if (Environment.GetEnvironmentVariable("BCGC_SHOTS_NO_DETAILS") == "1") // diagnostic: hide terrain grass/detail meshes (not saved)
                    foreach (var tr in UnityEngine.Object.FindObjectsOfType<Terrain>()) tr.detailObjectDensity = 0f;
                if (Environment.GetEnvironmentVariable("BCGC_SHOTS_NO_TERRAIN") == "1") // diagnostic: hide the terrain surface (not saved)
                    foreach (var tr in UnityEngine.Object.FindObjectsOfType<Terrain>()) tr.drawHeightmap = false;
                var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.enabled && c.gameObject.activeInHierarchy);
                var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
                foreach (var holder in new[] { "TEMP HOLDER FOR TEES AND PINS", "TEMP HOLDER FOR OOB AND HAZARDS" })
                {
                    var h = GameObject.Find(holder);
                    if (h != null) foreach (var r in h.GetComponentsInChildren<Renderer>()) r.enabled = false; // not saved
                }
                foreach (int hole in new[] { 1, 7, 14 })
                {
                    var tee = all.Where(t => t.name.StartsWith("H" + hole + "_TEE_") || t.name.StartsWith("H" + hole.ToString("00") + "_TEE_")).OrderBy(t => t.name).LastOrDefault();
                    var pin = all.Where(t => t.name.StartsWith("H" + hole + "_PIN_") || t.name.StartsWith("H" + hole.ToString("00") + "_PIN_")).OrderBy(t => t.name).FirstOrDefault();
                    if (tee == null || pin == null) { Debug.LogWarning("no markers for hole " + hole); continue; }
                    Vector3 dir = pin.position - tee.position; dir.y = 0; dir.Normalize();
                    Shoot(cam, tee.position + Vector3.up * 1.7f + dir * 4f, pin.position, 55f, "Logs/shots/" + pair[1] + "_h" + hole + "_tee.png");
                    Shoot(cam, pin.position - dir * 60f + Vector3.up * 6f, pin.position, 45f, "Logs/shots/" + pair[1] + "_h" + hole + "_approach.png");
                    Shoot(cam, pin.position - dir * 12f + Vector3.up * 1.6f, pin.position, 60f, "Logs/shots/" + pair[1] + "_h" + hole + "_green.png");
                    Shoot(cam, tee.position - dir * 20f + Vector3.up * 45f, tee.position + dir * 180f, 60f, "Logs/shots/" + pair[1] + "_h" + hole + "_aerial.png");
                    Shoot(cam, tee.position + dir * 120f + Vector3.up * 14f, tee.position + dir * 200f, 60f, "Logs/shots/" + pair[1] + "_h" + hole + "_fairway.png");
                    Shoot(cam, tee.position + dir * 170f + Vector3.up * 160f, tee.position + dir * 171f, 50f, "Logs/shots/" + pair[1] + "_h" + hole + "_topdown.png");
                    var tees = all.Where(t => t.name.StartsWith("H" + hole.ToString("00") + "_TEE_")).Select(t => t.position).ToList();
                    var tc = tees.Aggregate(Vector3.zero, (a, b) => a + b) / tees.Count;
                    float spread = tees.Max(a => tees.Max(b => Vector3.Distance(a, b)));
                    Shoot(cam, tc + Vector3.up * Mathf.Max(50f, spread * 1.6f), tc + dir * 0.5f, 50f, "Logs/shots/" + pair[1] + "_h" + hole + "_tees.png");
                    // Close look across the bunker nearest the pin (lip check): find the nearest sand within 40 m.
                    Vector3 sand = Vector3.zero; float bestD = float.MaxValue;
                    for (float sx = -40f; sx <= 40f; sx += 1f)
                        for (float sz = -40f; sz <= 40f; sz += 1f)
                        {
                            RaycastHit hit;
                            var o = pin.position + new Vector3(sx, 50f, sz);
                            if (Physics.Raycast(o, Vector3.down, out hit, 100f) && hit.collider.sharedMaterial != null && hit.collider.sharedMaterial.name.StartsWith("GSPsand"))
                            {
                                float dd = sx * sx + sz * sz;
                                if (dd < bestD) { bestD = dd; sand = hit.point; }
                            }
                        }
                    if (bestD < float.MaxValue)
                    {
                        Vector3 away = sand - pin.position; away.y = 0; away = away.sqrMagnitude > 0.01f ? away.normalized : dir;
                        Shoot(cam, sand - away * 3f + Vector3.up * 1.2f, sand + away * 3f, 60f, "Logs/shots/" + pair[1] + "_h" + hole + "_bunker.png");
                    }
                }
            }
        }
        catch (Exception e) { Debug.LogError(e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    // Diagnostic: what is visible at given pixels of the hole-1 top-down shot of the smooth scene?
    // Pixels come from BCGC_PROBE_PIXELS="x,y;x,y;..." (image coordinates, origin top-left). Output: Logs/probe.txt
    public static void Probe()
    {
        int code = 0;
        var sb = new StringBuilder();
        try
        {
            EditorSceneManager.OpenScene(BeavercreekSmoothSurfaces.Scene, OpenSceneMode.Single);
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.enabled && c.gameObject.activeInHierarchy);
            var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
            var tee = all.Where(t => t.name.StartsWith("H01_TEE_")).OrderBy(t => t.name).Last();
            var pin = all.Where(t => t.name.StartsWith("H01_PIN_")).OrderBy(t => t.name).First();
            Vector3 dir = pin.position - tee.position; dir.y = 0; dir.Normalize();
            cam.transform.position = tee.position + dir * 170f + Vector3.up * 160f;
            cam.transform.LookAt(tee.position + dir * 171f);
            cam.fieldOfView = 50f;
            cam.targetTexture = new RenderTexture(1600, 900, 24);
            var renderers = UnityEngine.Object.FindObjectsOfType<Renderer>().Where(r => r.enabled && r.gameObject.activeInHierarchy).ToArray();
            foreach (var px in Environment.GetEnvironmentVariable("BCGC_PROBE_PIXELS").Split(';'))
            {
                var p = px.Split(',');
                var ray = cam.ScreenPointToRay(new Vector3(float.Parse(p[0]), 900f - float.Parse(p[1]), 0));
                sb.AppendLine("pixel " + px + ":");
                foreach (var h in Physics.RaycastAll(ray, 400f).OrderBy(h => h.distance).Take(4))
                    sb.AppendLine("  collider " + h.collider.name + " (" + h.collider.GetType().Name + ") at " + h.point.ToString("F2"));
                float d;
                foreach (var r in renderers.Where(r => r.bounds.IntersectRay(ray, out d) && !r.name.StartsWith("Spline_")).Take(12))
                    sb.AppendLine("  renderer bounds: " + r.name + " / parent " + (r.transform.parent ? r.transform.parent.name : "-") + " (" + r.GetType().Name + ", " + (r.sharedMaterial ? r.sharedMaterial.name : "no material") + ")");
            }
        }
        catch (Exception e) { sb.AppendLine(e.ToString()); code = 1; }
        File.WriteAllText("Logs/probe.txt", sb.ToString());
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    internal static void Shoot(Camera cam, Vector3 from, Vector3 at, float fov, string file)
    {
        cam.transform.position = from;
        cam.transform.LookAt(at);
        cam.fieldOfView = fov;
        var rt = new RenderTexture(1600, 900, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
        tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        UnityEngine.Object.DestroyImmediate(rt);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
