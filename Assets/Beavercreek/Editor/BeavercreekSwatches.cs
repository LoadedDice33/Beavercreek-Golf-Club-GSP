using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Renders a swatch sheet of OPCD MAHS materials: one row per material, one column per vertex-paint channel
// (Red, Green, Blue, Black/unpainted). Used to pick materials/channels, since the texture-array indices in the
// materials have no names. Output: Logs/shots/swatches_<name>.png. Does not touch any scene on disk.
//   Unity.exe -batchmode -projectPath . -executeMethod BeavercreekSwatches.Concrete -logFile Logs/swatches.log
public static class BeavercreekSwatches
{
    public static void Sand()
    {
        Render("sand", new[] { "Assets/Resources/Materials/Theme - Default/OPCD MAHS Sand Raked Dirt Lip default.mat" });
    }

    public static void Concrete()
    {
        Render("concrete", new[]
        {
            "Assets/Resources/Materials/Theme - Default/OPCD MAHS Concrete - Asphalt default.mat",
            "Assets/Resources/Materials/Theme - Lush/OPCD MAHS Concrete - Asphalt lush.mat",
            "Assets/Resources/Materials/Theme - Satellite/OPCD MAHS Concrete - Asphalt_Sat.mat",
            "Assets/Resources/OPCD MAHS Resources/ExtraMaterials/OPCD MAHS Concrete - Gravel.mat",
            "Assets/Resources/OPCD MAHS Resources/ExtraMaterials/OPCD MAHS Concrete - Small Rocks.mat",
        });
    }

    // Concrete candidates: the Default theme concrete's Red channel with lighter base tints.
    public static void ConcreteTints()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/Theme - Default/OPCD MAHS Concrete - Asphalt default.mat");
        var tints = new[] { 0.6f, 0.75f, 0.9f, 1.05f };
        var mats = new Material[tints.Length];
        for (int i = 0; i < tints.Length; i++)
        {
            mats[i] = new Material(src) { name = "tint " + tints[i], hideFlags = HideFlags.DontUnloadUnusedAsset };
            float t = tints[i];
            mats[i].SetColor("_RedBaseColorTint", new Color(t, t * 0.99f, t * 0.95f, 0));
            mats[i].SetColor("_GreenBaseColorTint", new Color(t, t * 0.99f, t * 0.95f, 0));
        }
        RenderMats("concrete_tints", mats, false);
    }

    // Bunker-lip soil candidates (Standard shader, UV mapped), 4 per row in list order.
    public static readonly string[] SoilTextures =
    {
        "Dry_ground_diffuse.tga", "Ground01.tga", "Ground02.psd", "GroundCracked01.png",
        "ground1_Diffuse.tga", "ground2_Diffuse.tga", "ground3_Diffuse.tga", "ground4_Diffuse.tga",
        "ground5_Diffuse.tga", "ground6_Diffuse.tga", "ground7_Diffuse.tga", "ground8_Diffuse.tga",
        "ground9_Diffuse.tga", "ground10_Diffuse.tga", "ground11_Diffuse.tga", "ground12_Diffuse.tga",
        "ground13_Diffuse.tga", "ground14_Diffuse.tga", "ground15_Diffuse.tga", "ground16_Diffuse.tga",
    };
    public static void Soils()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var mats = new Material[SoilTextures.Length];
        for (int i = 0; i < mats.Length; i++)
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/GroundTextures/" + SoilTextures[i]);
            if (tex == null) Debug.LogError("[Swatch] missing " + SoilTextures[i]);
            mats[i] = new Material(Shader.Find("Standard")) { name = SoilTextures[i], hideFlags = HideFlags.DontUnloadUnusedAsset, mainTexture = tex };
            mats[i].SetFloat("_Glossiness", 0.1f);
        }
        RenderMats("soils", mats, false, true);
    }

    // Grass options: rows = theme x surface material (fairway, green, tee, semi rough), columns = paint channel.
    public static void Grass()
    {
        var list = new List<Material>();
        foreach (var theme in new[] { "v4_default", "v4_lush" })
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Resources/OPCDThemes/" + theme + ".asset"));
            foreach (var field in new[] { "fairwayMat", "greenMat", "teeMat", "semiRoughMat" })
            {
                var m = so.FindProperty(field).objectReferenceValue as Material;
                Debug.Log("[Swatch] row " + list.Count + ": " + theme + " " + field + " = " + (m != null ? m.name : "null"));
                list.Add(m);
            }
        }
        RenderMats("grass", list.ToArray());
    }

    static void Render(string name, string[] paths)
    {
        var mats = new Material[paths.Length];
        for (int i = 0; i < paths.Length; i++) { mats[i] = AssetDatabase.LoadAssetAtPath<Material>(paths[i]); if (mats[i] == null) Debug.LogError("[Swatch] missing " + paths[i]); }
        RenderMats(name, mats);
    }

    static void RenderMats(string name, Material[] materials, bool newScene = true, bool grid = false)
    {
        int code = 0;
        try
        {
            if (newScene) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(50, -30, 0);
            RenderSettings.ambientLight = new Color(0.45f, 0.47f, 0.5f);
            var cols = new[] { new Color(1, 0, 0, 1), new Color(0, 1, 0, 1), new Color(0, 0, 1, 1), new Color(0, 0, 0, 1) };
            const float size = 6f, gap = 1.5f;
            int rows = grid ? (materials.Length + 3) / 4 : materials.Length;
            for (int r = 0; r < materials.Length; r++)
            {
                var mat = materials[r];
                if (mat == null) continue;
                if (grid)
                {
                    var g = new GameObject(mat.name);
                    g.AddComponent<MeshFilter>().sharedMesh = Plane((r % 4) * (size + gap), -(r / 4) * (size + gap), size, Color.white);
                    g.AddComponent<MeshRenderer>().sharedMaterial = mat;
                    continue;
                }
                for (int c = 0; c < cols.Length; c++)
                {
                    var go = new GameObject(mat.name + " " + c);
                    go.AddComponent<MeshFilter>().sharedMesh = Plane(c * (size + gap), -r * (size + gap), size, cols[c]);
                    go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                }
            }
            float w = 4 * size + 3 * gap, h = rows * size + (rows - 1) * gap;
            var cam = new GameObject("Cam").AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = h * 0.5f + 1f;
            cam.transform.position = new Vector3(w * 0.5f, 50f, -h * 0.5f + size);
            cam.transform.rotation = Quaternion.Euler(90, 0, 0);
            cam.backgroundColor = Color.white;
            cam.clearFlags = CameraClearFlags.SolidColor;
            int pw = 1200, ph = Mathf.RoundToInt(pw * (2f * cam.orthographicSize) / (w + 2f));
            cam.aspect = (float)pw / ph;
            var rt = new RenderTexture(pw, ph, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(pw, ph, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, pw, ph), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            Directory.CreateDirectory("Logs/shots");
            File.WriteAllBytes("Logs/shots/swatches_" + name + ".png", tex.EncodeToPNG());
            Debug.Log("[Swatch] " + name + " written; columns: Red, Green, Blue, Black");
        }
        catch (System.Exception e) { Debug.LogError("[Swatch] " + e); code = 1; }
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }

    static Mesh Plane(float x0, float z0, float size, Color col)
    {
        const int n = 8;
        var m = new Mesh();
        var v = new Vector3[(n + 1) * (n + 1)];
        var cs = new Color[v.Length];
        var uv = new Vector2[v.Length];
        var nr = new Vector3[v.Length];
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                int k = j * (n + 1) + i;
                v[k] = new Vector3(x0 + size * i / n, 0, z0 - size + size * j / n);
                cs[k] = col; uv[k] = new Vector2(v[k].x / 10f, v[k].z / 10f); nr[k] = Vector3.up;
            }
        var t = new int[n * n * 6];
        int q = 0;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i, b = a + 1, d = a + n + 1, c = d + 1;
                t[q++] = a; t[q++] = d; t[q++] = c; t[q++] = a; t[q++] = c; t[q++] = b;
            }
        m.vertices = v; m.colors = cs; m.uv = uv; m.normals = nr; m.triangles = t;
        return m;
    }
}

