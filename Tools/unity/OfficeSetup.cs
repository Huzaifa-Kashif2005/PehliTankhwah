// Imports the office props made by Tools/blender/office_props.py and dresses W_Office with them.
// unity command script run --file Tools/unity/OfficeSetup.cs --entry OfficeSetup.All
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OfficeSetup
{
    const string Dir = "Assets/Art/Props/Office";

    // name: base colour, smoothness, metallic, emission (linear colour * nits, 0 = none)
    static readonly Dictionary<string, (Color c, float s, float m, Color e)> Spec = new()
    {
        ["BeigePlastic"] = (new Color(0.78f, 0.74f, 0.64f), 0.45f, 0, Color.black),
        ["DarkPlastic"] = (new Color(0.08f, 0.08f, 0.08f), 0.40f, 0, Color.black),
        ["CRTScreen"] = (new Color(0.02f, 0.03f, 0.03f), 0.93f, 0, new Color(0.05f, 0.11f, 0.09f) * 6f),
        ["LedGreen"] = (new Color(0.1f, 0.8f, 0.2f), 0.6f, 0, new Color(0.1f, 1f, 0.2f) * 40f),
        ["Keycap"] = (new Color(0.80f, 0.77f, 0.68f), 0.35f, 0, Color.black),
        ["Porcelain"] = (new Color(0.93f, 0.93f, 0.90f), 0.88f, 0, Color.black),
        ["Chai"] = (new Color(0.64f, 0.47f, 0.31f), 0.82f, 0, Color.black),
        ["GoldLine"] = (new Color(0.80f, 0.62f, 0.25f), 0.70f, 1, Color.black),
        ["Manila"] = (new Color(0.78f, 0.64f, 0.40f), 0.20f, 0, Color.black),
        ["FileBlue"] = (new Color(0.25f, 0.35f, 0.50f), 0.20f, 0, Color.black),
        ["Paper"] = (new Color(0.90f, 0.88f, 0.82f), 0.15f, 0, Color.black),
        ["TieRed"] = (new Color(0.55f, 0.08f, 0.06f), 0.10f, 0, Color.black),
        ["PhoneCream"] = (new Color(0.82f, 0.78f, 0.66f), 0.50f, 0, Color.black),
        ["SteelDark"] = (new Color(0.25f, 0.25f, 0.27f), 0.50f, 0.8f, Color.black),
        ["PenBody"] = (new Color(0.90f, 0.90f, 0.92f), 0.60f, 0, Color.black),
        ["PenBlue"] = (new Color(0.10f, 0.20f, 0.60f), 0.50f, 0, Color.black),
        ["PenRed"] = (new Color(0.70f, 0.08f, 0.06f), 0.50f, 0, Color.black),
        ["PenBlack"] = (new Color(0.05f, 0.05f, 0.05f), 0.50f, 0, Color.black),
        ["EnamelWhite"] = (new Color(0.85f, 0.85f, 0.82f), 0.50f, 0, Color.black),
        ["TubeGlow"] = (new Color(0.95f, 1f, 0.97f), 0.80f, 0, new Color(0.9f, 1f, 0.95f) * 2500f),
        ["Leather"] = (new Color(0.045f, 0.035f, 0.03f), 0.42f, 0, Color.black),
        ["ChromeDark"] = (new Color(0.55f, 0.55f, 0.57f), 0.75f, 1f, Color.black),
        ["FanCream"] = (new Color(0.80f, 0.76f, 0.64f), 0.55f, 0.2f, Color.black),
    };

    static readonly string[] Models = { "CRT_Monitor", "Keyboard", "Chai_Cup", "File_Stack", "Phone", "Pen_Stand", "Tube_Light", "Ceiling_Fan", "Office_Chair" };

    public static string All()
    {
        AssetDatabase.Refresh();
        foreach (var kv in Spec) MakeMat(kv.Key, kv.Value);
        AssetDatabase.SaveAssets();
        foreach (var n in Models) Import(n);
        return Dress("Assets/Playable/W_Office.unity");
    }

    static Material MakeMat(string name, (Color c, float s, float m, Color e) p)
    {
        var path = $"{Dir}/Materials/M_{name}.mat";
        System.IO.Directory.CreateDirectory($"{Dir}/Materials");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!mat) { mat = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetColor("_BaseColor", p.c);
        mat.SetFloat("_Smoothness", p.s);
        mat.SetFloat("_Metallic", p.m);
        mat.SetColor("_EmissiveColor", p.e);
        mat.globalIlluminationFlags = p.e.maxColorComponent > 0 ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(mat);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Import(string name)
    {
        var mi = (ModelImporter)AssetImporter.GetAtPath($"{Dir}/{name}.fbx");
        mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
        mi.importCameras = false; mi.importLights = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        foreach (var n in Spec.Keys)
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n),
                        AssetDatabase.LoadAssetAtPath<Material>($"{Dir}/Materials/M_{n}.mat"));
        mi.SaveAndReimport();
    }

    static GameObject Put(Transform parent, string model, Vector3 pos, Vector3 euler)
    {
        var src = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{model}.fbx");
        var go = (GameObject)PrefabUtility.InstantiatePrefab(src, parent.gameObject.scene);
        go.transform.SetParent(parent, false);
        go.transform.position = pos; go.transform.eulerAngles = euler;
        return go;
    }

    static string Dress(string scenePath)
    {
        var s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        var log = new System.Text.StringBuilder(scenePath + "\n");
        var all = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();
        Transform Find(string n) => all.FirstOrDefault(t => t && t.name == n);

        var old = s.GetRootGameObjects().FirstOrDefault(g => g.name == "Office props");
        if (old) Object.DestroyImmediate(old);
        var root = new GameObject("Office props");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, s);

        Put(root.transform, "CRT_Monitor", new Vector3(-0.76f, 0.80f, 0.0f), new Vector3(0, -6, 0));
        Put(root.transform, "Keyboard", new Vector3(-0.60f, 0.80f, 0.36f), new Vector3(0, 7, 0));
        Put(root.transform, "File_Stack", new Vector3(0.84f, 0.80f, 0.01f), new Vector3(0, -6, 0));
        Put(root.transform, "Chai_Cup", new Vector3(0.55f, 0.80f, 0.28f), new Vector3(0, 35, 0));
        Put(root.transform, "Phone", new Vector3(0.95f, 0.80f, 0.34f), new Vector3(0, -18, 0));
        Put(root.transform, "Pen_Stand", new Vector3(-0.25f, 0.80f, 0.38f), Vector3.zero);
        Put(root.transform, "Office_Chair", new Vector3(0f, 0f, 1.12f), new Vector3(0, 180, 0));
        Put(root.transform, "Tube_Light", new Vector3(0f, 2.58f, 2.43f), new Vector3(90, 0, 0));
        var fan = Put(root.transform, "Ceiling_Fan", new Vector3(0f, 3.145f, 0.1f), Vector3.zero);
        var rotor = fan.transform.Cast<Transform>().First(t => t.name == "Fan_Rotor");
        var spin = rotor.gameObject.AddComponent<PropSpin>(); spin.rpm = 70;
        log.AppendLine("  placed 9 props under 'Office props'");

        foreach (var n in new[] { "Monitor", "CRT", "Keyboard", "Tube", "Chair", "ChairBack" })
        {
            var t = Find(n);
            if (t && t.GetComponent<MeshFilter>() && t.GetComponent<MeshFilter>().sharedMesh && t.GetComponent<MeshFilter>().sharedMesh.name == "Cube")
            { t.gameObject.SetActive(false); log.AppendLine($"  hid box '{n}'"); }
        }

        // Cut the old cup and file stack out of the merged meshes.
        var details = Find("Karachi details");
        if (details)
            foreach (var mf in details.GetComponentsInChildren<MeshFilter>(true))
            {
                int cut = Cut(mf, new Bounds(new Vector3(0.7f, 0.9f, 0f), new Vector3(0.9f, 0.2f, 0.6f)));
                if (cut > 0) log.AppendLine($"  removed {cut} old pieces from {mf.name}");
            }

        EditorSceneManager.SaveScene(s);
        EditorSceneManager.CloseScene(s, true);
        return log.ToString();
    }

    // Removes connected pieces of a merged mesh whose centre lies inside 'box' (world space).
    static int Cut(MeshFilter mf, Bounds box)
    {
        var m = mf.sharedMesh; var v = m.vertices; var tri = m.triangles;
        var p = Enumerable.Range(0, v.Length).ToArray();
        int F(int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }
        var seen = new Dictionary<Vector3, int>();
        for (int i = 0; i < v.Length; i++) { if (seen.TryGetValue(v[i], out var j)) p[F(i)] = F(j); else seen[v[i]] = i; }
        for (int i = 0; i < tri.Length; i += 3) { int a = F(tri[i]); p[F(tri[i + 1])] = a; p[F(tri[i + 2])] = a; }
        var drop = new HashSet<int>(); int pieces = 0;
        var used = new HashSet<int>(tri);                     // skip vertices a previous cut left without triangles
        foreach (var g in Enumerable.Range(0, v.Length).Where(used.Contains).GroupBy(F))
        {
            var b = new Bounds(mf.transform.TransformPoint(v[g.First()]), Vector3.zero);
            foreach (var i in g) b.Encapsulate(mf.transform.TransformPoint(v[i]));
            if (box.Contains(b.center) && b.size.magnitude < 0.6f) { drop.Add(g.Key); pieces++; }
        }
        if (pieces == 0) return 0;
        var keep = new List<int>();
        for (int i = 0; i < tri.Length; i += 3) if (!drop.Contains(F(tri[i]))) keep.AddRange(new[] { tri[i], tri[i + 1], tri[i + 2] });
        Undo.RecordObject(m, "cut");
        m.SetTriangles(keep, 0);
        m.RecalculateBounds();
        EditorUtility.SetDirty(m);
        AssetDatabase.SaveAssetIfDirty(m);
        return pieces;
    }
}
