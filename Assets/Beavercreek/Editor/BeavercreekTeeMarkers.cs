using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tees are edited in Unity, in the GreenKeeper holder (TEMP HOLDER FOR TEES AND PINS), and written to the GKD from there.
// Per hole the holder has tee objects H##_TEE_<COLOR>_<yards>Y, pins H##_PIN_<DAY>, and shared aim points H##_AIMPOINT1
// (and H##_AIMPOINT2 on doglegs; par 3s have none and aim at the green centre). Move any of them, then run
//   Tools > Beavercreek > Tees > Write Holder Tees to GKD   (batch: BeavercreekTeeMarkers.WriteAll)
// which:
//   1. creates missing H##_AIMPOINT<n> objects from the GKD's AimPoint<n>,
//   2. backs up the GKD to Logs/gkd_backups/, then writes every tee, pin and aim point that moved (x/z changed by more
//      than 1 cm; y = course surface under it) into BeavercreekGolfClubOH.GKD, recomputes each tee's Distance (yards,
//      flat path tee -> AimPoint1 -> AimPoint2 -> GREEN_CENTER of BCGC_CONSTRUCTION_REFERENCE, the GKD's own formula)
//      and the TeeTypeTotalDistance totals; only those numbers change in the file,
//   3. redraws each AIM_<COLOR> line along tee -> aim point(s) -> green centre and renames tees to their new yardage,
//   4. places the tee markers (Place Tee Markers).
// Holder colour -> GKD tee type: see TeeTypes. Report: Logs/tee_markers.txt.
// Don't run the OPCD "Tools > GKD - Add Tees, Pins, OB, Hazards" afterwards: it rebuilds the holder with its own names.
//
// Tee markers (Tools > Beavercreek > Tees > Place Tee Markers; batch PlaceAll): DPR rectangular markers under
// TEE_MARKERS, HalfSpacing m either side of each tee object, square to and facing along the flat line from the tee to
// the hole's AimPoint1 (par 3s: green centre), standing on the course surface. A combo colour (GRAY/WHITE) gets one
// marker of each colour; tees at the same spot share one set (one colour: a pair; several: colours alternate
// left/right, extra markers ClusterGap m further out). DPR has no gray marker: GRAY uses the white marker with a copy
// of its texture whose white band is gray (Assets/Beavercreek/Models/Props/TeeMarkers/, made on first use).
// Each marker gets a convex MeshCollider from its own mesh with GSPwood. Re-running replaces TEE_MARKERS.
public static class BeavercreekTeeMarkers
{
    public const string Root = "TEE_MARKERS";
    const string Holder = "TEMP HOLDER FOR TEES AND PINS";
    const string Reference = "BCGC_CONSTRUCTION_REFERENCE";
    const string PrefabDir = "Assets/DPR Assets/Tee Markers/Prefabs/Rectangular/";
    const string GrayDir = "Assets/Beavercreek/Models/Props/TeeMarkers";
    const float HalfSpacing = 2.75f; // m from the tee object to each marker (pair 5.5 m, ~6 yd, apart)
    const float SamePosition = 0.5f; // m: tees closer than this share a set
    const float ClusterGap = 0.4f;   // m between markers of different colours on the same side of a shared spot
    const float Moved = 0.01f;       // m: x/z change that counts as moved
    static readonly Dictionary<string, string> TeeTypes = new Dictionary<string, string> {
        { "BLACK", "Black" }, { "GREEN", "Green" }, { "GRAY", "Blue" }, { "GRAY/WHITE", "Yellow" }, { "WHITE", "White" } };
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    class Tee { public string Color; public Transform T; }
    class Hole
    {
        public int Number; public Transform T;
        public List<Tee> Tees = new List<Tee>();
        public List<Transform> Aims = new List<Transform>();   // AimPoint1, AimPoint2 (in order)
        public List<Transform> Pins = new List<Transform>();
        public Vector3 GreenCentre;
        public Vector3 AimFor(Vector3 from) { return Aims.Count > 0 ? Aims[0].position : GreenCentre; }
    }

    // ---------------------------------------------------------------- menus / batch

    [MenuItem("Tools/Beavercreek/Tees/Write Holder Tees to GKD")]
    static void WriteMenu()
    {
        Debug.Log(Write());
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Beavercreek/Tees/Place Tee Markers")]
    static void PlaceMenu()
    {
        Debug.Log(Place(new StringBuilder()));
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }

    public static void WriteAll() { Batch(() => Write()); }
    public static void PlaceAll() { Batch(() => Place(new StringBuilder())); }

    static void Batch(Func<string> f)
    {
        int code = 0;
        try
        {
            var scene = EditorSceneManager.OpenScene(BeavercreekValidator.ScenePath, OpenSceneMode.Single);
            Debug.Log(f());
            if (!EditorSceneManager.SaveScene(scene)) throw new Exception("Could not save scene");
        }
        catch (Exception e) { Debug.LogException(e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    // ---------------------------------------------------------------- holder -> GKD

    static string GkdPath { get { return Path.Combine(Directory.GetParent(Application.dataPath).FullName, BeavercreekValidator.GkdFile); } }

    static string Write()
    {
        Physics.SyncTransforms();
        string text = File.ReadAllText(GkdPath);
        var gkd = JsonUtility.FromJson<GKD.Root>(text);
        var holes = ReadHolder(gkd, true);
        var rep = new StringBuilder();
        int moved = 0, distChanged = 0;
        var totals = new Dictionary<string, double>();

        foreach (var h in holes)
        {
            var gh = gkd.Holes.First(x => x.HoleNumber == h.Number);
            int start = HoleStart(text, h.Number);
            // aim points
            for (int i = 0; i < h.Aims.Count; i++)
            {
                var ge = gh.Tees.First(t => t.TeeType == "AimPoint" + (i + 1));
                if (Flat(V(ge.Position), h.Aims[i].position) > Moved)
                {
                    text = SetPosition(text, start, "\"TeeType\": \"AimPoint" + (i + 1) + "\"", h.Aims[i].position);
                    rep.AppendLine(string.Format("H{0:00} AimPoint{1} moved {2:F1} m", h.Number, i + 1, Flat(V(ge.Position), h.Aims[i].position)));
                    moved++;
                }
            }
            // tees
            foreach (var tee in h.Tees)
            {
                string type;
                if (!TeeTypes.TryGetValue(tee.Color, out type)) { rep.AppendLine(tee.T.name + ": colour " + tee.Color + " has no GKD tee type, skipped"); continue; }
                var ge = gh.Tees.First(t => t.TeeType == type);
                string key = "\"TeeType\": \"" + type + "\"";
                if (Flat(V(ge.Position), tee.T.position) > Moved)
                {
                    text = SetPosition(text, start, key, tee.T.position);
                    rep.AppendLine(string.Format("H{0:00} {1} ({2}) moved {3:F1} m", h.Number, type, tee.Color, Flat(V(ge.Position), tee.T.position)));
                    moved++;
                }
                double yards = Math.Round(Yards(h, tee.T.position), 1);
                if (Math.Abs(yards - ge.Distance) > 0.05)
                {
                    text = SetNumber(text, IndexAfter(text, start, key), "Distance", yards.ToString("0.0", Inv));
                    rep.AppendLine(string.Format("H{0:00} {1} distance {2:0.0} -> {3:0.0} yd", h.Number, type, ge.Distance, yards));
                    distChanged++;
                }
                totals[type] = (totals.ContainsKey(type) ? totals[type] : 0) + yards;
                RenameTee(tee, yards);
            }
            // pins
            foreach (var pin in h.Pins)
            {
                string day = pin.name.Substring(pin.name.LastIndexOf('_') + 1);
                day = day.Substring(0, 1) + day.Substring(1).ToLowerInvariant();
                var gp = gh.Pins.FirstOrDefault(p => p.Day == day);
                if (gp == null || Flat(V(gp.Position), pin.position) <= Moved) continue;
                text = SetPosition(text, start, "\"Day\": \"" + day + "\"", pin.position);
                rep.AppendLine(string.Format("H{0:00} pin {1} moved {2:F1} m", h.Number, day, Flat(V(gp.Position), pin.position)));
                moved++;
            }
            RedrawAimLines(h);
        }
        // course totals
        int tot = text.IndexOf("\"TeeTypeTotalDistance\"", StringComparison.Ordinal);
        foreach (var kv in totals)
        {
            var old = gkd.TeeTypeTotalDistance.FirstOrDefault(t => t.TeeType == kv.Key);
            double v = Math.Round(kv.Value, 1);
            if (old == null || Math.Abs(old.Distance - v) < 0.05) continue;
            text = SetNumber(text, IndexAfter(text, tot, "\"TeeType\": \"" + kv.Key + "\""), "Distance", v.ToString("0.0", Inv));
            rep.AppendLine(string.Format("total {0}: {1:0.0} -> {2:0.0} yd", kv.Key, old.Distance, v));
        }

        string head = string.Format("{0} positions moved, {1} distances changed", moved, distChanged);
        if (moved + distChanged > 0)
        {
            var check = JsonUtility.FromJson<GKD.Root>(text); // must still parse
            if (check == null || check.Holes == null || check.Holes.Count != gkd.Holes.Count) throw new Exception("GKD edit broke the file, nothing written");
            Directory.CreateDirectory("Logs/gkd_backups");
            string backup = "Logs/gkd_backups/" + Path.GetFileNameWithoutExtension(GkdPath) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".GKD";
            File.Copy(GkdPath, backup);
            File.WriteAllText(GkdPath, text);
            head += "; GKD written, backup " + backup;
        }
        else head += "; GKD unchanged";
        rep.Insert(0, head + "\n");
        return Place(rep);
    }

    static double Yards(Hole h, Vector3 tee)
    {
        double m = 0; Vector3 p = tee;
        foreach (var a in h.Aims) { m += Flat(p, a.position); p = a.position; }
        m += Flat(p, h.GreenCentre);
        return m / 0.9144;
    }

    static void RenameTee(Tee tee, double yards)
    {
        string n = tee.T.name;
        var m = Regex.Match(n, @"^(.*_)\d+Y$");
        string nn = (m.Success ? m.Groups[1].Value : n + "_") + Math.Round(yards).ToString(Inv) + "Y";
        if (nn != n) { Undo.RecordObject(tee.T.gameObject, "Rename tee"); tee.T.name = nn; }
    }

    // AIM_<COLOR>: tee -> aim point(s) -> green centre
    static void RedrawAimLines(Hole h)
    {
        foreach (var tee in h.Tees)
        {
            var aim = h.T.Cast<Transform>().FirstOrDefault(c => c.name == "AIM_" + tee.Color);
            var lr = aim != null ? aim.GetComponent<LineRenderer>() : null;
            if (lr == null) continue;
            var pts = new List<Vector3> { tee.T.position };
            pts.AddRange(h.Aims.Select(a => a.position));
            pts.Add(h.GreenCentre);
            Undo.RecordObject(lr, "Redraw aim line");
            lr.useWorldSpace = true;
            lr.positionCount = pts.Count;
            lr.SetPositions(pts.ToArray());
        }
    }

    // ---------------------------------------------------------------- reading the holder

    static List<Hole> ReadHolder(GKD.Root gkd, bool createAims)
    {
        var holder = GameObject.Find(Holder);
        if (holder == null) throw new Exception("No '" + Holder + "' in the open scene");
        var reference = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == Reference);
        var holes = new List<Hole>();
        foreach (Transform ht in holder.transform)
        {
            var m = Regex.Match(ht.name, @"^HOLE_(\d+)");
            if (!m.Success) continue;
            var h = new Hole { Number = int.Parse(m.Groups[1].Value), T = ht };
            string pre = string.Format("H{0:00}_", h.Number);
            foreach (Transform c in ht)
            {
                var tm = Regex.Match(c.name, @"^H\d+_TEE_(.+?)(_\d+Y)?$");
                if (tm.Success) h.Tees.Add(new Tee { Color = tm.Groups[1].Value, T = c });
                else if (c.name.StartsWith(pre + "PIN_")) h.Pins.Add(c);
            }
            // shared aim points
            var gh = gkd.Holes.FirstOrDefault(x => x.HoleNumber == h.Number);
            for (int i = 1; i <= 3; i++)
            {
                var a = ht.Find(pre + "AIMPOINT" + i);
                var ge = gh != null ? gh.Tees.FirstOrDefault(t => t.TeeType == "AimPoint" + i) : null;
                if (a == null && ge != null && createAims) a = CreateAim(ht, pre + "AIMPOINT" + i, V(ge.Position), h);
                if (a != null) h.Aims.Add(a);
            }
            // green centre: the construction reference's GREEN_CENTER, else the centre of the pins
            var gc = reference != null ? reference.transform.Cast<Transform>().Where(t => t.name.StartsWith(ht.name.Substring(0, 7)))
                .Select(t => t.Find("GREEN_CENTER")).FirstOrDefault(t => t != null) : null;
            h.GreenCentre = gc != null ? gc.position
                : h.Pins.Count > 0 ? h.Pins.Aggregate(Vector3.zero, (s, p) => s + p.position) / h.Pins.Count : ht.position;
            holes.Add(h);
        }
        return holes.OrderBy(h => h.Number).ToList();
    }

    static Transform CreateAim(Transform hole, string name, Vector3 at, Hole h)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); // holder visuals must not collide
        go.name = name;
        go.transform.SetParent(hole, false);
        go.transform.position = new Vector3(at.x, SurfaceHeight(at.x, at.z), at.z);
        go.transform.localScale = Vector3.one * 4f;
        var line = hole.Cast<Transform>().Select(c => c.GetComponent<LineRenderer>()).FirstOrDefault(l => l != null);
        if (line != null) go.GetComponent<Renderer>().sharedMaterial = line.sharedMaterial;
        Undo.RegisterCreatedObjectUndo(go, "Create aim point");
        return go.transform;
    }

    // ---------------------------------------------------------------- GKD text editing (only numbers change)

    static int HoleStart(string text, int hole)
    {
        var m = Regex.Match(text, "\"HoleNumber\":\\s*" + hole + "\\s*,");
        if (!m.Success) throw new Exception("GKD has no hole " + hole);
        return m.Index;
    }

    static int IndexAfter(string text, int from, string key)
    {
        int i = text.IndexOf(key, from, StringComparison.Ordinal);
        if (i < 0) throw new Exception("GKD: " + key + " not found");
        return i;
    }

    static string SetPosition(string text, int holeStart, string key, Vector3 p)
    {
        int i = IndexAfter(text, holeStart, key);
        float y = SurfaceHeight(p.x, p.z);
        text = SetNumber(text, i, "x", p.x.ToString("0.###", Inv));
        text = SetNumber(text, i, "y", y.ToString("0.###", Inv));
        return SetNumber(text, i, "z", p.z.ToString("0.###", Inv));
    }

    // replaces the first "name": <number> at or after index from
    static string SetNumber(string text, int from, string name, string value)
    {
        var m = new Regex("\"" + name + "\":\\s*(-?[0-9.eE+-]+)").Match(text, from);
        if (!m.Success) throw new Exception("GKD: \"" + name + "\" not found");
        var g = m.Groups[1];
        return text.Substring(0, g.Index) + value + text.Substring(g.Index + g.Length);
    }

    // ---------------------------------------------------------------- markers

    static string Place(StringBuilder rep)
    {
        var gkd = JsonUtility.FromJson<GKD.Root>(File.ReadAllText(GkdPath));
        var holes = ReadHolder(gkd, false);
        var old = GameObject.Find(Root);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(Root);
        Undo.RegisterCreatedObjectUndo(root, "Place Tee Markers");
        Physics.SyncTransforms();

        int sets = 0, markers = 0;
        foreach (var h in holes)
        {
            var groups = new List<List<Tee>>();
            foreach (var t in h.Tees)
            {
                var g = groups.FirstOrDefault(gr => Flat(gr[0].T.position, t.T.position) < SamePosition);
                if (g != null) g.Add(t); else groups.Add(new List<Tee> { t });
            }
            foreach (var g in groups)
            {
                var colours = new List<string>();
                foreach (var s in g) foreach (var c in s.Color.Split('/')) if (!colours.Contains(c)) colours.Add(c);
                var left = new List<string>(); var right = new List<string>();
                if (colours.Count == 1) { left.Add(colours[0]); right.Add(colours[0]); }
                else for (int i = 0; i < colours.Count; i++) (i % 2 == 0 ? left : right).Add(colours[i]);

                Vector3 p = g[0].T.position, a = h.AimFor(p);
                var fwd = new Vector3(a.x - p.x, 0, a.z - p.z).normalized;
                var side = new Vector3(fwd.z, 0, -fwd.x); // right, seen from the tee
                var set = new GameObject(string.Format("H{0:00}_{1}", h.Number, string.Join("+", g.Select(s => s.Color.Replace('/', '-')).ToArray())));
                set.transform.SetParent(root.transform, false);
                set.transform.position = new Vector3(p.x, SurfaceHeight(p.x, p.z), p.z);
                set.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                string missing = "";
                for (int i = 0; i < left.Count; i++)
                    if (Marker(set.transform, left[i], p - side * (HalfSpacing + i * ClusterGap), fwd, "L" + i)) markers++; else missing += " " + left[i];
                for (int i = 0; i < right.Count; i++)
                    if (Marker(set.transform, right[i], p + side * (HalfSpacing + i * ClusterGap), fwd, "R" + i)) markers++; else missing += " " + right[i];
                sets++;
                if (missing.Length > 0) rep.AppendLine(set.name + ": NO PREFAB FOR" + missing);
            }
        }
        rep.AppendLine(sets + " marker sets, " + markers + " markers placed (facing AimPoint1; par 3s the green centre)");
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/tee_markers.txt", rep.ToString());
        return "[Tees] " + rep;
    }

    static bool Marker(Transform parent, string colour, Vector3 at, Vector3 fwd, string side)
    {
        string c = colour.ToLowerInvariant();
        bool gray = c == "gray" || c == "grey";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "wooden_" + (gray ? "white" : c) + ".prefab");
        if (prefab == null) return false;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = side + "_" + colour;
        go.transform.SetParent(parent, true);
        go.transform.position = new Vector3(at.x, SurfaceHeight(at.x, at.z), at.z);
        go.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        if (gray) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = GrayMaterial(r.sharedMaterial);
        // small convex collider from the marker's own mesh, wood physics (GSPro needs a GSP material on every collider)
        var mf = go.GetComponentInChildren<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            var mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
            mc.convex = true;
            mc.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicMaterial>("Assets/Resources/Physics/GSPwood.physicMaterial");
        }
        return true;
    }

    // Copy of the DPR marker material whose texture has the white band (the only near-white pixels) turned gray.
    static Material GrayMaterial(Material src)
    {
        string matPath = GrayDir + "/rectangular_gray.mat", texPath = GrayDir + "/rectangleopcd_gray.png";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat != null) return mat;
        if (!AssetDatabase.IsValidFolder(GrayDir)) AssetDatabase.CreateFolder("Assets/Beavercreek/Models/Props", "TeeMarkers");
        var tex = new Texture2D(2, 2);
        tex.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(src.mainTexture)));
        var px = tex.GetPixels();
        for (int i = 0; i < px.Length; i++)
        {
            var c = px[i];
            if (c.r > 0.8f && c.g > 0.8f && c.b > 0.8f) px[i] = new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.52f, c.a);
        }
        tex.SetPixels(px);
        File.WriteAllBytes(texPath, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(texPath);
        mat = new Material(src);
        mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        AssetDatabase.CreateAsset(mat, matPath);
        AssetDatabase.SaveAssets();
        return mat;
    }

    // ---------------------------------------------------------------- helpers

    // Course surface height (not water) at x,z; the terrain where there is none.
    static float SurfaceHeight(float x, float z)
    {
        float best = float.NaN;
        foreach (var h in Physics.RaycastAll(new Vector3(x, 2000f, z), Vector3.down, 4000f, ~0, QueryTriggerInteraction.Ignore))
            if (h.collider is MeshCollider && h.collider.name.StartsWith("Spline_") && !h.collider.name.StartsWith("Spline_Water") && (float.IsNaN(best) || h.point.y > best))
                best = h.point.y;
        if (!float.IsNaN(best)) return best;
        var t = Terrain.activeTerrain;
        return t != null ? t.SampleHeight(new Vector3(x, 0, z)) + t.transform.position.y : 0f;
    }

    static Vector3 V(GKD.Coord c) { return new Vector3(c.x, c.y, c.z); }
    static float Flat(Vector3 a, Vector3 b) { return new Vector2(a.x - b.x, a.z - b.z).magnitude; }

    // Batch: views of the marker sets of holes 1 and 2 from behind the tee: Logs/shots/teemarkers_<set>.png.
    public static void Shots()
    {
        int code = 0;
        try
        {
            EditorSceneManager.OpenScene(BeavercreekValidator.ScenePath, OpenSceneMode.Single);
            foreach (var hn in new[] { Holder, "TEMP HOLDER FOR OOB AND HAZARDS" })
            {
                var hg = GameObject.Find(hn);
                if (hg != null) foreach (var r in hg.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            Directory.CreateDirectory("Logs/shots");
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.enabled && c.gameObject.activeInHierarchy);
            foreach (Transform s in GameObject.Find(Root).transform)
            {
                if (!s.name.StartsWith("H01_") && !s.name.StartsWith("H02_") && !s.name.StartsWith("H06_")) continue;
                var f = s.forward;
                BeavercreekOpcdSurfaceTest.Shoot(cam, s.position - f * 7f + Vector3.up * 1.8f, s.position + f * 3f, 50f, "Logs/shots/teemarkers_" + s.name + ".png");
            }
        }
        catch (Exception e) { Debug.LogException(e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
