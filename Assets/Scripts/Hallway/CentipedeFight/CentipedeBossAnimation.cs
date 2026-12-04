using UnityEngine;

// Drives the centipede boss model from the boss's existing attack scripts:
// plays "Pullback", "Whip" or "Acid" when that attack starts, "Crawl" while moving, "Idle" otherwise.
// Put it on the CentipedeBoss object. The model (with ModelAnimator) goes underneath it as a child.
public class CentipedeBossAnimation : MonoBehaviour
{
    [SerializeField] private ModelAnimator anim;
    [SerializeField] private PullbackAttack pullback;
    [SerializeField] private WhipAttack whip;
    [SerializeField] private AcidAttack acid;
    [Tooltip("Moving faster than this (m/s) plays Crawl.")]
    [SerializeField] private float crawlSpeed = 1f;
    [Tooltip("When the spin follows straight after a lunge, the wind-up is shorter, so the clip starts this far in (seconds).")]
    [SerializeField] private float followupSkip = 0.65f;

    private bool wasPullback, wasWhip, wasAcid;
    private float pullbackEndedAt = -10f;
    private Vector3 lastPosition;
    private float smoothedSpeed;

    private void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<ModelAnimator>();
        if (pullback == null) pullback = GetComponent<PullbackAttack>();
        if (whip == null) whip = GetComponent<WhipAttack>();
        if (acid == null) acid = GetComponent<AcidAttack>();
        lastPosition = transform.position;
    }

    private void Update()
    {
        if (anim == null || Time.deltaTime <= 0f) return;

        bool p = pullback != null && pullback.IsPlaying;
        bool w = whip != null && whip.IsPlaying;
        bool a = acid != null && acid.IsPlaying;

        if (p && !wasPullback) anim.Play("Pullback", 0.1f, true);
        if (!p && wasPullback) pullbackEndedAt = Time.time;
        if (w && !wasWhip)
        {
            bool followup = Time.time - pullbackEndedAt < 0.6f;
            anim.Play("Whip", 0.1f, true, followup ? followupSkip : 0f);
        }
        if (a && !wasAcid) anim.Play("Acid", 0.1f, true);

        wasPullback = p; wasWhip = w; wasAcid = a;

        float speed = Vector3.Distance(transform.position, lastPosition) / Time.deltaTime;
        lastPosition = transform.position;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-8f * Time.deltaTime));

        if (!p && !w && !a)
            anim.Play(smoothedSpeed > crawlSpeed ? "Crawl" : "Idle", 0.2f);
    }
}
