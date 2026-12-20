using UnityEngine;

/// <summary>
/// Picks what a cast member's body does in this scene: a clip from Cast.controller (Idle, Chair_Sit_Idle_M,
/// Talk_with_Hands_Open, KneelCry ...). Optional follow-on clips play in order, each after the previous one ends
/// or after a set time. Starts at a random point in looping clips so two people never breathe in step.
/// </summary>
[DisallowMultipleComponent]
public sealed class CastPose : MonoBehaviour
{
    public string state = "Idle";
    [Tooltip("Clips to play after the first one, in order.")]
    public string[] then = new string[0];
    [Tooltip("Seconds before moving to the next clip; 0 waits for the clip to finish.")]
    public float[] after = new float[0];
    public float speed = 1f;
    public float crossFade = 0.35f;
    Animator animator;
    int step;
    float timer;

    void OnEnable()
    {
        animator = GetComponentInChildren<Animator>();
        if (!animator) { enabled = false; return; }
        animator.speed = speed;
        step = -1; timer = 0;
        Play(state, true);
    }

    void Play(string s, bool randomStart)
    {
        int hash = Animator.StringToHash(s);
        if (!animator.HasState(0, hash)) { Debug.LogWarning($"{name}: no animation state '{s}'"); return; }
        if (randomStart) animator.Play(hash, 0, Random.value * 0.7f);
        else animator.CrossFadeInFixedTime(hash, crossFade);
    }

    void Update()
    {
        if (then == null || step + 1 >= then.Length) return;
        timer += Time.deltaTime;
        float wait = step + 1 < after.Length ? after[step + 1] : 0;
        var info = animator.GetCurrentAnimatorStateInfo(0);
        bool done = wait > 0 ? timer >= wait : (!animator.IsInTransition(0) && info.normalizedTime >= 0.98f && !info.loop);
        if (done) { step++; timer = 0; Play(then[step], false); }
    }

    /// <summary>For timelines and scene scripts: switch clip now.</summary>
    public void Go(string s) => Play(s, false);
}
