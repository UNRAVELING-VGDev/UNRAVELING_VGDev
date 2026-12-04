#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Tools > Set Up Pause Menu
// Turns Class204's pause menu into Assets/Prefab/PauseMenu.prefab (with its own canvas) and puts it in every
// gameplay scene, adding an EventSystem where a scene has none so the buttons can be clicked.
// Safe to run more than once.
public static class SetupPauseMenu
{
    const string SourceScene = "Assets/Scenes/Class204.unity";
    const string PrefabPath = "Assets/Prefab/PauseMenu.prefab";
    static readonly string[] Scenes =
    {
        "Assets/Scenes/Class204.unity",
        "Assets/Scenes/Hallway/HallwayP1.unity",
        "Assets/Scenes/Hallway/HallwayP2.unity",
        "Assets/Scenes/Hallway/Minigame1.unity",
        "Assets/Scenes/Hallway/Minigame2.unity",
        "Assets/Scenes/Hallway/Minigame3.unity",
        "Assets/Scenes/Library.unity",
    };

    [MenuItem("Tools/Set Up Pause Menu")]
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
            foreach (string path in Scenes) AddToScene(path, prefab);
            Debug.Log($"Set Up Pause Menu: {PrefabPath} is in {Scenes.Length} scenes.");
        }
        finally
        {
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    // copies Class204's "Pause Menu" under a canvas of its own, so it works in scenes without a UI canvas
    static GameObject BuildPrefab()
    {
        EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Single);
        Pause_Menu source = Object.FindFirstObjectByType<Pause_Menu>(FindObjectsInactive.Include);
        if (source == null)
        {
            Debug.LogError("Set Up Pause Menu: no Pause_Menu in Class204.");
            return null;
        }

        var root = new GameObject("PauseMenu", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = root.AddComponent<CanvasScaler>();
        CanvasScaler sourceScaler = source.GetComponentInParent<CanvasScaler>(true);
        if (sourceScaler != null) EditorUtility.CopySerialized(sourceScaler, scaler);
        root.AddComponent<GraphicRaycaster>();

        GameObject menu = Object.Instantiate(source.gameObject, root.transform, false);
        menu.name = source.gameObject.name;
        menu.SetActive(true);

        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        return prefab;
    }

    static void AddToScene(string path, GameObject prefab)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        // remove any pause menu that isn't this prefab (Class204's original), then add the prefab once
        bool hasPrefab = false;
        foreach (Pause_Menu menu in Object.FindObjectsByType<Pause_Menu>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            GameObject instanceRoot = PrefabUtility.GetOutermostPrefabInstanceRoot(menu.gameObject);
            if (instanceRoot != null && PrefabUtility.GetCorrespondingObjectFromSource(instanceRoot) == prefab)
                hasPrefab = true;
            else
                Object.DestroyImmediate(menu.gameObject);
        }
        if (!hasPrefab) PrefabUtility.InstantiatePrefab(prefab, scene);

        if (Object.FindFirstObjectByType<EventSystem>(FindObjectsInactive.Include) == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
#endif
