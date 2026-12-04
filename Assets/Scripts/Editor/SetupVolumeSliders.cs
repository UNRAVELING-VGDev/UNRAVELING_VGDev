#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Tools > Set Up Volume Sliders
// Adds Music and SFX volume sliders (VolumeSlider) to the Settings panel in MainMenu.
// Safe to run more than once: existing rows are replaced.
public static class SetupVolumeSliders
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";

    [MenuItem("Tools/Set Up Volume Sliders")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            Transform panel = null;
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "SettingsPanel") panel = t;
            if (panel == null)
            {
                Debug.LogError("Set Up Volume Sliders: no SettingsPanel in MainMenu.");
                return;
            }

            TextMeshProUGUI style = panel.GetComponentInChildren<TextMeshProUGUI>(true);
            AddRow(panel, "Music", "MUSIC", new Vector2(0f, 40f), style);
            AddRow(panel, "SFX", "SFX", new Vector2(0f, -40f), style);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("Set Up Volume Sliders: added Music and SFX sliders to SettingsPanel in MainMenu.");
        }
        finally
        {
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
    }

    static void AddRow(Transform panel, string bus, string label, Vector2 position, TextMeshProUGUI style)
    {
        string rowName = bus + " Volume";
        Transform old = panel.Find(rowName);
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var row = new GameObject(rowName, typeof(RectTransform));
        var rowRect = (RectTransform)row.transform;
        rowRect.SetParent(panel, false);
        rowRect.anchoredPosition = position;
        rowRect.sizeDelta = new Vector2(460f, 60f);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(rowRect, false);
        var text = labelGo.AddComponent<TextMeshProUGUI>();
        text.text = label;
        text.alignment = TextAlignmentOptions.MidlineLeft;
        text.color = Color.white;
        if (style != null)
        {
            text.font = style.font;
            text.fontSize = style.fontSize;
        }
        Stretch((RectTransform)labelGo.transform, 0f, 0.35f, 0f);

        var resources = new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
        };
        GameObject sliderGo = DefaultControls.CreateSlider(resources);
        sliderGo.name = "Slider";
        sliderGo.transform.SetParent(rowRect, false);
        Stretch((RectTransform)sliderGo.transform, 0.4f, 1f, 20f);

        Slider slider = sliderGo.GetComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = 1f;

        var volume = new SerializedObject(sliderGo.AddComponent<VolumeSlider>());
        volume.FindProperty("bus").stringValue = bus;
        volume.ApplyModifiedPropertiesWithoutUndo();
    }

    // horizontal span of the row (0..1); height 0 fills the row vertically, otherwise a fixed centered height
    static void Stretch(RectTransform rect, float xMin, float xMax, float height)
    {
        rect.anchorMin = new Vector2(xMin, height > 0f ? 0.5f : 0f);
        rect.anchorMax = new Vector2(xMax, height > 0f ? 0.5f : 1f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, height);
    }
}
#endif
