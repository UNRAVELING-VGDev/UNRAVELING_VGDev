using UnityEngine;

// Drives the hall monitor (firefly boss) model:
// - "Summon" every time its FireflyManager spawns a firefly (HallwayP1)
// - "Dash" while it's moving fast (Minigame 1 / 2 dashes)
// - "Idle" otherwise
// Put it on the HallMonitor object. The model (with ModelAnimator) goes underneath it as a child.
public class HallMonitorAnimation : MonoBehaviour
{
    [SerializeField] private ModelAnimator anim;
    [SerializeField] private FireflyManager fireflies;
    [Tooltip("Moving faster than this (m/s) plays Dash.")]
    [SerializeField] private float dashSpeed = 1f;

    private Vector3 lastPosition;
    private float smoothedSpeed;
    private float summonUntil;

    private void Awake()
    {
        if (anim == null) anim = GetComponentInChildren<ModelAnimator>();
        if (fireflies == null) fireflies = GetComponent<FireflyManager>();
        lastPosition = transform.position;
    }

    private void OnEnable()
    {
        if (fireflies != null) fireflies.Spawned += OnFireflySpawned;
    }

    private void OnDisable()
    {
        if (fireflies != null) fireflies.Spawned -= OnFireflySpawned;
    }

    private void OnFireflySpawned()
    {
        if (anim == null || !anim.Has("Summon")) return;
        anim.Play("Summon", 0.08f, true);
        summonUntil = Time.time + anim.Length("Summon");
    }

    private void Update()
    {
        if (anim == null || Time.deltaTime <= 0f) return;

        float moved = Vector3.Distance(transform.position, lastPosition);
        lastPosition = transform.position;
        // ignore teleports (Minigame 1 jumps the monitor to a new spot before each dash)
        float speed = moved > 3f ? 0f : moved / Time.deltaTime;
        smoothedSpeed = Mathf.Lerp(smoothedSpeed, speed, 1f - Mathf.Exp(-12f * Time.deltaTime));

        if (Time.time < summonUntil) return;
        anim.Play(smoothedSpeed > dashSpeed ? "Dash" : "Idle", 0.15f);
    }
}
