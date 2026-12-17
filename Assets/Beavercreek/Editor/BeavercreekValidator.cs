using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Checks the course scene against the rules GSPro's Build Course tool enforces, plus physics checks
// that raycast the real colliders. Report: Logs/validation.txt. Throws (exit code 1 in batch mode) on failure.
//   Unity.exe -batchmode -projectPath . -executeMethod BeavercreekValidator.Validate -logFile Logs/validate.log
public static class BeavercreekValidator
{
    public const string ScenePath = "Assets/Beavercreek/Scenes/Beavercreek Golf Club.unity";
    public const string GkdFile = "BeavercreekGolfClubOH.GKD"; // project root, next to Assets/
    const int ExpectedTees = 90, ExpectedPins = 72;      // 18 holes x 5 tee sets, 18 x 4 pins

    static readonly string[] Gsp =
    {
        "GSPrough", "GSPsemirough", "GSPfairway", "GSPtee", "GSPgreen", "GSPsand", "GSPconcrete",
        "GSPwater", "GSPdeeprough", "GSPwood", "GSPstone", "GSPleaves", "GSPpinestraw", "GSPtimber"
    };

    [MenuItem("Tools/Beavercreek/Validate Course Scene")]
    public static void Validate()
    {
        string scenePath = Environment.GetEnvironmentVariable("BCGC_SCENE"); // optional: validate another scene
        if (string.IsNullOrEmpty(scenePath)) scenePath = ScenePath;
        EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var errors = new List<string>();
        var info = new StringBuilder();

        var terrains = UnityEngine.Object.FindObjectsOfType<Terrain>();
        if (terrains.Length != 1) errors.Add("Expected exactly one terrain; found " + terrains.Length);

        // Playable surfaces: Spline_ meshes with a MeshCollider and a GSP physics material; bare parents.
        var splines = UnityEngine.Object.FindObjectsOfType<MeshFilter>().Where(m => m.name.Contains("Spline_")).ToArray();
        var trisByMat = new Dictionary<string, int>();
        foreach (var mf in splines)
        {
            var mc = mf.GetComponent<MeshCollider>();
            if (mf.sharedMesh == null) errors.Add(mf.name + " has a missing mesh");
            if (mc == null) { errors.Add(mf.name + " has no MeshCollider"); continue; }
            if (mc.sharedMaterial == null) { errors.Add(mf.name + " has no GSPro physics material"); continue; }
            string mat = mc.sharedMaterial.name;
            if (!Gsp.Contains(mat)) errors.Add(mf.name + " has non-GSP physics material " + mat);
            int tris = mf.sharedMesh != null ? mf.sharedMesh.triangles.Length / 3 : 0;
            trisByMat[mat] = (trisByMat.ContainsKey(mat) ? trisByMat[mat] : 0) + tris;
            var parent = mf.transform.parent;
            if (parent != null && parent.GetComponents<Component>().Length > 1) errors.Add("Spline parent " + parent.name + " has extra components");
        }
        foreach (var need in new[] { "GSPgreen", "GSPfairway", "GSPtee", "GSPsand", "GSPwater", "GSPrough", "GSPconcrete" })
            if (!trisByMat.ContainsKey(need)) errors.Add("No surface with " + need);
        info.AppendLine("spline objects=" + splines.Length + "; triangles by material: " +
                        string.Join(", ", trisByMat.Select(kv => kv.Key + "=" + kv.Value).ToArray()));

        // Every non-terrain collider needs a physics material.
        int missing = 0;
        foreach (var c in UnityEngine.Object.FindObjectsOfType<Collider>())
            if (!(c is TerrainCollider) && !(c is CharacterController) && c.sharedMaterial == null)
            {
                missing++;
                if (missing <= 5) errors.Add("Collider without physics material: " + c.name);
            }
        info.AppendLine("colliders without physics material=" + missing);

        // Required OPCD scene objects, one camera, one sun.
        foreach (string name in new[] { "Main Camera", "Directional Light", "SceneWindZone", "ArboreumWindActivator", "PostProcessingVolume", "DeferredRendering", "CourseOverrides" })
            if (GameObject.Find(name) == null) errors.Add("Missing required OPCD scene object " + name);
        var cams = UnityEngine.Object.FindObjectsOfType<Camera>().Where(c => c.enabled && c.gameObject.activeInHierarchy).ToArray();
        if (cams.Length != 1) errors.Add("Expected only the OPCD Main Camera to be active; found " + string.Join(",", cams.Select(c => c.name).ToArray()));
        var suns = UnityEngine.Object.FindObjectsOfType<Light>().Where(l => l.type == LightType.Directional && l.enabled && l.gameObject.activeInHierarchy).ToArray();
        if (suns.Length != 1) errors.Add("Expected one active directional light; found " + suns.Length);

        // Tee/pin markers (from Tools > GKD - Add Tees, Pins, OB, Hazards) must sit on the right surface.
        if (GameObject.Find("TEMP HOLDER FOR TEES AND PINS") == null) errors.Add("Missing GreenKeeper marker holder (run Tools > GKD - Add Tees, Pins, OB, Hazards)");
        var all = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid()).ToArray();
        var tees = all.Where(t => t.name.StartsWith("H") && t.name.Contains("_TEE_")).ToArray();
        var pins = all.Where(t => t.name.StartsWith("H") && t.name.Contains("_PIN_")).ToArray();
        if (tees.Length != ExpectedTees) errors.Add("Expected " + ExpectedTees + " tee markers; found " + tees.Length);
        if (pins.Length != ExpectedPins) errors.Add("Expected " + ExpectedPins + " pin markers; found " + pins.Length);

        Physics.SyncTransforms();
        int teeBad = CountOffSurface(tees, "GSPtee", info);
        int pinBad = CountOffSurface(pins, "GSPgreen", info);
        if (teeBad > 0) errors.Add(teeBad + " tee markers are not above a GSPtee collider");
        if (pinBad > 0) errors.Add(pinBad + " pin markers are not above a GSPgreen collider");
        info.AppendLine("tees on GSPtee: " + (tees.Length - teeBad) + "/" + tees.Length + "; pins on GSPgreen: " + (pins.Length - pinBad) + "/" + pins.Length);

        // Coverage: a 4 m grid inside the GKD out-of-bounds ring must always hit a course collider.
        string gkdPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, GkdFile);
        if (File.Exists(gkdPath))
        {
            var root = JsonUtility.FromJson<GKD.Root>(File.ReadAllText(gkdPath));
            var ring = root.pOOB.coords.Select(c => new Vector2(c.x, c.z)).ToArray();
            float x0 = ring.Min(v => v.x), x1 = ring.Max(v => v.x), z0 = ring.Min(v => v.y), z1 = ring.Max(v => v.y);
            int n = 0, miss = 0;
            var surf = new Dictionary<string, int>();
            for (float z = z0; z <= z1; z += 4f)
                for (float x = x0; x <= x1; x += 4f)
                {
                    if (!Inside(ring, x, z)) continue;
                    n++;
                    var h = DownToSpline(new Vector3(x, 400, z));
                    if (!h.HasValue)
                    {
                        miss++;
                        if (miss <= 10) info.AppendLine("no course collider at " + x.ToString("F1") + "," + z.ToString("F1"));
                        continue;
                    }
                    string m = h.Value.collider.sharedMaterial ? h.Value.collider.sharedMaterial.name : "none";
                    surf[m] = (surf.ContainsKey(m) ? surf[m] : 0) + 1;
                }
            info.AppendLine("coverage probes inside OB ring=" + n + " misses=" + miss + "; first hit by material: " +
                            string.Join(", ", surf.Select(kv => kv.Key + "=" + kv.Value).ToArray()));
            if (miss > 0) errors.Add(miss + " of " + n + " probe points inside the OB ring have no course collider");
            info.AppendLine("GKD: holes=" + root.Holes.Count + " hazards=" + root.Hazards.Count + " OB points=" + root.pOOB.pointCount);
        }
        else errors.Add("GKD file missing: " + gkdPath);

        Directory.CreateDirectory("Logs");
        info.Insert(0, "scene: " + scenePath + "\n");
        File.WriteAllText("Logs/validation.txt", info +(errors.Count > 0 ? "ERRORS:\n" + string.Join("\n", errors.ToArray()) : "ALL CHECKS PASSED") + "\n");
        if (errors.Count > 0)
        {
            Debug.LogError("Course validation failed:\n" + string.Join("\n", errors.ToArray()));
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }
        Debug.Log("Course validation passed: " + info.ToString().Replace("\n", " | "));
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    static RaycastHit? DownToSpline(Vector3 p)
    {
        var hits = Physics.RaycastAll(new Vector3(p.x, p.y + 60, p.z), Vector3.down, 400f, ~0, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance);
        foreach (var h in hits)
            if (h.collider is MeshCollider && h.collider.name.Contains("Spline_")) return h;
        return null;
    }

    static int CountOffSurface(Transform[] markers, string material, StringBuilder info)
    {
        int bad = 0;
        foreach (var t in markers)
        {
            var h = DownToSpline(t.position);
            string m = h.HasValue && h.Value.collider.sharedMaterial ? h.Value.collider.sharedMaterial.name : "none";
            if (m == material) continue;
            bad++;
            info.AppendLine(t.name + " not on " + material + " -> " + m);
        }
        return bad;
    }

    static bool Inside(Vector2[] p, float x, float z)
    {
        bool c = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if (((p[i].y > z) != (p[j].y > z)) && (x < (p[j].x - p[i].x) * (z - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
        return c;
    }
}
