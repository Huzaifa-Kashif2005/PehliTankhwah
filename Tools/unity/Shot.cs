// Renders a still from a scene without saving the scene.
// unity command script run --file Tools/unity/Shot.cs --entry Shot.Take --args '["Assets/Playable/W_Office.unity", [px,py,pz], [tx,ty,tz], 35, "Screenshots/x.png"]'
using System.IO;
using System.Threading.Tasks;
using UnityEditor.SceneManagement;
using System.Linq;
using UnityEngine;

public static class Shot
{
    public static async Task<string> Take(string scene, float[] pos, float[] target, float fov, string outPath)
    {
        var open = EditorSceneManager.GetSceneByPath(scene);
        bool opened = !open.isLoaded;
        var s = opened ? EditorSceneManager.OpenScene(scene, OpenSceneMode.Additive) : open;
        // Animators don't run in edit mode: sample each cast member's clip so the still shows the real pose.
        foreach (var pose in s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<CastPose>(true)))
        {
            var an = pose.GetComponentInChildren<Animator>(true); if (!an || !an.runtimeAnimatorController) continue;
            an.Rebind(); an.Play(pose.state, 0, 0.35f); an.Update(0f); an.Update(0.02f);
        }
        var go = new GameObject("__ShotCam");
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, s);
        var cam = go.AddComponent<Camera>();
        cam.transform.position = new Vector3(pos[0], pos[1], pos[2]);
        cam.transform.LookAt(new Vector3(target[0], target[1], target[2]));
        cam.fieldOfView = fov; cam.nearClipPlane = 0.01f;
        var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt;
        // HDRP needs a few frames for exposure and history to settle
        for (int i = 0; i < 12; i++) { cam.Render(); await Task.Delay(30); }
        RenderTexture.active = rt;
        var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
        RenderTexture.active = null;
        var full = Path.GetFullPath(outPath);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, tex.EncodeToPNG());
        Object.DestroyImmediate(go); Object.DestroyImmediate(tex); rt.Release();
        if (opened) EditorSceneManager.CloseScene(s, true);
        return full;
    }
}
