// Replaces the old cast prefab instances in the playable scenes with the Meshy cast (Assets/Art/Characters/Cast/*_Cast.prefab),
// keeps every scene reference pointing at the new ones, and sets what each body plays (CastPose).
// unity command script run --file Tools/unity/CastSwap.cs --entry CastSwap.All
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class CastSwap
{
    const string Cast = "Assets/Art/Characters/Cast";

    // scene, old root's parent name (or "*"), actor, index among that actor in the scene -> new prefab, clip, follow-ons, floor y
    struct Plan { public string scene, parent, actor; public int index; public string prefab, state; public string[] then; public float? y; }
    static readonly Plan[] Plans =
    {
        new Plan { scene = "W_Office", parent = "*", actor = "Bilal", prefab = "Bilal", state = "Idle", then = new[] { "Idle_02" } },
        new Plan { scene = "W_Office", parent = "*", actor = "Boss", prefab = "Boss", state = "Sitting_Answering_Questions", y = 0f },
        new Plan { scene = "C_Home", parent = "*", actor = "Bilal", prefab = "Bilal", state = "ButtonShirt", then = new[] { "Stand_and_Chat" } },
        new Plan { scene = "C_Home", parent = "*", actor = "Sana", prefab = "Sana", state = "PourChai", then = new[] { "Talk_with_Left_Hand_on_Hip" } },
        new Plan { scene = "C_Morning", parent = "*", actor = "Bilal", prefab = "Bilal", state = "KickStart", then = new[] { "RideBike" } },
        new Plan { scene = "C_Morning", parent = "*", actor = "Sana", prefab = "Sana", state = "Idle", then = new[] { "SanaLaugh", "Idle_02" } },
        new Plan { scene = "C_Waiting", parent = "*", actor = "Sana", prefab = "Sana", state = "WaitAnxious", y = 0f },
        new Plan { scene = "W_Chase", parent = "*", actor = "Bilal", prefab = "Bilal", state = "RideBike" },
        new Plan { scene = "W_Chase", parent = "*", actor = "Robber", index = 0, prefab = "RobberRider", state = "RideBike" },
        new Plan { scene = "W_Chase", parent = "*", actor = "Robber", index = 1, prefab = "RobberGunman", state = "RidePillion" },
        new Plan { scene = "C_Choice", parent = "Bilal", actor = "Bilal", prefab = "Bilal", state = "HandsUp" },
        new Plan { scene = "C_Choice", parent = "Bilal_Kneeling", actor = "Bilal", prefab = "Bilal", state = "KneelCry", y = 0f },
        new Plan { scene = "C_Choice", parent = "Robber_1", actor = "Robber", prefab = "RobberRider", state = "Long_Breathe_and_Look_Around" },
        new Plan { scene = "C_Choice", parent = "Robber_2", actor = "Robber", prefab = "RobberGunman", state = "AimPistol" },
    };

    public static string All()
    {
        var log = new System.Text.StringBuilder();
        foreach (var scene in Plans.Select(p => p.scene).Distinct())
            log.Append(Scene(scene));
        return log.ToString();
    }

    public static string Scene(string sceneName)
    {
        var path = $"Assets/Playable/{sceneName}.unity";
        var s = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        var log = new System.Text.StringBuilder(path + "\n");
        var everything = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)).Where(c => c).ToList();
        var olds = everything.OfType<CastPerformance>().Where(p => !PrefabUtility.GetCorrespondingObjectFromSource(p.gameObject) ||
                       !AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(p.gameObject)).StartsWith(Cast)).ToList();
        var counters = new Dictionary<string, int>();
        foreach (var old in olds)
        {
            var actor = old.actor;
            counters.TryGetValue(actor, out int idx); counters[actor] = idx + 1;
            var parentName = old.transform.parent ? old.transform.parent.name : "-";
            var plan = Plans.FirstOrDefault(p => p.scene == sceneName && p.actor == actor && (p.parent == parentName || p.parent == "*") &&
                                                 (Plans.Count(q => q.scene == sceneName && q.actor == actor && q.parent == p.parent) == 1 || p.index == idx));
            if (plan.prefab == null) { log.AppendLine($"  no plan for {old.name} ({actor}) under {parentName}"); continue; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Cast}/{plan.prefab}/{plan.prefab}_Cast.prefab");
            var oldGo = old.gameObject; var ot = oldGo.transform;
            var outer = PrefabUtility.GetOutermostPrefabInstanceRoot(oldGo);
            if (outer && outer != oldGo)   // the old body sits inside another prefab (a bike): unpack that one so the body can go
            { PrefabUtility.UnpackPrefabInstance(outer, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction); log.AppendLine($"  unpacked {outer.name}"); }
            var neu = (GameObject)PrefabUtility.InstantiatePrefab(prefab, s);
            var nt = neu.transform;
            nt.SetParent(ot.parent, false);
            nt.SetSiblingIndex(ot.GetSiblingIndex());
            nt.localPosition = ot.localPosition; nt.localRotation = ot.localRotation; nt.localScale = Vector3.one;
            if (plan.y.HasValue) nt.position = new Vector3(nt.position.x, plan.y.Value, nt.position.z);   // seated clips set their own height
            neu.name = oldGo.name;
            neu.SetActive(oldGo.activeSelf);
            var pose = neu.GetComponent<CastPose>(); pose.state = plan.state; pose.then = plan.then ?? new string[0];
            // carry over anything the scene added to the old root (route followers and the like)
            foreach (var c in oldGo.GetComponents<Component>())
            {
                if (c is Transform || c is CastPerformance || c.GetType().Name.EndsWith("Gaze")) continue;
                if (PrefabUtility.IsAddedComponentOverride(c) || !PrefabUtility.IsPartOfPrefabInstance(c))
                {
                    var copy = neu.AddComponent(c.GetType()); EditorUtility.CopySerialized(c, copy);
                    log.AppendLine($"  kept {c.GetType().Name} on {neu.name}");
                }
            }
            // point every scene reference at the new body: same object, same named child, or same component type
            var map = new Dictionary<Object, Object> { [oldGo] = neu, [ot] = nt };
            var newByName = neu.GetComponentsInChildren<Transform>(true).GroupBy(t => t.name).ToDictionary(g => g.Key, g => g.First());
            foreach (var t in oldGo.GetComponentsInChildren<Transform>(true))
                if (t != ot && newByName.TryGetValue(t.name, out var nb)) { map[t] = nb; map[t.gameObject] = nb.gameObject; }
            foreach (var c in oldGo.GetComponents<Component>())
            {
                if (!c || c is Transform) continue;
                var nc = neu.GetComponent(c.GetType()); if (nc) map[c] = nc;
            }
            if (map.ContainsKey(old)) { } else map[old] = neu.GetComponent<CastPerformance>();
            int fixedRefs = 0;
            foreach (var comp in everything)
            {
                if (!comp || comp.transform.IsChildOf(ot)) continue;
                var so = new SerializedObject(comp); var it = so.GetIterator(); bool changed = false;
                while (it.Next(true))
                    if (it.propertyType == SerializedPropertyType.ObjectReference && it.objectReferenceValue && map.TryGetValue(it.objectReferenceValue, out var to))
                    { it.objectReferenceValue = to; changed = true; fixedRefs++; }
                if (changed) so.ApplyModifiedPropertiesWithoutUndo();
            }
            // props that were parented to the old body (held in a hand and so on) move to the same bone
            foreach (var t in oldGo.GetComponentsInChildren<Transform>(true).ToList())
                foreach (Transform child in t.Cast<Transform>().ToList())
                    if (!newByName.ContainsKey(child.name) && !PrefabUtility.IsPartOfPrefabInstance(child) && child.name != "Groom" && !child.name.StartsWith("Neck_Twist")
                        && !child.name.StartsWith("Skin_") && newByName.TryGetValue(t.name, out var bone))
                    { child.SetParent(bone, true); log.AppendLine($"  moved prop {child.name} to {bone.name}"); }
            log.AppendLine($"  {neu.name}: {plan.prefab} playing {plan.state}{(plan.then != null ? " then " + string.Join(", ", plan.then) : "")}; {fixedRefs} references moved");
            Object.DestroyImmediate(oldGo);
        }
        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        EditorSceneManager.CloseScene(s, true);
        return log.ToString();
    }
}
