using UnityEngine;
using UnityEngine.UI;

// The paranoia bar (skill check style): a moth icon and a bar that fills with red as paranoia rises.
// Reads ParanoiaMeter.Normalized every frame, so nothing else has to call it.
// The moth flaps gently, a little faster the higher paranoia is.
public class ParanoiaBar : MonoBehaviour
{
    [SerializeField] ParanoiaMeter meter;
    [SerializeField] Image fill;
    [SerializeField] RectTransform moth;
    [Tooltip("How fast the bar catches up to the real value (fraction of the bar per second).")]
    [SerializeField] float fillSpeed = 1.5f;
    [SerializeField] float flapAmount = 0.08f;
    [SerializeField] float flapSpeed = 2.5f;
    [SerializeField] float bobPixels = 3f;

    float shown;
    float phase;
    Vector2 mothPos;

    void Start()
    {
        if (meter == null) meter = FindFirstObjectByType<ParanoiaMeter>();
        shown = meter != null ? meter.Normalized : 0f;
        if (moth != null) mothPos = moth.anchoredPosition;
        if (fill != null) fill.fillAmount = shown;
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (meter != null && fill != null)
        {
            shown = Mathf.MoveTowards(shown, Mathf.Clamp01(meter.Normalized), fillSpeed * dt);
            fill.fillAmount = shown;
        }
        if (moth != null)
        {
            phase += dt * flapSpeed * (1f + 1.5f * shown);
            float flap = 0.5f + 0.5f * Mathf.Sin(phase * 2f);
            moth.localScale = new Vector3(1f - flapAmount * flap, 1f, 1f);
            moth.anchoredPosition = mothPos + Vector2.up * Mathf.Sin(phase) * bobPixels;
        }
    }
}
