#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class SetupCutsceneSkip
{
    const string SourceScene = "Assets/Scenes/Credits.unity";
    const string TargetScene = "Assets/Scenes/Cutscenes.unity";
    const string RootName = "SkipUI";

    [MenuItem("Tools/Set Up Cutscene Skip")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Scene target = EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);
            CutsceneManager manager = Object.FindFirstObjectByType<CutsceneManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                Debug.LogError("Set Up Cutscene Skip: no CutsceneManager in the Cutscenes scene.");
                return;
            }
            foreach (GameObject existing in target.GetRootGameObjects())
                if (existing.name == RootName) Object.DestroyImmediate(existing);

            Scene source = EditorSceneManager.OpenScene(SourceScene, OpenSceneMode.Additive);
            CreditsScroller scroller = Object.FindFirstObjectByType<CreditsScroller>(FindObjectsInactive.Include);
            var scrollerData = scroller != null ? new SerializedObject(scroller) : null;
            Image butterfly = scrollerData?.FindProperty("skipProgressImage").objectReferenceValue as Image;
            GameObject prompt = scrollerData?.FindProperty("skipPromptUI").objectReferenceValue as GameObject;
            if (butterfly == null)
            {
                Debug.LogError("Set Up Cutscene Skip: the Credits scene's CreditsScroller has no skip progress image.");
                EditorSceneManager.CloseScene(source, true);
                return;
            }

            var root = new GameObject(RootName, typeof(RectTransform));
            SceneManager.MoveGameObjectToScene(root, target);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = root.AddComponent<CanvasScaler>();
            CanvasScaler sourceScaler = butterfly.GetComponentInParent<CanvasScaler>(true);
            if (sourceScaler != null) EditorUtility.CopySerialized(sourceScaler, scaler);

            Image copy = Object.Instantiate(butterfly.gameObject, root.transform, false).GetComponent<Image>();
            copy.name = "SkipButterfly";
            copy.fillAmount = 0f;
            copy.raycastTarget = false;
            Graphic text = null;
            if (prompt != null)
            {
                GameObject textObject = Object.Instantiate(prompt, root.transform, false);
                textObject.name = "SkipText";
                text = textObject.GetComponent<Graphic>();
                text.color = Color.black;
            }

            EditorSceneManager.CloseScene(source, true);

            var managerData = new SerializedObject(manager);
            managerData.FindProperty("skipProgressImage").objectReferenceValue = copy;
            managerData.FindProperty("skipPrompt").objectReferenceValue = text;
            managerData.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(target);
            EditorSceneManager.SaveScene(target);
            Debug.Log("Set Up Cutscene Skip: copied the Credits skip butterfly into the Cutscenes scene.");
        }
        finally
        {
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }
}
#endif
