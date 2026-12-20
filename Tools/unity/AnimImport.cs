// Imports the cast animation FBX files (Tools/blender/anim_convert.py) as Humanoid clips and builds
// Assets/Art/Characters/Cast/Animations/Cast.controller with one state per clip.
// unity command script run --file Tools/unity/AnimImport.cs --entry AnimImport.Run
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class AnimImport
{
    const string Dir = "Assets/Art/Characters/Cast/Animations";
    // clips that should not loop: one-off actions and transitions
    static readonly string[] OneShot = { "Kneel_on_One_Knee_and_Stand", "HandsUp", "ButtonShirt", "PourChai", "KickStart", "GiveEnvelope",
        "TakeEnvelope", "KneelCry", "HandOver", "SanaLaugh", "Shrug", "Step_Back", "Depressed_Full_Turn_Left", "Sit_and_Drink" };

    public static string Run()
    {
        AssetDatabase.Refresh();
        var avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Characters/Cast/Bilal/Bilal.fbx").OfType<Avatar>().First();
        var log = new System.Text.StringBuilder();
        var clips = new System.Collections.Generic.List<AnimationClip>();
        foreach (var g in AssetDatabase.FindAssets("", new[] { Dir }).Where(x => AssetDatabase.GUIDToAssetPath(x).EndsWith(".fbx")))
        {
            var p = AssetDatabase.GUIDToAssetPath(g);
            var mi = (ModelImporter)AssetImporter.GetAtPath(p);
            mi.animationType = ModelImporterAnimationType.Human;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;   // no eye bones here, so its own avatar; Humanoid retargets anyway
            mi.importAnimation = true; mi.importBlendShapes = false; mi.importVisibility = false; mi.importCameras = false; mi.importLights = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            var takes = mi.defaultClipAnimations;
            foreach (var c in takes)
            {
                var n = c.name.Contains("|") ? c.name.Substring(c.name.LastIndexOf('|') + 1) : c.name;   // "SmartRigArmature|SmartRigArmature|Idle" -> "Idle"
                if (n.StartsWith("Armature")) n = System.IO.Path.GetFileNameWithoutExtension(p);
                c.name = n;
                bool loop = !OneShot.Any(o => n.StartsWith(o));
                c.loopTime = loop; c.loopPose = loop;
                c.lockRootRotation = true; c.lockRootHeightY = true; c.lockRootPositionXZ = !n.Contains("Walk");
                c.keepOriginalOrientation = true; c.keepOriginalPositionY = true; c.keepOriginalPositionXZ = true;
            }
            mi.clipAnimations = takes;
            mi.SaveAndReimport();
            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview")))
            { clips.Add(clip); log.AppendLine($"  {clip.name} {clip.length:F1}s loop={clip.isLooping} human={clip.isHumanMotion}"); }
        }
        var ctrlPath = $"{Dir}/Cast.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        var sm = ctrl.layers[0].stateMachine;
        foreach (var clip in clips.GroupBy(c => c.name).Select(gr => gr.First()))
        {
            var st = sm.AddState(clip.name); st.motion = clip; st.writeDefaultValues = true;
            if (clip.name == "Idle") sm.defaultState = st;
        }
        AssetDatabase.SaveAssets();
        return $"{clips.Count} clips into {ctrlPath}\n" + log;
    }
}
