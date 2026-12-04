using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Fades the screen to black, loads a scene, then fades back in.
// No scene setup needed: the fader creates itself the first time it's used and survives scene loads.
// Usage: ScreenFader.FadeToScene("Class204");
// With hold: true, the screen stays black after loading until ScreenFader.Release() is called
// (used by CutsceneManager so the fade-in starts once the video is actually showing).
public class ScreenFader : MonoBehaviour
{
    public static float fadeDuration = 0.5f;   // seconds for each fade (out and in)
    private const float maxHoldTime = 5f;      // safety: never stay black longer than this waiting for Release()

    private static ScreenFader instance;

    private CanvasGroup group;
    private bool busy;
    private bool released;
    private string pendingScene;
    private bool pendingHold;

    public static bool IsFading => instance != null && instance.busy;

    public static void FadeToScene(string sceneName, bool hold = false, float blackTime = 0f)
    {
        ScreenFader f = GetOrCreate();
        if (f.busy)
        {
            // already transitioning: go to this scene instead, without fading in first
            f.pendingScene = sceneName;
            f.pendingHold = hold;
            return;
        }
        f.StartCoroutine(f.Run(sceneName, hold, blackTime));
    }

    public static void Release()
    {
        if (instance != null) instance.released = true;
    }

    private static ScreenFader GetOrCreate()
    {
        if (instance != null) return instance;

        GameObject go = new GameObject("ScreenFader");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ScreenFader>();

        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32767; // on top of every other UI

        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 0f;
        instance.group.blocksRaycasts = false;
        instance.group.interactable = false;

        GameObject black = new GameObject("Black");
        black.transform.SetParent(go.transform, false);
        Image img = black.AddComponent<Image>();
        img.color = Color.black;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        return instance;
    }

    private IEnumerator Run(string sceneName, bool hold, float blackTime)
    {
        busy = true;
        group.blocksRaycasts = true; // block clicks during the transition

        yield return FadeTo(1f, false);
        yield return new WaitForSecondsRealtime(blackTime);

        while (true)
        {
            if (pendingScene != null)
            {
                sceneName = pendingScene;
                hold = pendingHold;
                pendingScene = null;
            }

            released = false;
            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;

            float waited = 0f;
            while (hold && !released && pendingScene == null && waited < maxHoldTime)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (pendingScene != null) continue;

            yield return FadeTo(0f, true);
            if (pendingScene != null)
            {
                yield return FadeTo(1f, false);
                continue;
            }
            break;
        }

        group.blocksRaycasts = false;
        busy = false;
    }

    private IEnumerator FadeTo(float target, bool stopIfPending)
    {
        while (!Mathf.Approximately(group.alpha, target))
        {
            if (stopIfPending && pendingScene != null) yield break;
            // unscaled so it works while paused; capped so a slow loading frame doesn't skip the fade
            float dt = Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            group.alpha = Mathf.MoveTowards(group.alpha, target, dt / fadeDuration);
            yield return null;
        }
        group.alpha = target;
    }
}
