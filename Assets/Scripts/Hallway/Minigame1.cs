using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using System.Collections;

public class Minigame1 : MonoBehaviour {
    [SerializeField] float duration = 30f;
    public float speed = 5f;
    public float dashDistance = 20f;
    public float delay = 1f; 
    public float warningDelay = 1f;
    public float overshoot = 6f;
    [SerializeField] Transform center;
    [SerializeField] float spawnRadius = 8f;
    [SerializeField] Transform player;
    [Tooltip("Paranoia added when a dash hits the player. The bar holds 100 in level 2, so this is % of health.")]
    [Min(0f)] [SerializeField] float paranoiaPerHit = 15f;

    [Header("Smoothing")]
    [Tooltip("Seconds it takes to grow in after appearing (part of the warning delay).")]
    [SerializeField] float appearTime = 0.6f;
    [Tooltip("Seconds it takes to shrink away after a dash.")]
    [SerializeField] float vanishTime = 0.35f;
    [Tooltip("Dashes stop this far inside the spawn circle so it never flies into the walls.")]
    [SerializeField] float wallMargin = 1f;

    [Header("Finish")]
    [SerializeField] int dashesToFinish = 8;              
    [SerializeField] string returnScene = "HallwayP1";  
    [SerializeField] float returnDelay = 1f;             

    private Vector3 startPos;
    private Vector3 endPos;
    private Quaternion startRot;
    private float timer = 0f;
    private bool started = false;
    private bool finished = false;
    private bool visible = true;
    private int dashCount = 0;
    private Renderer[] renderers;
    private DuckController duck;
    private Vector3 baseScale;
    protected bool hasHit = false;

    public int DashCount => dashCount;


    void Start() {
        startPos = transform.position;
        startRot = transform.rotation;
        baseScale = transform.localScale;
        endPos = startPos + Vector3.back * dashDistance;
        if (player == null) {
            Debug.LogWarning("Minigame1: no player assigned!", this);
        } else {
            duck = player.GetComponent<DuckController>();
        }
        renderers = GetComponentsInChildren<Renderer>();
        SetVisible(false);
    }

    //start the minigame by calling this
    public void StartMinigame() {
        StopAllCoroutines();
        started = true;
        finished = false;
        timer = 0f;
        dashCount = 0;
        transform.position = startPos;
        transform.rotation = startRot;
        StartCoroutine(DashLoop());
    }

    void Update() {
        if (finished) {
            return;   //don't restart once the minigame is over
        }

        if (!started) {
            StartMinigame();
            return;
        }

        timer += Time.deltaTime;
        if (duration > 0f && timer >= duration) {
            FinishMinigame();
        }
    }

    IEnumerator DashLoop() {
        while (true) {
            Teleport();
            float grow = Mathf.Min(appearTime, warningDelay);
            yield return ScaleTo(1f, grow, true);
            if (warningDelay > grow)
                yield return new WaitForSeconds(warningDelay - grow);
            AudioManager.instance.setGlobalParameter("hall monitor evolution", 0);
            AudioManager.instance.playOneShotAttached("hall_monitor_dash", gameObject);
            yield return MoveTo(GetDashTarget());
            yield return ScaleTo(0f, vanishTime, false);
            SetVisible(false);

            dashCount++;
            if (dashesToFinish > 0 && dashCount >= dashesToFinish) {
                FinishMinigame();
                yield break;
            }

            yield return new WaitForSeconds(delay);
        }
    }

    //ends the minigame and returns to the hallway
    void FinishMinigame() {
        if (finished) {
            return;
        }
        finished = true;
        started = false;
        StopAllCoroutines();
        transform.position = startPos;
        transform.rotation = startRot;
        transform.localScale = baseScale;
        SetVisible(false);
        Debug.Log($"minigame over after {dashCount} dashes");
        StartCoroutine(ReturnToHallway());
    }

    IEnumerator ReturnToHallway() {
        yield return new WaitForSeconds(returnDelay);
        SceneManager.LoadScene(returnScene);
    }

    // eases in and out of the dash instead of starting and stopping at full speed
    protected virtual IEnumerator MoveTo(Vector3 target) {
        hasHit = false;
        Vector3 from = transform.position;
        float duration = Vector3.Distance(from, target) / Mathf.Max(0.01f, speed) * 1.3f;
        float t = 0f;
        while (t < 1f && duration > 0f) {
            t = Mathf.Min(1f, t + Time.deltaTime / duration);
            float eased = t * t * (3f - 2f * t);
            transform.position = Vector3.LerpUnclamped(from, target, eased);
            yield return null;
        }
        transform.position = target;
    }

    // grows in from nothing (or shrinks away) so the monitor doesn't pop in and out
    IEnumerator ScaleTo(float amount, float time, bool facePlayer) {
        Vector3 from = transform.localScale;
        Vector3 to = baseScale * amount;
        float t = 0f;
        while (t < 1f && time > 0f) {
            t = Mathf.Min(1f, t + Time.deltaTime / time);
            float eased = amount > 0f ? 1f - (1f - t) * (1f - t) : t * t;
            transform.localScale = Vector3.LerpUnclamped(from, to, eased);
            if (facePlayer && player != null)
                FaceTarget(player.position);
            yield return null;
        }
        transform.localScale = to;
    }

    protected virtual void Teleport()
    {
        Vector3 c = center != null ? center.position : startPos;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        //teleport somewhere on circumference of a circle around the center
        transform.position = new Vector3(c.x + Mathf.Cos(angle) * spawnRadius, startPos.y, c.z + Mathf.Sin(angle) * spawnRadius);
        if (player != null)
        {
            FaceTarget(player.position);    
        }
        transform.localScale = baseScale * 0.01f;
        SetVisible(true);
    }

    void SetVisible(bool value)
    {
        visible = value;
        if (renderers == null)
        {
            return;
        }
        foreach (Renderer r in renderers)
        {
            r.enabled = value;
        }
    }

    void FaceTarget(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }

    Vector3 GetDashTarget()
    {
        Vector3 p = player.position;
        Vector3 flat = new Vector3(p.x, transform.position.y, p.z);
        Vector3 dir = (flat - transform.position).normalized;
        Vector3 target = flat + dir * overshoot;
        // keep the dash inside the spawn circle so it never ends inside a wall
        Vector3 c = center != null ? center.position : startPos;
        Vector3 offset = new Vector3(target.x - c.x, 0f, target.z - c.z);
        float maxRadius = Mathf.Max(1f, spawnRadius - wallMargin);
        if (offset.magnitude > maxRadius)
            target = new Vector3(c.x, target.y, c.z) + offset.normalized * maxRadius;
        return target;
    }

    //not in use currently
    protected virtual IEnumerator TurnAround() {
        Quaternion target = transform.rotation * Quaternion.Euler(0f, 180f, 0f);
        while (transform.rotation != target) {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 360f* Time.deltaTime);
            yield return null;
        }
    }

    void OnTriggerStay(Collider other)
    {
        //made it only trigger during the minigame
        if (!started || hasHit || !visible) {
            return;
        }

        if (player != null && other.transform.IsChildOf(player)) {
            // ducking only lowers the camera, so the dash passes over a ducking player here
            if (duck != null && duck.IsDucking) {
                return;
            }
            hasHit = true;
            Debug.Log("hallmonitor: hit (minigame1)"+timer);
            ParanoiaMeter paranoia = FindFirstObjectByType<ParanoiaMeter>();
            if (paranoia != null) paranoia.Hurt(paranoiaPerHit);
        }
    }
}