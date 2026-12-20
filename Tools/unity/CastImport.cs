// Imports the Meshy cast built by Tools/blender/face_rig.py and makes a prefab per character.
// unity command script run --file Tools/unity/CastImport.cs --entry CastImport.Run --args '["Bilal","Bilal"]'
//   args: folder name under Assets/Art/Characters/Cast, actor name CastPerformance uses ("Bilal", "Sana", "Boss", "Robber")
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class CastImport
{
    const string Root = "Assets/Art/Characters/Cast";

    public static string Run(string name, string actor)
    {
        var dir = $"{Root}/{name}";
        var log = new System.Text.StringBuilder($"{name}\n");
        var fbm = $"{dir}/{name}.fbm";
        if (AssetDatabase.IsValidFolder(fbm)) AssetDatabase.DeleteAsset(fbm);   // copies of the PNGs next to it
        AssetDatabase.Refresh();

        // textures
        string baseTex = $"{dir}/{name}_Image_0.png", normalTex = $"{dir}/{name}_Image_1.png", rmTex = $"{dir}/{name}_Image_2.png";
        SetTex(baseTex, TextureImporterType.Default, true, false);
        SetTex(normalTex, TextureImporterType.NormalMap, false, false);
        SetTex(rmTex, TextureImporterType.Default, false, true);
        SetTex($"{dir}/{name}_Eye.png", TextureImporterType.Default, true, false);
        var maskPath = $"{dir}/{name}_Mask.png";
        if (!File.Exists(maskPath))
        {
            var rm = AssetDatabase.LoadAssetAtPath<Texture2D>(rmTex);
            var px = rm.GetPixels32();
            for (int i = 0; i < px.Length; i++)   // glTF: G roughness, B metal -> HDRP mask: R metal, G AO, B detail, A smoothness
                px[i] = new Color32(px[i].b, 255, 0, (byte)(255 - px[i].g));
            var mask = new Texture2D(rm.width, rm.height, TextureFormat.RGBA32, true, true);
            mask.SetPixels32(px); mask.Apply();
            File.WriteAllBytes(maskPath, mask.EncodeToPNG());
            Object.DestroyImmediate(mask);
            AssetDatabase.ImportAsset(maskPath);
        }
        SetTex(maskPath, TextureImporterType.Default, false, false);
        SetTex(rmTex, TextureImporterType.Default, false, false);

        // materials
        var skin = Mat($"{dir}/M_{name}_Body.mat", m =>
        {
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>(baseTex));
            m.SetTexture("_NormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normalTex)); m.SetFloat("_NormalScale", 1f);
            m.SetTexture("_MaskMap", AssetDatabase.LoadAssetAtPath<Texture2D>(maskPath));
            m.SetFloat("_MetallicRemapMax", 1f); m.SetFloat("_SmoothnessRemapMin", 0f); m.SetFloat("_SmoothnessRemapMax", 0.85f);
        });
        var eye = Mat($"{dir}/M_{name}_Eye.mat", m =>
        {
            m.SetTexture("_BaseColorMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{dir}/{name}_Eye.png"));
            m.SetFloat("_Smoothness", 0.92f);
        });
        var teeth = Mat($"{Root}/M_Teeth.mat", m => { m.SetColor("_BaseColor", new Color(0.86f, 0.83f, 0.74f)); m.SetFloat("_Smoothness", 0.55f); });
        var mouth = Mat($"{Root}/M_MouthInside.mat", m => { m.SetColor("_BaseColor", new Color(0.09f, 0.025f, 0.025f)); m.SetFloat("_Smoothness", 0.6f); });
        var frame = Mat($"{Root}/M_GlassesFrame.mat", m => { m.SetColor("_BaseColor", new Color(0.55f, 0.50f, 0.42f)); m.SetFloat("_Metallic", 1f); m.SetFloat("_Smoothness", 0.75f); });
        var lens = Mat($"{Root}/M_GlassesLens.mat", m =>
        {
            m.SetColor("_BaseColor", new Color(0.9f, 0.92f, 0.95f, 0.08f)); m.SetFloat("_Smoothness", 0.98f);
            m.SetFloat("_SurfaceType", 1f); m.SetFloat("_BlendMode", 0f); m.SetFloat("_EnableBlendModePreserveSpecularLighting", 1f);
        });

        // model: humanoid, face shapes with their own normals, our materials
        var path = $"{dir}/{name}.fbx";
        var mi = (ModelImporter)AssetImporter.GetAtPath(path);
        mi.animationType = ModelImporterAnimationType.Human;
        mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        mi.importBlendShapes = true;
        mi.importBlendShapeNormals = ModelImporterNormals.Calculate;
        mi.importNormals = ModelImporterNormals.Import;
        mi.importAnimation = true;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Material_0"), skin);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), $"{name}_Eye"), eye);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Teeth"), teeth);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "MouthInside"), mouth);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "GlassesFrame"), frame);
        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "GlassesLens"), lens);
        mi.SaveAndReimport();
        var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
        log.AppendLine($"  avatar valid={avatar && avatar.isValid} human={avatar && avatar.isHuman}");

        // prefab
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var root = new GameObject(name);
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(model, root.transform);
        inst.name = "Model";
        PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);   // so the eyes can move under pivots
        var animator = inst.GetComponent<Animator>() ?? inst.AddComponent<Animator>();
        animator.avatar = avatar; animator.applyRootMotion = false;
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"{Root}/Animations/Cast.controller");
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var face = inst.GetComponentsInChildren<SkinnedMeshRenderer>(true).First(r => r.name.StartsWith("Skin_"));
        face.updateWhenOffscreen = true;
        for (int i = 0; i < face.sharedMesh.blendShapeCount; i++) face.SetBlendShapeWeight(i, 0f);   // the FBX carries 100 as each shape's default
        Transform Find(string n) => inst.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
        var head = Find("Head");
        var eyeL = Find("EyeL"); var eyeR = Find("EyeR");
        // which way the face points: from the head bone to between the eyes, flattened
        var fwd = Vector3.ProjectOnPlane((eyeL.GetComponent<Renderer>().bounds.center + eyeR.GetComponent<Renderer>().bounds.center) / 2 - head.position, Vector3.up).normalized;
        Transform Pivot(Transform eyeMesh, string pname)
        {
            var c = eyeMesh.GetComponent<Renderer>().bounds.center;
            var p = new GameObject(pname).transform;
            p.SetParent(eyeMesh.parent, false); p.position = c; p.rotation = Quaternion.LookRotation(fwd, Vector3.up);
            eyeMesh.SetParent(p, true);
            return p;
        }
        var pl = Pivot(eyeL, "EyeL_Pivot"); var pr = Pivot(eyeR, "EyeR_Pivot");
        // CastPerformance reads its axes from an eye transform with -X forward and +Z up
        var axes = new GameObject("EyeAxes").transform; axes.SetParent(pl, false);
        axes.rotation = Quaternion.LookRotation(Vector3.up, Vector3.Cross(Vector3.up, -fwd));
        var perf = root.AddComponent<CastPerformance>(); perf.face = face; perf.eye = axes; perf.actor = actor;
        root.AddComponent<CastPose>().state = "Idle";
        var cf = root.AddComponent<CastFace>(); cf.face = face; cf.eyeL = pl; cf.eyeR = pr; cf.head = head;
        var prefabPath = $"{dir}/{name}_Cast.prefab";
        log.AppendLine($"  prefab {prefabPath}; face shapes {face.sharedMesh.blendShapeCount}; verts {face.sharedMesh.vertexCount}; forward {fwd}");
        PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        Object.DestroyImmediate(root);
        return log.ToString();
    }

    static void SetTex(string p, TextureImporterType type, bool srgb, bool readable)
    {
        var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (!ti) return;
        ti.textureType = type; ti.sRGBTexture = srgb; ti.isReadable = readable; ti.maxTextureSize = 4096;
        ti.textureCompression = TextureImporterCompression.CompressedHQ; ti.mipmapEnabled = true; ti.anisoLevel = 4;
        ti.SaveAndReimport();
    }

    static Material Mat(string p, System.Action<Material> set)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (!m) { m = new Material(Shader.Find("HDRP/Lit")); AssetDatabase.CreateAsset(m, p); }
        set(m);
        UnityEditor.Rendering.HighDefinition.HDShaderUtils.ResetMaterialKeywords(m);
        EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m);
        return m;
    }
}
