#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// Tools > Set Up L2 Hand + Toon
// - monster hand (Assets/Characters/Hand/Hand.fbx) in HallwayP1 (swatting) and HallwayP2 (light beam from the palm eye)
// - Level 1 style toon shading (Unity Toon Shader) on the L2 hallway, arena and characters; glowing boss parts are left alone
// - brighter P2, glowing small centipedes, bloom in P2 so the beam glows like the fireflies
// - "Level 3" button in the main menu's level picker
// Safe to run more than once. Drop bettermonsterhand.png / eyetexture.png into Assets/Characters/Hand/Textures and run it again to use them.
public static class SetupL2Hand
{
    const string HandFbx = "Assets/Characters/Hand/Hand.fbx";
    const string HandMats = "Assets/Characters/Hand/Materials";
    const string HandTex = "Assets/Characters/Hand/Textures";
    const string SmallFbx = "Assets/Characters/SmallCentipede/SmallCentipede.fbx";
    const string SmallMats = "Assets/Characters/SmallCentipede/Materials";
    const string HallMats = "Assets/Environment Model/Hallway/Materials";
    const string P1 = "Assets/Scenes/Hallway/HallwayP1.unity";
    const string P2 = "Assets/Scenes/Hallway/HallwayP2.unity";
    const string MainMenu = "Assets/Scenes/MainMenu.unity";
    const string ToonShaderGuid = "be891319084e9d147b09d89e80ce60e0";

    // palm eye, in the hand model's own space (from Blender)
    static readonly Vector3 EyeLocal = new Vector3(0f, -0.09f, 0.1f);

    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/Set Up L2 Hand + Toon")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log.Clear();
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            Material template = FindToonTemplate();
            if (template == null) { Warn("no Level 1 toon material found to copy settings from"); return; }
            log.Add($"toon settings copied from {AssetDatabase.GetAssetPath(template)}");

            ConfigureHandImport();
            Extract(HandFbx, HandMats);
            SetupHandMaterials(template);

            Extract(SmallFbx, SmallMats);
            ToonFolder(template, SmallMats, false, true, new Dictionary<string, Color> { { "red", new Color(1f, 0.1f, 0.06f) * 2.2f }, { "black", new Color(0.05f, 0.01f, 0.01f) } });
            ToonFolder(template, HallMats, true, false, null, "Window Glass", "Material.029");
            ToonFolder(template, "Assets/Characters/Firefly/Materials", false, true, null, "FireflyGlow");
            ToonFolder(template, "Assets/Characters/HallMonitor/Materials", false, true, null);
            ToonFolder(template, "Assets/Characters/CentipedeBoss/Materials", false, true, null);

            WarmBeamMaterial();
            foreach (string mg in new[] { "Assets/Scenes/Hallway/Minigame1.unity", "Assets/Scenes/Hallway/Minigame2.unity", "Assets/Scenes/Hallway/Minigame3.unity" })
            {
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(mg) == null) continue;
                var sc = EditorSceneManager.OpenScene(mg, OpenSceneMode.Single);
                StopNaNs();
                Save(sc);
            }
            SetupP1();
            SetupP2();
            SetupMenu();
        }
        finally
        {
            AssetDatabase.SaveAssets();
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        Debug.Log("Set Up L2 Hand + Toon finished:\n- " + string.Join("\n- ", log));
    }

    // ---------------------------------------------------------------- hand asset
    static void ConfigureHandImport()
    {
        var importer = AssetImporter.GetAtPath(HandFbx) as ModelImporter;
        if (importer == null) { Warn($"missing {HandFbx}"); return; }
        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Generic) { importer.animationType = ModelImporterAnimationType.Generic; changed = true; }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; changed = true; }
        if (!importer.importAnimation) { importer.importAnimation = true; changed = true; }
        if (!importer.importBlendShapes) { importer.importBlendShapes = true; changed = true; }
        if (changed) importer.SaveAndReimport();
    }

    static void SetupHandMaterials(Material template)
    {
        Texture2D skinTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HandTex + "/bettermonsterhand.png");
        Texture2D eyeTex = AssetDatabase.LoadAssetAtPath<Texture2D>(HandTex + "/eyetexture.png");

        Material skin = AssetDatabase.LoadAssetAtPath<Material>(HandMats + "/HandSkin.mat");
        if (skin != null)
        {
            // charcoal skin like the concept art, red rim so it still reads in the dark
            Color c = skinTex != null ? Color.white : new Color(0.17f, 0.13f, 0.15f);
            MakeToon(skin, template, c, skinTex, Color.black, true, true);
            Tune(skin, false);
            skin.SetColor("_RimLightColor", new Color(0.75f, 0.25f, 0.22f));
            EditorUtility.SetDirty(skin);
            log.Add(skinTex != null ? "hand skin: toon + bettermonsterhand.png" : "hand skin: toon, dark (bettermonsterhand.png not in Characters/Hand/Textures yet)");
        }
        Material eye = AssetDatabase.LoadAssetAtPath<Material>(HandMats + "/HandEye.mat");
        if (eye != null)
        {
            // glowing eye, same idea as the firefly glow
            eye.shader = Shader.Find("Universal Render Pipeline/Lit");
            eye.SetColor("_BaseColor", new Color(1f, 0.82f, 0.3f));
            eye.SetTexture("_BaseMap", eyeTex);
            eye.EnableKeyword("_EMISSION");
            eye.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.25f) * 3f);
            eye.SetTexture("_EmissionMap", eyeTex);
            eye.SetFloat("_Cull", 0f);
            eye.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(eye);
        }
    }

    // ---------------------------------------------------------------- toon
    static Material FindToonTemplate()
    {
        Material best = null;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Characters" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetDirectoryName(path).Replace('\\', '/') != "Assets/Characters") continue;   // Level 1 materials only
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || m.shader == null) continue;
            if (AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m.shader)) != ToonShaderGuid) continue;
            if (best == null) best = m;
            Color c = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.black;
            if (c.maxColorComponent > 0.2f) return m;
        }
        return best;
    }

    static void ToonFolder(Material template, string folder, bool environment, bool outline, Dictionary<string, Color> emission, params string[] skip)
    {
        if (!AssetDatabase.IsValidFolder(folder)) return;
        int n = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null || skip.Contains(m.name)) continue;
            if (IsToon(m)) { Tune(m, environment); EditorUtility.SetDirty(m); continue; }   // converted on an earlier run
            string sh = m.shader != null ? m.shader.name : "";
            if (sh != "Universal Render Pipeline/Lit" && sh != "Universal Render Pipeline/Simple Lit") continue;   // glow shaders, already toon, etc.
            if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue;                          // transparent
            Color baseCol = m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : Color.white;
            Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            Color emis = m.IsKeywordEnabled("_EMISSION") && m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
            if (emission != null && emission.TryGetValue(m.name, out Color e)) emis = e;
            MakeToon(m, template, baseCol, tex, emis, outline, false);
            Tune(m, environment);
            EditorUtility.SetDirty(m);
            n++;
        }
        // materials converted earlier still get their emission override
        if (emission != null)
            foreach (var kv in emission)
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>($"{folder}/{kv.Key}.mat");
                if (m != null && m.HasProperty("_Emissive_Color")) { m.SetColor("_Emissive_Color", kv.Value); EditorUtility.SetDirty(m); }
            }
        if (n > 0) log.Add($"toon shading: {n} materials in {folder}");
    }

    static void MakeToon(Material m, Material template, Color baseCol, Texture tex, Color emis, bool outline, bool doubleSided)
    {
        m.shader = template.shader;
        m.CopyPropertiesFromMaterial(template);
        baseCol.a = 1f;
        m.SetColor("_BaseColor", baseCol);
        m.SetColor("_Color", baseCol);
        m.SetColor("_1st_ShadeColor", Shade(baseCol, 0.55f));
        m.SetColor("_2nd_ShadeColor", Shade(baseCol, 0.32f));
        foreach (string p in new[] { "_MainTex", "_BaseMap", "_1st_ShadeMap", "_2nd_ShadeMap" })
            if (m.HasProperty(p)) m.SetTexture(p, tex);
        m.SetFloat("_Use_BaseAs1st", 1f);
        m.SetFloat("_Use_1stAs2nd", 1f);
        m.SetFloat("_GI_Intensity", 0.5f);   // let the dark ambient fill the shadows a little
        m.SetColor("_Emissive_Color", emis);
        m.EnableKeyword("_EMISSIVE_SIMPLE");
        m.SetFloat("_CullMode", doubleSided ? 0f : 2f);
        m.SetFloat("_CullModeForward", doubleSided ? 0f : 2f);
        if (!outline) m.SetFloat("_Outline_Width", 0f);
        m.SetShaderPassEnabled("SRPDefaultUnlit", outline);   // UTS outline pass
        m.renderQueue = template.renderQueue;
    }

    static bool IsToon(Material m) =>
        m.shader != null && AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m.shader)) == ToonShaderGuid;

    // L2 is lit by bright coloured point lights in the dark, unlike L1's daylight:
    // let point lights through at full strength (no hi-cut) and let the dark ambient fill the shadows.
    static void Tune(Material m, bool environment)
    {
        m.SetFloat("_Is_Filter_LightColor", 0f);
        m.SetFloat("_GI_Intensity", 1f);
        if (environment)
        {
            m.SetFloat("_RimLight", 0f);   // rim on walls just washes them out
            m.SetFloat("_Outline_Width", 0f);
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
        }
        else
        {
            m.SetFloat("_RimLight", 1f);
            m.SetColor("_RimLightColor", new Color(0.55f, 0.2f, 0.18f));
        }
    }

    static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

    static void WarmBeamMaterial()
    {
        Material beam = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/LightBeamGlow.mat");
        if (beam == null) return;
        beam.SetColor("_BaseColor", new Color(1f, 0.72f, 0.3f, 0.55f));
        beam.EnableKeyword("_EMISSION");
        beam.SetColor("_EmissionColor", new Color(1f, 0.62f, 0.16f) * 2.2f);   // stays golden instead of clipping to white
        EditorUtility.SetDirty(beam);
        log.Add("light beam: warm firefly colour");
    }

    // ---------------------------------------------------------------- scenes
    static void SetupP1()
    {
        var scene = EditorSceneManager.OpenScene(P1, OpenSceneMode.Single);
        GameObject hand = Find("Hand");
        HandController controller = hand != null ? hand.GetComponent<HandController>() : null;
        if (controller == null) { Warn("HallwayP1: no Hand with HandController"); return; }

        GameObject placeholder = Find("Hand Placeholder");
        if (placeholder != null) placeholder.SetActive(false);

        // line the hand up with the camera so HandController's rest rotation is "palm forward"
        var camProp = new SerializedObject(controller).FindProperty("playerCamera");
        Camera cam = camProp != null ? camProp.objectReferenceValue as Camera : null;
        if (cam != null) hand.transform.rotation = cam.transform.rotation;

        GameObject model = AddHandModel(hand.transform, 0.6f);
        if (model == null) return;
        AddEyeLight(model.transform);
        var anim = hand.GetComponent<HandAnimation>();
        if (anim == null) anim = hand.AddComponent<HandAnimation>();
        var so = new SerializedObject(anim);
        so.FindProperty("model").objectReferenceValue = model.GetComponent<ModelAnimator>();
        so.FindProperty("swatter").objectReferenceValue = controller;
        so.FindProperty("skin").objectReferenceValue = model.GetComponentInChildren<SkinnedMeshRenderer>();
        so.FindProperty("eyeLight").objectReferenceValue = model.transform.Find("EyeLight").GetComponent<Light>();
        so.ApplyModifiedPropertiesWithoutUndo();
        log.Add("HallwayP1: monster hand (placeholder capsule hidden), swat animation on click");
        StopNaNs();
        Save(scene);
    }

    static void SetupP2()
    {
        var scene = EditorSceneManager.OpenScene(P2, OpenSceneMode.Single);
        GameObject player = Find("Player");
        GameObject camGo = Find("Main Camera");
        var beam = player != null ? player.GetComponent<LightBeamAdjustment>() : null;
        if (player == null || camGo == null || beam == null) { Warn("HallwayP2: Player / Main Camera / LightBeamAdjustment not found"); return; }

        // right hand in the lower right of the view, palm (and eye) facing forward
        Transform holder = camGo.transform.Find("HandHolder");
        if (holder == null)
        {
            holder = new GameObject("HandHolder").transform;
            holder.SetParent(camGo.transform, false);
        }
        holder.localPosition = new Vector3(0.42f, -0.36f, 1.0f);
        holder.localRotation = Quaternion.Euler(-4f, -10f, -6f);
        holder.localScale = Vector3.one;

        // the beam comes out of the eye: move BeamSource under the hand first so rebuilding the model doesn't delete it
        GameObject source = Find("BeamSource");
        if (source != null) source.transform.SetParent(holder, true);
        GameObject model = AddHandModel(holder, 0.3f);
        if (model == null) return;
        if (source != null)
        {
            source.transform.SetParent(model.transform, false);
            source.transform.localPosition = EyeLocal;
            source.transform.localRotation = Quaternion.identity;
            var bso = new SerializedObject(beam);
            bso.FindProperty("lightSource").objectReferenceValue = source.transform;
            bso.ApplyModifiedPropertiesWithoutUndo();
        }
        AddEyeLight(model.transform);

        var anim = holder.GetComponent<HandAnimation>();
        if (anim == null) anim = holder.gameObject.AddComponent<HandAnimation>();
        var so = new SerializedObject(anim);
        so.FindProperty("model").objectReferenceValue = model.GetComponent<ModelAnimator>();
        so.FindProperty("beam").objectReferenceValue = beam;
        so.FindProperty("skin").objectReferenceValue = model.GetComponentInChildren<SkinnedMeshRenderer>();
        so.FindProperty("eyeLight").objectReferenceValue = model.transform.Find("EyeLight").GetComponent<Light>();
        so.ApplyModifiedPropertiesWithoutUndo();
        log.Add("HallwayP2: monster hand on the camera, beam fires from the palm eye");

        // cameras: post-processing on (bloom makes the beam, fireflies and centipedes glow), hand not clipped
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var data = c.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            EditorUtility.SetDirty(data);
        }
        camGo.GetComponent<Camera>().nearClipPlane = 0.05f;
        StopNaNs();

        // brighter so the small centipedes on the floor read
        GameObject lights = Find("ArenaLights");
        if (lights != null)
            foreach (Light l in lights.GetComponentsInChildren<Light>(true))
            {
                l.intensity = 150f;
                l.range = 40f;
            }
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.15f, 0.06f, 0.07f);
        RenderSettings.fogDensity = 0.008f;
        log.Add("HallwayP2: brighter red lights + ambient, thinner fog, bloom on");
        Save(scene);
    }

    // the toon shader can produce a few NaN pixels; with bloom on, one NaN pixel turns the whole screen white
    static void StopNaNs()
    {
        foreach (Camera c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            var data = c.GetUniversalAdditionalCameraData();
            data.stopNaN = true;
            EditorUtility.SetDirty(data);
        }
    }

    static GameObject AddHandModel(Transform parent, float worldScale)
    {
        Transform old = parent.Find("HandModel");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(HandFbx);
        if (asset == null) { Warn($"missing {HandFbx}"); return null; }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        model.name = "HandModel";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        Vector3 ps = parent.lossyScale;
        model.transform.localScale = new Vector3(worldScale / Safe(ps.x), worldScale / Safe(ps.y), worldScale / Safe(ps.z));

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var clips = AssetDatabase.LoadAllAssetsAtPath(HandFbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        var ma = model.AddComponent<ModelAnimator>();
        var so = new SerializedObject(ma);
        var list = so.FindProperty("clips");
        list.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
        {
            string shortName = clips[i].name.Substring(clips[i].name.LastIndexOf('|') + 1);
            var e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = shortName;
            e.FindPropertyRelative("clip").objectReferenceValue = clips[i];
            e.FindPropertyRelative("loop").boolValue = shortName == "Idle";
            e.FindPropertyRelative("speed").floatValue = shortName == "Swat" ? 1.4f : 1f;
        }
        so.FindProperty("startClip").stringValue = "Inspect";
        so.ApplyModifiedPropertiesWithoutUndo();
        if (clips.Length == 0) Warn("Hand.fbx: no animation clips found");

        foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.updateWhenOffscreen = true;
            int eye = smr.sharedMesh != null ? smr.sharedMesh.GetBlendShapeIndex("Open Eye") : -1;
            if (eye >= 0) smr.SetBlendShapeWeight(eye, 70f);
        }
        return model;
    }

    static void AddEyeLight(Transform model)
    {
        var go = new GameObject("EyeLight");
        go.transform.SetParent(model, false);
        go.transform.localPosition = EyeLocal + Vector3.forward * 0.25f;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.78f, 0.35f);
        l.range = 2.5f;
        l.intensity = 0.6f;
        l.shadows = LightShadows.None;
    }

    static void SetupMenu()
    {
        var scene = EditorSceneManager.OpenScene(MainMenu, OpenSceneMode.Single);
        GameObject level2 = Find("Level 2");
        if (level2 == null) { Warn("MainMenu: no Level 2 button"); return; }
        if (Find("Level 3") == null)
        {
            GameObject level3 = Object.Instantiate(level2, level2.transform.parent);
            level3.name = "Level 3";
            var rt = (RectTransform)level3.transform;
            var rt2 = (RectTransform)level2.transform;
            rt.anchoredPosition = rt2.anchoredPosition + new Vector2(0f, -64f);
            level3.transform.SetSiblingIndex(level2.transform.GetSiblingIndex() + 1);
            var text = level3.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = "LEVEL 3";
            var button = level3.GetComponent<Button>();
            MenuButtons menu = Object.FindFirstObjectByType<MenuButtons>(FindObjectsInactive.Include);
            for (int i = button.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
                if (button.onClick.GetPersistentMethodName(i) == "PlayLevel2")
                    UnityEventTools.RemovePersistentListener(button.onClick, i);
            if (menu != null) UnityEventTools.AddPersistentListener(button.onClick, new UnityAction(menu.PlayLevel3));
            log.Add("MainMenu: Level 3 button (fades into Library)");
        }
        else
        {
            var t3 = Find("Level 3").GetComponentInChildren<TMP_Text>(true);
            if (t3 != null) t3.text = "LEVEL 3";
        }
        Save(scene);
    }

    // ---------------------------------------------------------------- helpers
    static void Extract(string modelPath, string folder)
    {
        var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
        if (importer == null) { Warn($"missing {modelPath}"); return; }
        EnsureFolder(folder);
        int count = 0;
        foreach (Material m in AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Material>())
        {
            string dst = $"{folder}/{m.name}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(dst);
            if (existing != null)
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(m), existing);
            else if (string.IsNullOrEmpty(AssetDatabase.ExtractAsset(m, dst)))
                count++;
        }
        AssetDatabase.WriteImportSettingsIfDirty(modelPath);
        AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
        if (count > 0) log.Add($"extracted {count} materials from {Path.GetFileName(modelPath)}");
    }

    static float Safe(float v) => Mathf.Abs(v) < 0.0001f ? 1f : v;

    static GameObject Find(string name)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t.gameObject;
        return null;
    }

    static void Save(UnityEngine.SceneManagement.Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
    }

    static void Warn(string msg)
    {
        log.Add("WARNING: " + msg);
        Debug.LogWarning("Set Up L2 Hand + Toon: " + msg);
    }
}
#endif
