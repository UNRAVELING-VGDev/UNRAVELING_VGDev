#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

// Tools > Apply L2 Visual Update
// - glowing materials on the centipede boss + hall monitor (recreates their Blender emission shaders)
// - a light on the hall monitor so it reads in the dark
// - red lighting values for the endless hallway (HallwayP1)
// - the boss arena model + dark red lighting in HallwayP2
// Safe to run more than once.
public static class SetupL2Visuals
{
    const string RampDir = "Assets/Characters/Shared/Ramps";
    const string ShaderPath = "Assets/Shaders/FacingGlow.shader";
    const string BossFbx = "Assets/Characters/CentipedeBoss/CentipedeBoss.fbx";
    const string MonitorFbx = "Assets/Characters/HallMonitor/HallMonitor.fbx";
    const string ArenaFbx = "Assets/Environment Model/BossArena/BossArena.fbx";
    const string HallMats = "Assets/Environment Model/Hallway/Materials";
    const string P1 = "Assets/Scenes/Hallway/HallwayP1.unity";
    const string P2 = "Assets/Scenes/Hallway/HallwayP2.unity";
    const string MG1 = "Assets/Scenes/Hallway/Minigame1.unity";
    const string MG2 = "Assets/Scenes/Hallway/Minigame2.unity";

    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/Apply L2 Visual Update")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log.Clear();
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            SetupRamps();
            Shader glow = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            if (glow == null) { Warn("FacingGlow shader missing"); return; }

            // boss: black body with red glow
            Extract(BossFbx, "Assets/Characters/CentipedeBoss/Materials");
            MakeGlow("Assets/Characters/CentipedeBoss/Materials/Material.mat", glow, "Ramp_BossDark", "Ramp_UVLinear", 0, 2f, 0.7f);
            MakeGlow("Assets/Characters/CentipedeBoss/Materials/Material.001.mat", glow, "Ramp_BossRed", "Ramp_UVLinear", 0, 2f, 0.7f);
            // hall monitor: orange-gold glow on horns and claws
            Extract(MonitorFbx, "Assets/Characters/HallMonitor/Materials");
            MakeGlow("Assets/Characters/HallMonitor/Materials/Material.001.mat", glow, "Ramp_MonitorGlow", "Ramp_UVTriangle", 1, 3.5f, 0.3f);
            MakeGlow("Assets/Characters/HallMonitor/Materials/Material.003.mat", glow, "Ramp_MonitorGlow", "Ramp_UVTriangle", 1, 3.5f, 0.3f);
            MakeGlow("Assets/Characters/HallMonitor/Materials/Material.004.mat", glow, "Ramp_MonitorTail", "Ramp_UVTriangle", 1, 3.5f, 0.3f);
            // faint self-glow on the dark parts so the silhouette reads in pitch-black rooms
            Emit("Assets/Characters/HallMonitor/Materials/red.mat", new Color(0.45f, 0.04f, 0.04f));
            Emit("Assets/Characters/HallMonitor/Materials/Material.007.mat", new Color(0.09f, 0.08f, 0.06f));
            Emit("Assets/Characters/HallMonitor/Materials/Material.008.mat", new Color(0.3f, 0.28f, 0.2f));
            Emit("Assets/Characters/HallMonitor/Materials/Material.002.mat", new Color(0.08f, 0.07f, 0.06f));

            // hallway ceiling panels glow harder
            Material panel = AssetDatabase.LoadAssetAtPath<Material>(HallMats + "/Material.029.mat");
            if (panel != null)
            {
                panel.EnableKeyword("_EMISSION");
                panel.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.08f) * 4f);
                EditorUtility.SetDirty(panel);
            }

            // arena shares the hallway's materials
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ArenaFbx) != null)
                Extract(ArenaFbx, HallMats);

            SetupP1();
            SetupMonitorLight(MG1);
            SetupMonitorLight(MG2);
            SetupP2();
        }
        finally
        {
            AssetDatabase.SaveAssets();
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        Debug.Log("Apply L2 Visual Update finished:\n- " + string.Join("\n- ", log));
    }

    // ---------------------------------------------------------------- materials
    static void SetupRamps()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { RampDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) continue;
            bool dirty = ti.wrapMode != TextureWrapMode.Clamp || ti.mipmapEnabled || ti.textureCompression != TextureImporterCompression.Uncompressed || !ti.sRGBTexture;
            if (!dirty) continue;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = false;
            ti.sRGBTexture = true;
            ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }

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

    static void MakeGlow(string matPath, Shader shader, string facingRamp, string uvRamp, int uvAxis, float strength, float fog)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null) { Warn($"no material {matPath}"); return; }
        m.shader = shader;
        m.SetTexture("_FacingRamp", AssetDatabase.LoadAssetAtPath<Texture2D>($"{RampDir}/{facingRamp}.png"));
        m.SetTexture("_UVRamp", AssetDatabase.LoadAssetAtPath<Texture2D>($"{RampDir}/{uvRamp}.png"));
        m.SetFloat("_UVAxis", uvAxis);
        m.SetFloat("_Strength", strength);
        m.SetFloat("_FogAmount", fog);
        EditorUtility.SetDirty(m);
        log.Add($"glow material: {Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(matPath)))}/{m.name}");
    }

    static void Emit(string matPath, Color c)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null) { Warn($"no material {matPath}"); return; }
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", c);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
    }

    // ---------------------------------------------------------------- scenes
    static void SetupP1()
    {
        var scene = EditorSceneManager.OpenScene(P1, OpenSceneMode.Single);
        GameObject eh = Find("EndlessHallway");
        if (eh != null)
        {
            var comp = eh.GetComponent("EndlessHallway");
            var so = new SerializedObject(comp);
            Set(so, "lightsPerSection", 3);
            Set(so, "lightIntensity", 8f);
            Set(so, "lightRange", 16f);
            Set(so, "redLightsPerSection", 3);
            Set(so, "redLightIntensity", 6f);
            Set(so, "redLightRange", 10f);
            var fog = so.FindProperty("fogColor");
            if (fog != null) fog.colorValue = new Color(0.04f, 0.005f, 0.01f);
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add("HallwayP1: hallway lights + red lights + red fog");
        }
        AddMonitorLight();
        Save(scene);
    }

    static void SetupMonitorLight(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        AddMonitorLight();
        Save(scene);
    }

    static void AddMonitorLight()
    {
        GameObject monitor = Find("HallMonitor");
        if (monitor == null) return;
        Transform existing = monitor.transform.Find("HallMonitorLight");
        GameObject go = existing != null ? existing.gameObject : new GameObject("HallMonitorLight");
        go.transform.SetParent(monitor.transform, false);
        Transform model = monitor.transform.Find("HallMonitorModel");
        Vector3 basePos = model != null ? model.position : monitor.transform.position;
        go.transform.position = basePos + Vector3.up * 1.4f + monitor.transform.forward * 0.9f;
        Light l = go.GetComponent<Light>();
        if (l == null) l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = new Color(1f, 0.28f, 0.12f);
        l.intensity = 8f;
        l.range = 8f;
        l.shadows = LightShadows.None;
        log.Add($"{monitor.scene.name}: light on the hall monitor");
    }

    static void SetupP2()
    {
        var scene = EditorSceneManager.OpenScene(P2, OpenSceneMode.Single);

        GameObject arenaAsset = AssetDatabase.LoadAssetAtPath<GameObject>(ArenaFbx);
        if (arenaAsset != null && Find("BossArena") == null)
        {
            var arena = (GameObject)PrefabUtility.InstantiatePrefab(arenaAsset);
            arena.name = "BossArena";
            arena.transform.position = Vector3.zero;
            // old placeholder floor/walls: keep their colliders, hide them
            foreach (string n in new[] { "Floor", "Floor (1)", "Plane", "Plane (1)", "Plane (2)", "Plane (3)" })
            {
                GameObject g = Find(n);
                if (g != null && g.GetComponent<Renderer>() != null) g.GetComponent<Renderer>().enabled = false;
            }
            log.Add("HallwayP2: boss arena model (old floor/walls hidden, colliders kept)");
        }

        // dark red lighting
        GameObject sun = Find("Directional Light (1)");
        if (sun != null)
        {
            Light l = sun.GetComponent<Light>();
            l.color = new Color(0.35f, 0.4f, 0.65f);
            l.intensity = 0.08f;
        }
        if (Find("ArenaLights") == null)
        {
            var parent = new GameObject("ArenaLights");
            int i = 0;
            foreach (int x in new[] { -25, 0, 25 })
                foreach (int z in new[] { -25, 0, 25 })
                {
                    var go = new GameObject($"RedLight_{i++}");
                    go.transform.SetParent(parent.transform, false);
                    go.transform.position = new Vector3(x, 17f, z);
                    Light l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.07f, 0.06f);
                    l.intensity = 80f;
                    l.range = 35f;
                    l.shadows = (x == 0 && z == 0) ? LightShadows.Soft : LightShadows.None;
                }
            log.Add("HallwayP2: 9 red ceiling lights, dimmed sun");
        }
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.04f, 0.005f, 0.01f);
        RenderSettings.fogDensity = 0.012f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.05f, 0.015f, 0.02f);
        // no sky: the default sky reflected off the glossy floor and made it look grey
        RenderSettings.skybox = null;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
        RenderSettings.customReflectionTexture = null;
        RenderSettings.reflectionIntensity = 0f;
        foreach (Camera cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
        }

        // boss walk plays a bit faster to match how fast it moves
        GameObject bossModel = Find("CentipedeBossModel");
        if (bossModel != null)
        {
            var ma = bossModel.GetComponent("ModelAnimator");
            var so = new SerializedObject(ma);
            var clips = so.FindProperty("clips");
            for (int i = 0; i < clips.arraySize; i++)
            {
                var e = clips.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("name").stringValue == "Crawl")
                    e.FindPropertyRelative("speed").floatValue = 1.6f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        log.Add("HallwayP2: red fog, dark ambient, camera background");
        Save(scene);
    }

    // ---------------------------------------------------------------- helpers
    static void Set(SerializedObject so, string prop, float v) { var p = so.FindProperty(prop); if (p != null) p.floatValue = v; }
    static void Set(SerializedObject so, string prop, int v) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; }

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
        Debug.LogWarning("Apply L2 Visual Update: " + msg);
    }
}
#endif
