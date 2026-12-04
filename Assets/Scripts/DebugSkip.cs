#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// TEMP testing shortcut, editor only. Delete this file (and its .meta) when done.
public class DebugSkip : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        GameObject go = new GameObject("DebugSkip");
        DontDestroyOnLoad(go);
        go.AddComponent<DebugSkip>();
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null || !kb.f1Key.wasPressedThisFrame) return;

        string scene = SceneManager.GetActiveScene().name;
        if (scene == "HallwayP1")
        {
            ScreenFader.FadeToScene("HallwayP2");
        }
        else if (scene == "HallwayP2")
        {
            CentipedeBoss boss = FindFirstObjectByType<CentipedeBoss>();
            if (boss != null) boss.OnHit(boss.Health);
        }
    }
}
#endif
