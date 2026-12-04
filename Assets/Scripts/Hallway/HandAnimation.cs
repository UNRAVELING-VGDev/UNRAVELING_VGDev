using UnityEngine;

// Animates the L2 monster hand (Assets/Characters/Hand/Hand.fbx).
// - Plays "Inspect" once when the level starts, then "Idle".
// - P1: plays "Swat" every time HandController swats.
// - P2: plays "Beam" when LightBeamAdjustment starts firing and holds it while the beam is on.
// - Blinks the eye in the palm (the "Open Eye" blend shape) and opens it wide while firing.
// Tools > Set Up L2 Hand adds and wires this; nothing needs to be set by hand.
public class HandAnimation : MonoBehaviour
{
    [SerializeField] ModelAnimator model;
    [SerializeField] HandController swatter;
    [SerializeField] LightBeamAdjustment beam;

    [Header("Eye")]
    [SerializeField] SkinnedMeshRenderer skin;
    [SerializeField] string eyeShape = "Open Eye";
    [SerializeField, Range(0f, 100f)] float eyeOpen = 70f;
    [SerializeField, Range(0f, 100f)] float eyeWide = 100f;
    [SerializeField] Vector2 blinkEvery = new Vector2(2.5f, 6f);
    [SerializeField] float blinkTime = 0.18f;
    [Tooltip("Optional small light at the eye; brighter while the beam fires.")]
    [SerializeField] Light eyeLight;
    [SerializeField] float eyeLightIdle = 0.6f;
    [SerializeField] float eyeLightFiring = 4f;

    int eyeIndex = -1;
    float eyeWeight;
    float nextBlink;
    float blinkStart = -10f;
    bool inspecting;
    bool firing;
    float busyUntil;

    void Start()
    {
        if (model == null) model = GetComponentInChildren<ModelAnimator>();
        if (skin == null) skin = GetComponentInChildren<SkinnedMeshRenderer>();
        if (skin != null && skin.sharedMesh != null) eyeIndex = skin.sharedMesh.GetBlendShapeIndex(eyeShape);
        eyeWeight = eyeOpen;

        if (model != null && model.Has("Inspect"))
        {
            model.Play("Inspect", 0f, true);
            inspecting = true;
        }
        if (swatter != null) swatter.Swatted += OnSwat;
        nextBlink = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
    }

    void OnDestroy()
    {
        if (swatter != null) swatter.Swatted -= OnSwat;
    }

    void OnSwat()
    {
        if (model == null || !model.Has("Swat")) return;
        inspecting = false;
        model.Play("Swat", 0.05f, true);
        busyUntil = Time.time + model.Length("Swat");
    }

    void Update()
    {
        if (model != null)
        {
            bool nowFiring = beam != null && beam.IsFiring;
            if (nowFiring && !firing && model.Has("Beam"))
            {
                inspecting = false;
                model.Play("Beam", 0.1f, true);
            }
            firing = nowFiring;

            if (!firing)
            {
                if (inspecting && model.IsFinished("Inspect")) inspecting = false;
                if (!inspecting && Time.time >= busyUntil) model.Play("Idle", 0.3f);
            }
        }
        UpdateEye();
    }

    void UpdateEye()
    {
        float target = firing ? eyeWide : eyeOpen;
        if (!firing && Time.time >= nextBlink)
        {
            blinkStart = Time.time;
            nextBlink = Time.time + Random.Range(blinkEvery.x, blinkEvery.y);
        }
        float b = (Time.time - blinkStart) / Mathf.Max(0.01f, blinkTime);
        if (b >= 0f && b <= 1f)
            target *= Mathf.Abs(b * 2f - 1f);   // closes then reopens
        eyeWeight = Mathf.MoveTowards(eyeWeight, target, 900f * Time.deltaTime);
        if (eyeIndex >= 0) skin.SetBlendShapeWeight(eyeIndex, eyeWeight);

        if (eyeLight != null)
        {
            float lit = Mathf.Lerp(eyeLightIdle, eyeLightFiring, firing ? 1f : 0f) * (eyeWeight / 100f);
            eyeLight.intensity = Mathf.MoveTowards(eyeLight.intensity, lit, 20f * Time.deltaTime);
        }
    }
}
