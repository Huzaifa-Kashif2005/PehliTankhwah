using System;
using UnityEngine;

/// <summary>
/// Face life for the Meshy cast (Assets/Art/Characters/Cast): blinking, eye darts, looking at whoever is near,
/// eyelids that follow the eyes, and lip sync with visemes picked from the voice line's sound.
/// Works next to CastPerformance, which does the scene acting and opens the jaw by loudness:
/// this adds the mouth shapes on top, scaled by CastPerformance.Mouth.
/// Needs the ARKit and viseme blend shapes that Tools/blender/face_rig.py builds.
/// </summary>
[DisallowMultipleComponent, DefaultExecutionOrder(190)]
public sealed class CastFace : MonoBehaviour
{
    public SkinnedMeshRenderer face;
    [Tooltip("Pivots that turn the eyeballs. Their local +Z points out of the face at rest.")]
    public Transform eyeL, eyeR;
    public Transform head;
    [Tooltip("Who to look at. Left empty, the nearest other cast member's head within 6 m.")]
    public Transform focus;
    [Range(0, 1)] public float lipSyncStrength = 1f;

    CastPerformance performance;
    Quaternion restL, restR;
    int blinkL, blinkR, lookUpL, lookUpR, lookDownL, lookDownR;
    int[] visemes;
    float nextBlink, blinkStart = -9, blinkLength = .22f, nextDart, nextScan;
    Vector2 dart, gaze;
    readonly float[] spectrum = new float[256];
    readonly float[] weights = new float[V.Length];
    AudioSource voice;
    static readonly string[] V = { "viseme_PP", "viseme_FF", "viseme_TH", "viseme_DD", "viseme_kk", "viseme_CH", "viseme_SS",
                                   "viseme_nn", "viseme_RR", "viseme_aa", "viseme_E", "viseme_I", "viseme_O", "viseme_U" };
    System.Random rng;
    float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());

    int Shape(string n) => face ? face.sharedMesh.GetBlendShapeIndex(n) : -1;
    void Set(int i, float w) { if (i >= 0) face.SetBlendShapeWeight(i, Mathf.Clamp(w, 0, 100)); }

    void Awake()
    {
        rng = new System.Random(GetEntityId().GetHashCode());
        performance = GetComponent<CastPerformance>();
        if (!face) { enabled = false; return; }
        if (eyeL) restL = eyeL.localRotation;
        if (eyeR) restR = eyeR.localRotation;
        blinkL = Shape("eyeBlink_L"); blinkR = Shape("eyeBlink_R");
        lookUpL = Shape("eyeLookUp_L"); lookUpR = Shape("eyeLookUp_R");
        lookDownL = Shape("eyeLookDown_L"); lookDownR = Shape("eyeLookDown_R");
        visemes = Array.ConvertAll(V, Shape);
        nextBlink = Time.time + R(.8f, 2.5f);
    }

    void FindFocus()
    {
        nextScan = Time.time + 1.5f;
        if (!head) return;
        float best = 36f;
        foreach (var other in FindObjectsByType<CastFace>(FindObjectsSortMode.None))
        {
            if (other == this || !other.head || !other.isActiveAndEnabled) continue;
            float d = (other.head.position - head.position).sqrMagnitude;
            if (d < best) { best = d; focus = other.head; }
        }
    }

    float Lid(float t)
    {
        t /= blinkLength;
        if (t <= 0 || t >= 1) return 0;
        return 100f * Mathf.SmoothStep(0, 1, t < .38f ? t / .38f : (1 - t) / .62f);
    }

    void Aim(Transform eye, Quaternion rest, Vector2 offset)
    {
        if (!eye) return;
        var parentRot = eye.parent ? eye.parent.rotation : Quaternion.identity;
        var restWorld = parentRot * rest;
        var dir = Vector3.forward;
        if (focus && focus.gameObject.activeInHierarchy)
        {
            var to = Quaternion.Inverse(restWorld) * (focus.position + Vector3.up * .07f - eye.position);
            if (to.z > .3f) dir = Vector3.RotateTowards(Vector3.forward, to.normalized, 24 * Mathf.Deg2Rad, 0);
        }
        dir = (dir + new Vector3(offset.x, offset.y, 0)).normalized;
        var goal = rest * Quaternion.FromToRotation(Vector3.forward, dir);
        eye.localRotation = Quaternion.Slerp(eye.localRotation, goal, 1 - Mathf.Exp(-30 * Time.deltaTime));
        if (eye == eyeL) gaze = new Vector2(dir.x, dir.y);
    }

    void LateUpdate()
    {
        float now = Time.time, dt = Time.deltaTime;
        if (dt <= 0) return;
        if (!focus && now >= nextScan) FindFocus();
        if (now >= nextDart)
        {
            nextDart = now + R(.35f, 1.6f);
            dart = new Vector2(R(-.03f, .03f), R(-.02f, .02f));
        }
        Aim(eyeL, restL, dart);
        Aim(eyeR, restR, dart);

        // Blinks, sometimes doubled; lids follow where the eyes point.
        if (now >= nextBlink)
        {
            blinkStart = now; blinkLength = R(.18f, .28f);
            nextBlink = now + (rng.NextDouble() < .12 ? blinkLength + .08f : R(2.2f, 5.8f));
        }
        float lid = Lid(now - blinkStart);
        Set(blinkL, lid); Set(blinkR, Lid(now - blinkStart - .008f));
        float up = Mathf.Clamp01(gaze.y * 4) * 60, down = Mathf.Clamp01(-gaze.y * 4) * 60;
        Set(lookUpL, up); Set(lookUpR, up); Set(lookDownL, down); Set(lookDownR, down);

        LipSync(dt);
    }

    // Visemes from the voice: loudness comes from CastPerformance; the spectrum picks the shape.
    void LipSync(float dt)
    {
        float open = performance && performance.Speaking ? performance.Mouth / 60f : 0f;
        Array.Clear(weights, 0, weights.Length);
        if (open > .02f)
        {
            if (!voice || !voice.isPlaying) voice = FindVoice();
            float low = 0, mid = 0, high = 0;
            if (voice)
            {
                voice.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
                for (int i = 1; i < 8; i++) low += spectrum[i];        // ~90-700 Hz: rounded vowels
                for (int i = 8; i < 30; i++) mid += spectrum[i];       // ~0.7-2.6 kHz: open and front vowels
                for (int i = 30; i < 120; i++) high += spectrum[i];    // ~2.6-10 kHz: s, sh, f, t
            }
            float sum = low + mid + high + 1e-6f;
            low /= sum; mid /= sum; high /= sum;
            float o = Mathf.Clamp01(open);
            if (high > .45f) { weights[6] = o * 1.1f; weights[5] = o * .3f; }                   // SS, CH
            else if (low > .6f) { weights[12] = o * .9f; weights[13] = o * .5f; }               // O, U
            else if (mid > .5f) { weights[10] = o * .7f; weights[9] = o * .6f; weights[11] = o * .3f; } // E, aa, I
            else { weights[9] = o; weights[3] = o * .3f; }                                       // aa, DD
        }
        else if (performance && performance.Speaking)
        {
            weights[0] = .6f;   // a pause inside a line: lips meet, as on m, b and p
        }
        float k = 1 - Mathf.Exp(-24 * dt);
        for (int i = 0; i < visemes.Length; i++)
        {
            if (visemes[i] < 0) continue;
            float cur = face.GetBlendShapeWeight(visemes[i]);
            Set(visemes[i], Mathf.Lerp(cur, weights[i] * 100 * lipSyncStrength, k));
        }
    }

    AudioSource FindVoice()
    {
        foreach (var src in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
            if (src.isPlaying && src.clip && src.clip.name.StartsWith("VO_", StringComparison.Ordinal)) return src;
        return null;
    }
}
