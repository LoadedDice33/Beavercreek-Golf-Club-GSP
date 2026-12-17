using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Beavercreek > Surface Styles: plug-and-play materials for the smooth surfaces.
// A style (BeavercreekSurfaceStyle asset in Assets/Beavercreek/Styles/<name>/) maps each surface type to a
// render material and a vertex-paint channel. "Apply" restyles the open course scene in seconds (no rebuild):
// it swaps the materials on every Spline_ object and repaints the mesh vertex colours. Each style keeps its own
// material copies, so editing them in the Inspector updates the scene live and never touches the BaseProject.
// The last applied style is remembered and re-applied by the smooth surfaces rebuild.
public class BeavercreekSurfaceStylesWindow : EditorWindow
{
    public const string StylesRoot = "Assets/Beavercreek/Styles";
    const string ActivePref = "BCGC.ActiveSurfaceStyle";
    public const string DefaultStyle = StylesRoot + "/Beavercreek Photo/Beavercreek Photo.asset";
    public static readonly string[] Surfaces = { "FAIRWAY", "COLLAR", "GREEN", "TEE", "SEMIROUGH", "ROUGH", "DEEPROUGH", "OBGROUND", "BUNKER", "CARTPATH" };
    static readonly Dictionary<string, string> Plain = new Dictionary<string, string>
    {
        { "FAIRWAY", "Fairway" }, { "COLLAR", "Collar" }, { "GREEN", "Green" }, { "TEE", "Tee" }, { "SEMIROUGH", "Semi Rough" },
        { "ROUGH", "Rough" }, { "DEEPROUGH", "Deep Rough" }, { "OBGROUND", "OB Ground" }, { "BUNKER", "Bunker" }, { "CARTPATH", "Cart Path" },
    };

    BeavercreekSurfaceStyle style;
    Vector2 scroll;
    string status = "";

    [MenuItem("Tools/Beavercreek/Surface Styles")]
    static void Open() { GetWindow<BeavercreekSurfaceStylesWindow>("Surface Styles"); }

    void OnEnable()
    {
        if (style == null) style = Active();
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox("Pick a style, change any surface's material or paint channel, then Apply to restyle the open course scene. " +
            "Use Edit to open a material in the Inspector: changes to it show in the Scene view immediately. " +
            "Physics (how the ball plays) is not affected.", MessageType.Info);

        EditorGUILayout.BeginHorizontal();
        style = (BeavercreekSurfaceStyle)EditorGUILayout.ObjectField("Style", style, typeof(BeavercreekSurfaceStyle), false);
        if (GUILayout.Button("Templates", GUILayout.Width(80))) { CreateTemplates(); status = "Templates are in " + StylesRoot; }
        EditorGUILayout.EndHorizontal();

        var all = AllStyles();
        if (all.Count > 0)
        {
            EditorGUILayout.BeginHorizontal();
            foreach (var s in all)
                if (GUILayout.Toggle(s == style, s.name, "Button")) style = s;
            EditorGUILayout.EndHorizontal();
        }
        if (style == null) { EditorGUILayout.HelpBox("No style selected. Press Templates to create the starter styles.", MessageType.None); return; }

        style.notes = EditorGUILayout.TextField("Notes", style.notes);
        scroll = EditorGUILayout.BeginScrollView(scroll);
        foreach (var name in Surfaces)
        {
            var e = style.Find(name);
            if (e == null) { e = new BeavercreekSurfaceStyle.Entry { surface = name, channel = BeavercreekSurfaceStyle.Channel.Unpainted }; style.entries.Add(e); }
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(Plain[name], GUILayout.Width(80));
            EditorGUI.BeginChangeCheck();
            e.material = (Material)EditorGUILayout.ObjectField(e.material, typeof(Material), false);
            e.channel = (BeavercreekSurfaceStyle.Channel)EditorGUILayout.EnumPopup(e.channel, GUILayout.Width(85));
            if (EditorGUI.EndChangeCheck()) EditorUtility.SetDirty(style);
            GUI.enabled = e.material != null;
            if (GUILayout.Button("Edit", GUILayout.Width(40))) { Selection.activeObject = e.material; EditorGUIUtility.PingObject(e.material); }
            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Apply to open scene", GUILayout.Height(28)))
        {
            AssetDatabase.SaveAssets();
            int n = Apply(style);
            status = n > 0 ? "Applied '" + style.name + "' to " + n + " surface objects." : "No smooth surfaces (COURSE_SURFACES_SMOOTH) in the open scene.";
        }
        if (GUILayout.Button("Duplicate…", GUILayout.Height(28), GUILayout.Width(90)))
        {
            var copy = Duplicate(style, style.name + " copy");
            if (copy != null) { style = copy; status = "Created " + copy.name + ": rename its folder in " + StylesRoot + " if you like."; }
        }
        EditorGUILayout.EndHorizontal();
        if (status.Length > 0) EditorGUILayout.HelpBox(status, MessageType.None);
    }

    // ------------------------------------------------------------------ apply

    // The last applied style, or DefaultStyle when none was applied on this machine (or it no longer exists).
    public static BeavercreekSurfaceStyle Active()
    {
        var path = EditorPrefs.GetString(ActivePref, "");
        var s = path.Length > 0 ? AssetDatabase.LoadAssetAtPath<BeavercreekSurfaceStyle>(path) : null;
        if (s == null) s = AssetDatabase.LoadAssetAtPath<BeavercreekSurfaceStyle>(DefaultStyle);
        return s;
    }

    // Restyles every Spline_ object under COURSE_SURFACES_SMOOTH in the open scenes. Returns objects changed.
    public static int Apply(BeavercreekSurfaceStyle style, bool remember = true)
    {
        if (style == null) { Debug.LogWarning("[Styles] no style"); return 0; }
        var root = FindRoot();
        if (root == null) { Debug.LogWarning("[Styles] COURSE_SURFACES_SMOOTH not found in the open scenes"); return 0; }
        int n = 0;
        var painted = new HashSet<Mesh>();
        int skipNoEntry = 0, skipNoMat = 0, skipDisabled = 0, total = 0;
        foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
        {
            total++;
            string surface = SurfaceOf(mr.name);
            var e = surface == null ? null : style.Find(surface);
            if (e == null) { skipNoEntry++; continue; }
            if (e.material == null) { skipNoMat++; continue; }
            if (!mr.enabled) { skipDisabled++; continue; }
            var mats = mr.sharedMaterials;
            mats[0] = e.material; // submesh 1 (bunker lip soil) keeps its own material
            mr.sharedMaterials = mats;
            var mesh = mr.GetComponent<MeshFilter>().sharedMesh;
            if (mesh != null && painted.Add(mesh))
            {
                var c = BeavercreekSurfaceStyle.Paint(e.channel);
                var cols = new Color[mesh.vertexCount];
                for (int i = 0; i < cols.Length; i++) cols[i] = c;
                mesh.colors = cols;
                EditorUtility.SetDirty(mesh);
            }
            n++;
        }
        Debug.Log("[Styles] apply " + style.name + ": renderers=" + total + " changed=" + n + " noEntry=" + skipNoEntry + " noMaterial=" + skipNoMat + " disabled=" + skipDisabled);
        if (remember) EditorPrefs.SetString(ActivePref, AssetDatabase.GetAssetPath(style));
        EditorSceneManager.MarkSceneDirty(root.scene);
        return n;
    }

    static GameObject FindRoot()
    {
        for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
        {
            var sc = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
            if (!sc.isLoaded) continue;
            foreach (var go in sc.GetRootGameObjects())
            {
                if (go.name == "COURSE_SURFACES_SMOOTH") return go;
                var t = go.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "COURSE_SURFACES_SMOOTH");
                if (t != null) return t.gameObject;
            }
        }
        return null;
    }

    static string SurfaceOf(string objectName)
    {
        // Spline_<SURFACE>_<cx>_<cz>
        if (!objectName.StartsWith("Spline_")) return null;
        var parts = objectName.Split('_');
        return parts.Length >= 4 ? parts[1] : null;
    }

    static List<BeavercreekSurfaceStyle> AllStyles()
    {
        return AssetDatabase.FindAssets("t:BeavercreekSurfaceStyle", new[] { StylesRoot })
            .Select(g => AssetDatabase.LoadAssetAtPath<BeavercreekSurfaceStyle>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(s => s != null).OrderBy(s => s.name).ToList();
    }

    // ------------------------------------------------------------------ templates

    static string Folder(string name)
    {
        BeavercreekOpcdSurfaceTest.EnsureFolder(StylesRoot);
        BeavercreekOpcdSurfaceTest.EnsureFolder(StylesRoot + "/" + name);
        return StylesRoot + "/" + name;
    }

    static Material Copy(Material src, string folder, string name)
    {
        if (src == null) { Debug.LogWarning("[Styles] theme has no material for " + name); return null; }
        var m = new Material(src) { name = name };
        AssetDatabase.CreateAsset(m, folder + "/" + name + ".mat");
        return m;
    }

    // Starter styles: OPCD Default and Lush themes (each surface gets its own material copy, so they can be tuned
    // separately), and "Default - Bright Greens", which lifts the greens and darkens the rough for contrast.
    [MenuItem("Tools/Beavercreek/Experiments/Create Surface Style Templates")]
    public static void CreateTemplates()
    {
        foreach (var t in new[] { new[] { "Default", "v4_default" }, new[] { "Lush", "v4_lush" } })
            if (!File.Exists(StylesRoot + "/" + t[0] + "/" + t[0] + ".asset")) FromTheme(t[0], t[1]);
        var bright = "Default - Bright Greens";
        if (!File.Exists(StylesRoot + "/" + bright + "/" + bright + ".asset"))
        {
            var s = Duplicate(AssetDatabase.LoadAssetAtPath<BeavercreekSurfaceStyle>(StylesRoot + "/Default/Default.asset"), bright);
            s.notes = "Default theme; greens lighter and more yellow-green, collar a touch lighter than fairway, rough darker.";
            var green = s.Find("GREEN").material;
            green.SetColor("_RedOverallColor", new Color(1.07f, 1.13f, 0.97f, 0f));
            var collar = s.Find("COLLAR").material;
            collar.SetColor("_BlackOverallColor", new Color(1.03f, 1.05f, 1f, 0f));
            foreach (var k in new[] { "ROUGH", "DEEPROUGH", "OBGROUND" })
            {
                var m = s.Find(k).material;
                var c = m.GetColor("_BlackOverallColor");
                m.SetColor("_BlackOverallColor", new Color(c.r * 0.94f, c.g * 0.94f, c.b * 0.94f, c.a));
            }
            EditorUtility.SetDirty(s);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[Styles] templates ready in " + StylesRoot);
    }

    static BeavercreekSurfaceStyle FromTheme(string name, string themeName)
    {
        string folder = Folder(name);
        var theme = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Resources/OPCDThemes/" + themeName + ".asset"));
        Func<string, Material> field = f => theme.FindProperty(f).objectReferenceValue as Material;
        var s = CreateInstance<BeavercreekSurfaceStyle>();
        s.notes = "OPCD " + themeName + " theme.";
        Action<string, Material, BeavercreekSurfaceStyle.Channel> add = (k, m, ch) => s.entries.Add(new BeavercreekSurfaceStyle.Entry { surface = k, material = m, channel = ch });
        var R = BeavercreekSurfaceStyle.Channel.Red; var G = BeavercreekSurfaceStyle.Channel.Green; var U = BeavercreekSurfaceStyle.Channel.Unpainted;
        add("FAIRWAY", Copy(field("fairwayMat"), folder, "Fairway"), G);
        add("COLLAR", Copy(field("fairwayMat"), folder, "Collar"), U);
        add("GREEN", Copy(field("greenMat"), folder, "Green"), R);      // the Green channel of the green material is khaki
        add("TEE", Copy(field("teeMat"), folder, "Tee"), U);
        add("SEMIROUGH", Copy(field("semiRoughMat"), folder, "Semi Rough"), R); // unpainted has a dirt detail
        // OPCD rough materials are bare soil for Stix 3D grass (not installed): grass stand-ins from the semi rough material.
        foreach (var spec in new[] { new object[] { "ROUGH", "Rough", 0.66f }, new object[] { "DEEPROUGH", "Deep Rough", 0.6f }, new object[] { "OBGROUND", "OB Ground", 0.6f } })
        {
            var m = Copy(field("semiRoughMat"), folder, (string)spec[1]);
            float shade = (float)spec[2];
            m.SetFloat("_BlackBaseTiling", 50f);
            m.SetFloat("_BlackDetailIndex", 6f);
            m.SetFloat("_BlackDetailOpacity", 0.3f);
            m.SetColor("_BlackOverallColor", new Color(shade, shade * 1.05f, shade * 0.85f, 0f));
            add((string)spec[0], m, U);
        }
        add("BUNKER", Copy(field("bunkerMat"), folder, "Bunker"), U);
        var concrete = Copy(field("concreteMat"), folder, "Cart Path");
        concrete.SetColor("_RedBaseColorTint", new Color(0.8f, 0.792f, 0.76f, 0));
        concrete.SetColor("_RedOverallColor", Color.white);
        concrete.SetFloat("_RedDetailOpacity", 0.3f);
        add("CARTPATH", concrete, R);
        AssetDatabase.CreateAsset(s, folder + "/" + name + ".asset");
        return s;
    }

    // Copies a style and all its materials into a new folder.
    public static BeavercreekSurfaceStyle Duplicate(BeavercreekSurfaceStyle src, string name)
    {
        if (src == null) return null;
        string folder = AssetDatabase.GenerateUniqueAssetPath(StylesRoot + "/" + name);
        name = Path.GetFileName(folder);
        Folder(name);
        var s = CreateInstance<BeavercreekSurfaceStyle>();
        s.notes = src.notes;
        var copies = new Dictionary<Material, Material>();
        foreach (var e in src.entries)
        {
            Material m = null;
            if (e.material != null && !copies.TryGetValue(e.material, out m)) { m = Copy(e.material, folder, e.material.name); copies[e.material] = m; }
            s.entries.Add(new BeavercreekSurfaceStyle.Entry { surface = e.surface, material = m, channel = e.channel });
        }
        AssetDatabase.CreateAsset(s, folder + "/" + name + ".asset");
        AssetDatabase.SaveAssets();
        return s;
    }

    // ------------------------------------------------------------------ photo calibration (batch)

    // Targets from five photos of the course. Absolute fairway colour from the hole 3 photo (sunny, late summer);
    // the other surfaces as ratios to the fairway averaged across photos (cancels time of day, season and exposure):
    // green ~1.35x the fairway and paler, rough ~0.95x, tees ~1.2x, sand warm cream. PhotoExposure keeps the grass at
    // a render exposure comparable to the rest of the scene.
    static readonly Color PhotoFairway = new Color32(104, 117, 31, 255);
    static readonly Dictionary<string, Color> PhotoColour = new Dictionary<string, Color>
    {
        { "FAIRWAY", PhotoFairway },
        { "GREEN", new Color(PhotoFairway.r * 1.40f, PhotoFairway.g * 1.31f, PhotoFairway.b * 2.0f) },
        { "ROUGH", new Color(PhotoFairway.r * 0.94f, PhotoFairway.g * 0.95f, PhotoFairway.b * 0.9f) },
        { "BUNKER", new Color32(220, 196, 149, 255) },
    };
    const float PhotoExposure = 0.75f;
    const float TeeLift = 1.18f;            // tees: fairway correction x this (photos: tees ~1.2x the fairway)
    const float FairwayStripes = 0.28f;     // fairway mowline opacity (OPCD default 0.12; stripes are strong in the photos)
    static readonly Dictionary<string, string> ColourProp = new Dictionary<string, string>
    {
        { "FAIRWAY", "_GreenOverallColor" }, { "GREEN", "_RedOverallColor" }, { "ROUGH", "_BlackOverallColor" }, { "DEEPROUGH", "_BlackOverallColor" },
        { "OBGROUND", "_BlackOverallColor" }, { "COLLAR", "_BlackOverallColor" }, { "TEE", "_BlackOverallColor" }, { "SEMIROUGH", "_RedOverallColor" }, { "BUNKER", "_BlackOverallColor" },
    };

    // Creates (or updates) the "Beavercreek Photo" style: renders the hole 1 approach, measures green / fairway /
    // rough in fixed screen regions and scales each material's overall colour toward the photo, for a few rounds.
    // Collar and tee follow the fairway's correction, semi rough the mean of fairway and rough, deep rough / OB the rough's.
    public static void CalibrateToPhoto()
    {
        int code = 0;
        try
        {
            CreateTemplates();
            // Open the scene first: opening a scene in batch mode unloads assets loaded before it.
            EditorSceneManager.OpenScene(BeavercreekSmoothSurfaces.Scene, OpenSceneMode.Single);
            const string name = "Beavercreek Photo";
            AssetDatabase.DeleteAsset(StylesRoot + "/" + name); // always start from the plain OPCD Default theme
            var style = FromTheme(name, "v4_default");
            style.notes = "OPCD Default theme calibrated to a photo of hole 3 (green / fairway / rough colours).";
            foreach (var h in new[] { "TEMP HOLDER FOR TEES AND PINS", "TEMP HOLDER FOR OOB AND HAZARDS" })
            {
                var g = GameObject.Find(h);
                if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.enabled && c.gameObject.activeInHierarchy);
            var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
            var tee = all.Where(t => t.name.StartsWith("H01_TEE_")).OrderBy(t => t.name).Last();
            var pin = all.Where(t => t.name.StartsWith("H01_PIN_")).OrderBy(t => t.name).First();
            Vector3 dir = pin.position - tee.position; dir.y = 0; dir.Normalize();
            // screen regions (x0, y0, x1, y1 from the top-left of the 1600x900 shot) for the hole 1 approach view
            var regions = new Dictionary<string, RectInt>
            {
                { "GREEN", new RectInt(760, 440, 200, 30) }, { "FAIRWAY", new RectInt(600, 650, 400, 150) }, { "ROUGH", new RectInt(1350, 600, 200, 80) }, { "BUNKER", new RectInt(1100, 500, 150, 60) },
            };
            string file = "Logs/shots/calibrate_h1_approach.png";
            for (int round = 0; round <= 6; round++)
            {
                Apply(style, false);
                BeavercreekOpcdSurfaceTest.Shoot(cam, pin.position - dir * 60f + Vector3.up * 6f, pin.position, 45f, file);
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(file));
                var gain = new Dictionary<string, Vector3>();
                var report = new List<string>();
                foreach (var kv in regions)
                {
                    var rc = kv.Value; Color sum = Color.clear; int n = 0;
                    for (int x = rc.x; x < rc.x + rc.width; x += 3)
                        for (int y = rc.y; y < rc.y + rc.height; y += 3) { sum += tex.GetPixel(x, tex.height - 1 - y); n++; }
                    Color now = sum / n, want = PhotoColour[kv.Key] * PhotoExposure;
                    report.Add(kv.Key + " now " + Rgb(now) + " want " + Rgb(want));
                    // damped multiplicative correction per colour channel
                    Func<float, float, float> f = (w, c) => Mathf.Pow(Mathf.Clamp(w / Mathf.Max(c, 0.01f), 0.5f, 2f), 0.8f);
                    gain[kv.Key] = new Vector3(f(want.r, now.r), f(want.g, now.g), f(want.b, now.b));
                }
                Debug.Log("[Calibrate] round " + round + ": " + string.Join("; ", report.ToArray()));
                if (round == 6) break;
                var fw = gain["FAIRWAY"]; var rgh = gain["ROUGH"];
                var follow = new Dictionary<string, Vector3>
                {
                    { "GREEN", gain["GREEN"] }, { "FAIRWAY", fw }, { "COLLAR", fw }, { "TEE", fw }, { "BUNKER", gain["BUNKER"] }, { "ROUGH", rgh },
                    { "DEEPROUGH", rgh }, { "OBGROUND", rgh }, { "SEMIROUGH", (fw + rgh) * 0.5f },
                };
                foreach (var kv in follow)
                {
                    var m = style.Find(kv.Key).material; string prop = ColourProp[kv.Key];
                    var c = m.GetColor(prop);
                    m.SetColor(prop, new Color(Mathf.Clamp(c.r * kv.Value.x, 0f, 2f), Mathf.Clamp(c.g * kv.Value.y, 0f, 2f), Mathf.Clamp(c.b * kv.Value.z, 0f, 2f), c.a));
                    EditorUtility.SetDirty(m);
                }
            }
            // tees lighter than the fairway; stronger fairway stripes
            var teeM = style.Find("TEE").material; var tc = teeM.GetColor("_BlackOverallColor");
            teeM.SetColor("_BlackOverallColor", new Color(tc.r * TeeLift, tc.g * TeeLift, tc.b, tc.a));
            style.Find("FAIRWAY").material.SetFloat("_GreenMowlineOpacity", FairwayStripes);
            AssetDatabase.SaveAssets();
            foreach (var k in ColourProp.Keys) Debug.Log("[Calibrate] " + k + " " + ColourProp[k] + " = " + style.Find(k).material.GetColor(ColourProp[k]));
        }
        catch (Exception e) { Debug.LogError("[Calibrate] " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static string Rgb(Color c) { return "(" + (int)(c.r * 255) + "," + (int)(c.g * 255) + "," + (int)(c.b * 255) + ")"; }

    // ------------------------------------------------------------------ comparison shots (batch)

    // Batch: opens the course scene, applies the active style (DefaultStyle if none) and saves scene and meshes.
    public static void ApplyActiveAndSave()
    {
        int code = 0;
        try
        {
            var scene = EditorSceneManager.OpenScene(BeavercreekSmoothSurfaces.Scene, OpenSceneMode.Single);
            var style = Active();
            string styleName = style.name;
            int n = Apply(style);
            if (n == 0) throw new Exception("no objects restyled");
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Styles] saved " + scene.path + " with style " + styleName + " (" + n + " objects)");
        }
        catch (Exception e) { Debug.LogException(e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    // Renders the same views of holes 1 and 7 for every style: Logs/shots/style_<name>_h<hole>_<view>.png.
    // Restyling here is in memory only; the scene and meshes are not saved.
    public static void StyleShots()
    {
        int code = 0;
        try
        {
            CreateTemplates();
            Directory.CreateDirectory("Logs/shots");
            EditorSceneManager.OpenScene(BeavercreekSmoothSurfaces.Scene, OpenSceneMode.Single);
            foreach (var h in new[] { "TEMP HOLDER FOR TEES AND PINS", "TEMP HOLDER FOR OOB AND HAZARDS" })
            {
                var g = GameObject.Find(h);
                if (g != null) foreach (var r in g.GetComponentsInChildren<Renderer>()) r.enabled = false;
            }
            var cam = UnityEngine.Object.FindObjectsOfType<Camera>().First(c => c.enabled && c.gameObject.activeInHierarchy);
            var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
            foreach (var s in AllStyles())
            {
                Apply(s, false);
                string tag = s.name.Replace(" ", "");
                foreach (int hole in new[] { 1, 7 })
                {
                    string hh = hole.ToString("00");
                    var tee = all.Where(t => t.name.StartsWith("H" + hh + "_TEE_")).OrderBy(t => t.name).LastOrDefault();
                    var pin = all.Where(t => t.name.StartsWith("H" + hh + "_PIN_")).OrderBy(t => t.name).FirstOrDefault();
                    if (tee == null || pin == null) continue;
                    Vector3 dir = pin.position - tee.position; dir.y = 0; dir.Normalize();
                    BeavercreekOpcdSurfaceTest.Shoot(cam, pin.position - dir * 60f + Vector3.up * 6f, pin.position, 45f, "Logs/shots/style_" + tag + "_h" + hole + "_approach.png");
                    BeavercreekOpcdSurfaceTest.Shoot(cam, tee.position + Vector3.up * 1.7f + dir * 4f, pin.position, 55f, "Logs/shots/style_" + tag + "_h" + hole + "_tee.png");
                }
                Debug.Log("[Styles] shots for " + s.name);
            }
        }
        catch (Exception e) { Debug.LogError("[Styles] " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
