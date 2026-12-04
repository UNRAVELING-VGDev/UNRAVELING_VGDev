#if UNITY_EDITOR
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// TEMP testing shortcut, editor only. Delete this file (and its .meta) when done.
// F1 steps through level 2: HallwayP1 -> Minigame1 -> HallwayP1 -> Minigame2 -> HallwayP2 -> beat the boss.
public class DebugSkip : MonoBehaviour
{
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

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

        switch (SceneManager.GetActiveScene().name)
        {
            case "HallwayP1":
                EnterNextCheckpoint();
                break;

            case "Minigame1":
            case "Minigame2":
                foreach (Minigame1 minigame in FindObjectsByType<Minigame1>(FindObjectsSortMode.None))
                    if (minigame.enabled)
                        typeof(Minigame1).GetMethod("FinishMinigame", Private).Invoke(minigame, null);
                break;

            case "HallwayP2":
                CentipedeBoss boss = FindFirstObjectByType<CentipedeBoss>();
                if (boss != null) boss.OnHit(boss.Health);
                break;
        }
    }

    // does what MinigameManager.Update does when the player walks into the next checkpoint
    static void EnterNextCheckpoint()
    {
        MinigameManager manager = FindFirstObjectByType<MinigameManager>();
        if (manager == null) return;

        System.Type type = typeof(MinigameManager);
        int next = (int)type.GetField("nextIndex", Private).GetValue(null);
        var checkpoints = (MinigameManager.Checkpoint[])type.GetField("checkpoints", Private).GetValue(manager);
        if (next >= checkpoints.Length) return;

        Transform player = (Transform)type.GetField("player", Private).GetValue(manager);
        type.GetField("savedPosition", Private).SetValue(null, player.position);
        type.GetField("hasSavedPosition", Private).SetValue(null, true);
        type.GetField("nextIndex", Private).SetValue(null, next + 1);
        SceneManager.LoadScene(checkpoints[next].sceneName);
    }
}
#endif
