#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Set Up Level 2 Damage
// Gives HallwayP1, Minigame1 and Minigame2 the boss fight's health setup: a paranoia meter (100, 0.5/s regen) and
// heartbeat on the player, the paranoia bar (copied from HallwayP2 into Assets/Prefab/ParanoiaBar.prefab),
// the game over screen, and a ParanoiaLoseState that stops the scene when the bar fills.
// Safe to run more than once.
public static class SetupLevel2Damage
{
    const string SourceScene = "Assets/Scenes/Hallway/HallwayP2.unity";
    const string BarPrefabPath = "Assets/Prefab/ParanoiaBar.prefab";
    const string GameOverPrefabPath = "Assets/Prefab/GameOverMenu.prefab";
    static readonly string[] Scenes =
    {
        "Assets/Scenes/Hallway/HallwayP1.unity",
        "Assets/Scenes/Hallway/Minigame1.unity",
        "Assets/Scenes/Hallway/Minigame2.unity",
    };

    // scripts that keep the scene going; switched off when the player loses
    static readonly System.Type[] StopOnLose =
    {
        typeof(Minigame1), typeof(MinigameFireflyManager), typeof(FireflyManager), typeof(MinigameManager),
        typeof(HandController), typeof(ContinuousMovement), typeof(MinigameMovement), typeof(MouseLook360),
        typeof(MinigameMouseLook), typeof(DuckController), typeof(WalkCameraBob),
    };

    [MenuItem("Tools/Set Up Level 2 Damage")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            GameObject gameOver = AssetDatabase.LoadAssetAtPath<GameObject>(GameOverPrefabPath);
            if (gameOver == null)
            {
                Debug.LogError($"Set Up Level 2 Damage: {GameOverPrefabPath} is missing. Run Tools > Set Up Boss Game Over first.");
                return;
            }
            GameObject bar = AssetDatabase.LoadAssetAtPath<GameObject>(BarPrefabPath);
            if (bar == null)
            {
                bar = BuildBarPrefab();
                if (bar == null) return;
            }
            foreach (string path in Scenes) SetUpScene(path, bar, gameOver);
            Debug.Log($"Set Up Level 2 Damage: done for {Scenes.Length} scenes.");
        }
        finally
        {
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    // copies HallwayP2's paranoia bar under a canvas of its own
    static GameObject BuildBarPrefab()
    {
        EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        ParanoiaUI source = Object.FindFirstObjectByType<ParanoiaUI>(FindObjectsInactive.Include);
        if (source == null)
        {
            Debug.LogError("Set Up Level 2 Damage: no ParanoiaUI in HallwayP2.");
            return null;
        }

        var root = new GameObject("ParanoiaBar", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 80; // under the game over (90) and pause (100) menus
        var scaler = root.AddComponent<CanvasScaler>();
        CanvasScaler sourceScaler = source.GetComponentInParent<CanvasScaler>(true);
        if (sourceScaler != null) EditorUtility.CopySerialized(sourceScaler, scaler);

        GameObject ui = Object.Instantiate(source.gameObject, root.transform, false);
        ui.name = source.gameObject.name;
        ui.SetActive(true);
        ui.GetComponent<ParanoiaUI>().paranoiaMeter = null;

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BarPrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void SetUpScene(string path, GameObject barPrefab, GameObject gameOverPrefab)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        Transform player = FindPlayer();
        if (player == null)
        {
            Debug.LogError($"Set Up Level 2 Damage: couldn't find the player in {path}, skipped.");
            return;
        }

        ParanoiaMeter meter = player.GetComponent<ParanoiaMeter>();
        if (meter == null) meter = player.gameObject.AddComponent<ParanoiaMeter>();
        meter.maxParanoia = 100f;
        meter.recoveryPerSecond = 0.5f;
        meter.carryOver = true;
        if (player.GetComponent<HeartbeatPlayer>() == null) player.gameObject.AddComponent<HeartbeatPlayer>();

        ParanoiaUI ui = Object.FindFirstObjectByType<ParanoiaUI>(FindObjectsInactive.Include);
        if (ui == null)
            ui = ((GameObject)PrefabUtility.InstantiatePrefab(barPrefab, scene)).GetComponentInChildren<ParanoiaUI>(true);
        ui.paranoiaMeter = meter;
        meter.paranoiaUI = ui;
        PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
        EditorUtility.SetDirty(meter);

        if (Object.FindFirstObjectByType<GameOverMenu>(FindObjectsInactive.Include) == null)
            PrefabUtility.InstantiatePrefab(gameOverPrefab, scene);

        ParanoiaLoseState lose = Object.FindFirstObjectByType<ParanoiaLoseState>(FindObjectsInactive.Include);
        if (lose == null) lose = new GameObject("ParanoiaLoseState").AddComponent<ParanoiaLoseState>();
        MonoBehaviour[] stop = StopOnLose
            .SelectMany(type => Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None))
            .Cast<MonoBehaviour>()
            .Where(behaviour => behaviour.enabled)
            .ToArray();
        var loseData = new SerializedObject(lose);
        loseData.FindProperty("paranoia").objectReferenceValue = meter;
        SerializedProperty list = loseData.FindProperty("stopOnLose");
        list.arraySize = stop.Length;
        for (int i = 0; i < stop.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = stop[i];
        loseData.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Set Up Level 2 Damage: {path}: meter on '{player.name}', stops {stop.Length} scripts on lose.");
    }

    // HallwayP1's MinigameManager or the active hall monitor in a minigame knows the player
    static Transform FindPlayer()
    {
        Object owner = Object.FindFirstObjectByType<MinigameManager>();
        if (owner == null)
            owner = Object.FindObjectsByType<Minigame1>(FindObjectsSortMode.None).FirstOrDefault(m => m.enabled);
        return owner != null
            ? new SerializedObject(owner).FindProperty("player").objectReferenceValue as Transform
            : null;
    }
}
#endif
