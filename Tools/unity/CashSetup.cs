// Imports the cash props made by Tools/blender/cash.py and puts them in the office scene.
// Run with: unity command script run --file Tools/unity/CashSetup.cs --entry CashSetup.All
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CashSetup
{
    const string Dir = "Assets/Art/Props/Cash";
    static readonly string[] Mats = { "Note5000_Front", "Note5000_Back", "Note1000_Front", "Note1000_Back", "Envelope" };

    public static string All()
    {
        AssetDatabase.Refresh();
        var log = new System.Text.StringBuilder();
        Textures(); MakeMaterials(); Models();
        var prefab = MakeEnvelopePrefab();
        var note = MakeNotePrefab("Note_5000");
        MakeNotePrefab("Note_1000");
        log.AppendLine(PlaceInOffice("Assets/Playable/W_Office.unity", prefab));
        return log.ToString();
    }

    static void Textures()
    {
        foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Dir + "/Textures" }))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.sRGBTexture = true; ti.mipmapEnabled = true; ti.anisoLevel = 8;
            ti.maxTextureSize = 2048; ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    static Material Mat(string name)
    {
        var path = $"{Dir}/M_{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, path); }
        return m;
    }

    static void MakeMaterials()
    {
        foreach (var n in Mats)
        {
            var m = Mat(n);
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Textures/{(n == "Envelope" ? "Envelope_Base" : n)}.png");
            m.SetTexture("_BaseColorMap", tex);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", n == "Envelope" ? 0.18f : 0.32f);
            m.SetFloat("_Metallic", 0f);
            // paper is thin: let a little light through so notes glow under the tube light
            m.SetFloat("_DoubleSidedEnable", 0f);
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    static void Models()
    {
        foreach (var name in new[] { "Note_5000", "Note_1000", "Note_Bundle", "Envelope" })
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath($"{Dir}/{name}.fbx");
            mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false; mi.importLights = false; mi.isReadable = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            foreach (var n in Mats)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), Mat(n));
            mi.SaveAndReimport();
        }
    }

    static GameObject Model(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/{name}.fbx");

    static GameObject MakeEnvelopePrefab()
    {
        // Envelope.fbx: body runs z 0 .. -0.11 (open end at -0.11), flap lies beyond it to -0.158.
        // Centre the body on the root; the bundle (0.163 x 0.073) sits inside and pokes 25 mm out.
        var root = new GameObject("SalaryEnvelope_Visual");
        var env = (GameObject)PrefabUtility.InstantiatePrefab(Model("Envelope"), root.transform);
        env.transform.localPosition = new Vector3(0, 0, 0.055f);
        var bundle = (GameObject)PrefabUtility.InstantiatePrefab(Model("Note_Bundle"), root.transform);
        bundle.name = "Notes";
        bundle.transform.localPosition = new Vector3(0.004f, 0.0016f, -0.055f - 0.025f + 0.0365f);   // centred in the 7.5 mm envelope
        bundle.transform.localRotation = Quaternion.Euler(0, 1.5f, 0);
        var p = PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/SalaryEnvelope_Visual.prefab");
        Object.DestroyImmediate(root);
        return p;
    }

    static GameObject MakeNotePrefab(string name)
    {
        var root = (GameObject)PrefabUtility.InstantiatePrefab(Model(name));
        PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
        var p = PrefabUtility.SaveAsPrefabAsset(root, $"{Dir}/{name}.prefab");
        Object.DestroyImmediate(root);
        return p;
    }

    static Bounds Bounds(GameObject go)
    {
        var rs = go.GetComponentsInChildren<MeshFilter>();
        var parent = go.transform.parent;
        Bounds b = default; bool first = true;
        foreach (var mf in rs)
            foreach (var v in mf.sharedMesh.vertices)
            {
                var w = mf.transform.TransformPoint(v);
                var l = parent ? parent.InverseTransformPoint(w) : w;
                if (first) { b = new Bounds(l, Vector3.zero); first = false; } else b.Encapsulate(l);
            }
        return b;
    }

    static string PlaceInOffice(string scenePath, GameObject envelopePrefab)
    {
        var s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        var log = new System.Text.StringBuilder(scenePath + "\n");
        var all = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToList();

        var env = all.FirstOrDefault(t => t.name == "SalaryEnvelope");
        if (env)
        {
            StripBox(env.gameObject);
            var old = env.Find("SalaryEnvelope_Visual"); if (old) Object.DestroyImmediate(old.gameObject);
            env.localScale = Vector3.one;
            var vis = (GameObject)PrefabUtility.InstantiatePrefab(envelopePrefab, env);
            vis.transform.localPosition = new Vector3(0, -0.0095f, 0);   // desk top is at 0.80; the animated root sits at 0.81
            vis.transform.localRotation = Quaternion.Euler(0, 180, 0);   // writing faces Bilal
            log.AppendLine($"  envelope swapped at {env.position}");
        }

        var notes = all.Where(t => t && t.name.StartsWith("Note_") && t.GetComponent<MeshFilter>() && t.GetComponent<MeshFilter>().sharedMesh && t.GetComponent<MeshFilter>().sharedMesh.name == "Cube").OrderBy(t => t.name).ToList();
        var note = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/Note_5000.prefab");
        var noteMesh = note.GetComponentInChildren<MeshFilter>().sharedMesh;
        var noteMats = note.GetComponentInChildren<MeshRenderer>().sharedMaterials;
        for (int i = 0; i < notes.Count; i++)
        {
            var t = notes[i];
            float half = t.localScale.y * 0.5f;
            t.localScale = Vector3.one;
            t.position += Vector3.down * half + Vector3.up * (0.0003f * i);
            t.localRotation = Quaternion.Euler(0, -8f + i * 7.5f, 0);
            t.GetComponent<MeshFilter>().sharedMesh = noteMesh;
            t.GetComponent<MeshRenderer>().sharedMaterials = noteMats;
            var bc = t.GetComponent<BoxCollider>(); if (bc) Object.DestroyImmediate(bc);
            log.AppendLine($"  {t.name} -> Rs 5000 note");
        }
        EditorSceneManager.SaveScene(s);
        if (EditorSceneManager.GetActiveScene() != s) EditorSceneManager.CloseScene(s, true);
        return log.ToString();
    }

    static void StripBox(GameObject go)
    {
        var bc = go.GetComponent<BoxCollider>(); if (bc) Object.DestroyImmediate(bc);
        var mr = go.GetComponent<MeshRenderer>(); if (mr) Object.DestroyImmediate(mr);
        var mf = go.GetComponent<MeshFilter>(); if (mf) Object.DestroyImmediate(mf);
    }
}

public static class CashProbe
{
    public static string Import()
    {
        AssetDatabase.Refresh();
        var t = typeof(CashSetup);
        var f = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static;
        t.GetMethod("Textures", f).Invoke(null, null);
        t.GetMethod("MakeMaterials", f).Invoke(null, null);
        t.GetMethod("Models", f).Invoke(null, null);
        var sb = new System.Text.StringBuilder();
        foreach (var n in new[] { "Note_5000", "Note_Bundle", "Envelope" })
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Art/Props/Cash/{n}.fbx");
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                sb.AppendLine($"{n}/{mf.name} rot={mf.transform.localEulerAngles} scale={mf.transform.localScale} bounds={mf.sharedMesh.bounds} mats={string.Join(",", mf.GetComponent<MeshRenderer>().sharedMaterials.Select(m => m ? m.name : "null"))}");
        }
        return sb.ToString();
    }
}
