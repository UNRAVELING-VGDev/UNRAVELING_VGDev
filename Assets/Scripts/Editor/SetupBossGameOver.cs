#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Set Up Boss Game Over
// Copies Class204's game over screen into Assets/Prefab/GameOverMenu.prefab (with its own canvas) and adds it,
// plus a BossFightLoseState, to HallwayP2 so filling the paranoia bar in the boss fight ends in a game over.
// Class204 keeps its own game over screen. Safe to run more than once.
public static class SetupBossGameOver
{
    const string SourceScene = "Assets/Scenes/Class204.unity";
    const string TargetScene = "Assets/Scenes/Hallway/HallwayP2.unity";
    const string PrefabPath = "Assets/Prefab/GameOverMenu.prefab";

    [MenuItem("Tools/Set Up Boss Game Over")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                prefab = BuildPrefab();
                if (prefab == null) return;
            }

            var scene = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            if (Object.FindFirstObjectByType<GameOverMenu>(FindObjectsInactive.Include) == null)
                PrefabUtility.InstantiatePrefab(prefab, scene);
            if (Object.FindFirstObjectByType<BossFightLoseState>(FindObjectsInactive.Include) == null)
                new GameObject("BossFightLoseState", typeof(BossFightLoseState));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"Set Up Boss Game Over: {PrefabPath} and a BossFightLoseState are in HallwayP2.");
        }
        finally
        {
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    static GameObject BuildPrefab()
    {
        EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        GameOverMenu source = Object.FindFirstObjectByType<GameOverMenu>(FindObjectsInactive.Include);
        GameObject sourcePanel = source != null
            ? new SerializedObject(source).FindProperty("menuPanel").objectReferenceValue as GameObject
            : null;
        if (sourcePanel == null)
        {
            Debug.LogError("Set Up Boss Game Over: no GameOverMenu with a menu panel in Class204.");
            return null;
        }

        var root = new GameObject("GameOverMenu", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90; // under the pause menu (100)
        var scaler = root.AddComponent<CanvasScaler>();
        CanvasScaler sourceScaler = source.GetComponentInParent<CanvasScaler>(true);
        if (sourceScaler != null) EditorUtility.CopySerialized(sourceScaler, scaler);
        root.AddComponent<GraphicRaycaster>();

        GameObject panel = Object.Instantiate(sourcePanel, root.transform, false);
        panel.name = sourcePanel.name;

        var menu = root.AddComponent<GameOverMenu>();
        EditorUtility.CopySerialized(source, menu);
        var menuData = new SerializedObject(menu);
        menuData.FindProperty("menuPanel").objectReferenceValue = panel;
        menuData.ApplyModifiedPropertiesWithoutUndo();

        // the buttons still point at Class204's GameOverMenu; point them at the copy
        foreach (Button button in panel.GetComponentsInChildren<Button>(true))
        {
            var data = new SerializedObject(button);
            SerializedProperty calls = data.FindProperty("m_OnClick.m_PersistentCalls.m_Calls");
            for (int i = 0; i < calls.arraySize; i++)
            {
                SerializedProperty target = calls.GetArrayElementAtIndex(i).FindPropertyRelative("m_Target");
                if (target.objectReferenceValue == source)
                    target.objectReferenceValue = menu;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }
}
#endif
