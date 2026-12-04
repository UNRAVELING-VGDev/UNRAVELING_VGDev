#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// One-click setup for the L2 models: Tools > Set Up L2 Models.
// Safe to run more than once (it skips anything already done).
public static class SetupL2Models
{
    const string HallA = "Assets/Environment Model/Hallway/HallwayA.fbx";
    const string HallB = "Assets/Environment Model/Hallway/HallwayB.fbx";
    const string HallMats = "Assets/Environment Model/Hallway/Materials";
    const string MonitorFbx = "Assets/Characters/HallMonitor/HallMonitor.fbx";
    const string BossFbx = "Assets/Characters/CentipedeBoss/CentipedeBoss.fbx";
    const string FireflyFbx = "Assets/Characters/Firefly/Firefly.fbx";
    const string SmallFbx = "Assets/Characters/SmallCentipede/SmallCentipede.fbx";
    const string LightPrefab = "Assets/Prefab/HallwayLight.prefab";
    const string FireflyPrefab = "Assets/Prefab/FireflyParticle.prefab";
    const string MG2FireflyPrefab = "Assets/Prefab/MG2FireflyParticle.prefab";
    const string SmallPrefab = "Assets/Prefab/CentipedeParticles.prefab";
    const string P1 = "Assets/Scenes/Hallway/HallwayP1.unity";
    const string P2 = "Assets/Scenes/Hallway/HallwayP2.unity";
    const string MG1 = "Assets/Scenes/Hallway/Minigame1.unity";
    const string MG2 = "Assets/Scenes/Hallway/Minigame2.unity";

    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/Set Up L2 Models")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log.Clear();
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            ConfigureCharacterImport(MonitorFbx);
            ConfigureCharacterImport(BossFbx);
            ConfigureCharacterImport(FireflyFbx);
            ConfigureCharacterImport(SmallFbx);

            ExtractMaterials(HallA, HallMats);
            ExtractMaterials(HallB, HallMats);
            ExtractMaterials(FireflyFbx, "Assets/Characters/Firefly/Materials");
            SetEmission(HallMats + "/Material.029.mat", new Color(1f, 0.1f, 0.12f) * 2f);
            SetEmission("Assets/Characters/Firefly/Materials/FireflyGlow.mat", new Color(1f, 0.85f, 0.3f));

            SetupFireflyPrefabs();
            SetupSmallCentipedePrefab();
            SetupHallwayP1();
            SetupHallwayP2();
            SetupMinigame(MG1);
            SetupMinigame(MG2);
        }
        finally
        {
            AssetDatabase.SaveAssets();
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        Debug.Log("Set Up L2 Models finished:\n- " + string.Join("\n- ", log));
    }

    // Hall monitor model's feet sit at the placeholder's pivot, so it floats. In the minigames, center it on
    // the pivot (its hitbox); in HallwayP1, stand it on the floor.
    [MenuItem("Tools/Fix Hall Monitor Height")]
    public static void FixHallMonitorHeight()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log.Clear();
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (var (path, onFloor) in new[] { (P1, true), (MG1, false), (MG2, false) })
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                GameObject monitor = Find("HallMonitor");
                Transform model = monitor != null ? monitor.transform.Find("HallMonitorModel") : null;
                if (model == null) { Warn($"{path}: no HallMonitorModel"); continue; }
                Vector3 p = model.position;
                float pivotY = monitor.transform.position.y;
                p.y = onFloor ? 0f : pivotY - 1.25f;
                model.position = p;
                log.Add($"{Path.GetFileNameWithoutExtension(path)}: hall monitor feet at y={p.y:F2}");
                Save(scene);
            }
        }
        finally
        {
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        Debug.Log("Fix Hall Monitor Height finished:\n- " + string.Join("\n- ", log));
    }

    // ---------------------------------------------------------------- imports
    static void ConfigureCharacterImport(string path)
    {
        var importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) { Warn($"missing {path}"); return; }
        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Generic) { importer.animationType = ModelImporterAnimationType.Generic; changed = true; }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel) { importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel; changed = true; }
        if (!importer.importAnimation) { importer.importAnimation = true; changed = true; }
        if (changed) { importer.SaveAndReimport(); log.Add($"import settings: {Path.GetFileName(path)} set to Generic rig"); }
    }

    static void ExtractMaterials(string modelPath, string folder)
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
            else
            {
                string err = AssetDatabase.ExtractAsset(m, dst);
                if (!string.IsNullOrEmpty(err)) { Warn($"extract {m.name}: {err}"); continue; }
                count++;
            }
        }
        AssetDatabase.WriteImportSettingsIfDirty(modelPath);
        AssetDatabase.ImportAsset(modelPath, ImportAssetOptions.ForceUpdate);
        if (count > 0) log.Add($"extracted {count} materials from {Path.GetFileName(modelPath)}");
    }

    static void SetEmission(string matPath, Color color)
    {
        Material m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null) { Warn($"no material {matPath}"); return; }
        m.EnableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", color);
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        EditorUtility.SetDirty(m);
        log.Add($"emission on {m.name}");
    }

    // ---------------------------------------------------------------- prefabs
    static void SetupFireflyPrefabs()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(FireflyPrefab);
        try
        {
            if (root.transform.Find("FireflyModel") == null)
            {
                RemoveRenderer(root);
                GameObject model = AddModel(FireflyFbx, root.transform, "FireflyModel", 0.15f, "Fly");
                SetGlowRenderer(root, model);
                PrefabUtility.SaveAsPrefabAsset(root, FireflyPrefab);
                log.Add("FireflyParticle prefab: firefly model + glowing abdomen");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // Minigame 2 firefly is a variant of the one above: just point its glow at the model
        if (AssetDatabase.LoadAssetAtPath<GameObject>(MG2FireflyPrefab) != null)
        {
            GameObject v = PrefabUtility.LoadPrefabContents(MG2FireflyPrefab);
            try
            {
                Transform model = v.transform.Find("FireflyModel");
                if (model != null)
                {
                    RemoveRenderer(v);
                    SetGlowRenderer(v, model.gameObject);
                    PrefabUtility.SaveAsPrefabAsset(v, MG2FireflyPrefab);
                    log.Add("MG2FireflyParticle prefab: glow pointed at model");
                }
            }
            finally { PrefabUtility.UnloadPrefabContents(v); }
        }
    }

    static void SetGlowRenderer(GameObject root, GameObject model)
    {
        Renderer glow = model.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name == "MainBody.005");
        if (glow == null) { Warn("firefly glow mesh MainBody.005 not found"); return; }
        foreach (MonoBehaviour mb in root.GetComponents<MonoBehaviour>())
        {
            if (mb == null) continue;
            var so = new SerializedObject(mb);
            var p = so.FindProperty("_glowRenderer");
            if (p == null) continue;
            p.objectReferenceValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static void SetupSmallCentipedePrefab()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(SmallPrefab);
        try
        {
            if (root.transform.Find("CentipedeModel") != null) return;
            foreach (MeshRenderer r in root.GetComponentsInChildren<MeshRenderer>(true))
                Object.DestroyImmediate(r);
            AddModel(SmallFbx, root.transform, "CentipedeModel", 0.6f, "Wiggle");
            PrefabUtility.SaveAsPrefabAsset(root, SmallPrefab);
            log.Add("CentipedeParticles prefab: small centipede model (placeholder spheres hidden)");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ---------------------------------------------------------------- scenes
    static void SetupHallwayP1()
    {
        var scene = EditorSceneManager.OpenScene(P1, OpenSceneMode.Single);

        SetActive("HallwayTest", false);
        SetActive("Lighting", false);

        if (Find("EndlessHallway") == null)
        {
            var go = new GameObject("EndlessHallway");
            go.transform.position = new Vector3(0f, 0f, -40f);
            var eh = go.AddComponent<EndlessHallway>();
            var so = new SerializedObject(eh);
            var sections = so.FindProperty("sectionPrefabs");
            sections.arraySize = 2;
            sections.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(HallA);
            sections.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(HallB);
            GameObject player = Find("TempChar (1)");
            if (player == null) player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) so.FindProperty("player").objectReferenceValue = player.transform;
            else Warn("HallwayP1: player not found, set EndlessHallway > Player by hand");
            so.FindProperty("lightPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(LightPrefab);
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add("HallwayP1: EndlessHallway added, old hallway + lights turned off");
        }

        SetupHallMonitor("HallwayP1");
        Save(scene);
    }

    static void SetupMinigame(string path)
    {
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        SetupHallMonitor(Path.GetFileNameWithoutExtension(path));
        Save(scene);
    }

    static void SetupHallMonitor(string sceneName)
    {
        GameObject monitor = Find("HallMonitor");
        if (monitor == null) { Warn($"{sceneName}: no HallMonitor"); return; }
        if (monitor.transform.Find("HallMonitorModel") != null) return;

        RemoveRenderer(monitor);
        AddModel(MonitorFbx, monitor.transform, "HallMonitorModel", 1.8f, "Idle", "Summon");
        if (monitor.GetComponent<HallMonitorAnimation>() == null)
            monitor.AddComponent<HallMonitorAnimation>();
        log.Add($"{sceneName}: hall monitor model + animation");
    }

    static void SetupHallwayP2()
    {
        var scene = EditorSceneManager.OpenScene(P2, OpenSceneMode.Single);

        Material floor = AssetDatabase.LoadAssetAtPath<Material>(HallMats + "/floor.mat");
        Material walls = AssetDatabase.LoadAssetAtPath<Material>(HallMats + "/walls.mat");
        int reskinned = 0;
        foreach (string n in new[] { "Floor" })
            reskinned += SetMaterial(n, floor);
        foreach (string n in new[] { "Floor (1)", "Plane", "Plane (1)", "Plane (2)", "Plane (3)" })
            reskinned += SetMaterial(n, walls);
        if (reskinned > 0) log.Add($"HallwayP2: reskinned {reskinned} floor/wall objects");

        GameObject boss = Find("CentipedeBoss");
        if (boss != null && boss.transform.Find("CentipedeBossModel") == null)
        {
            foreach (string n in new[] { "Head", "Segment 1", "Segment 2", "Segment 3", "Segment 4", "Segment 5", "Segment 6" })
            {
                Transform t = boss.transform.Find(n);
                if (t != null) RemoveRenderer(t.gameObject);   // keeps the colliders (hitboxes)
            }
            AddModel(BossFbx, boss.transform, "CentipedeBossModel", 4f, "Idle", "Pullback", "Acid", "Whip");
            if (boss.GetComponent<CentipedeBossAnimation>() == null)
                boss.AddComponent<CentipedeBossAnimation>();
            log.Add("HallwayP2: centipede boss model + animation (placeholder shapes hidden, hitboxes kept)");
        }
        Save(scene);
    }

    // ---------------------------------------------------------------- helpers
    // Instantiates a model under parent at the given WORLD scale, adds ModelAnimator with all its clips.
    static GameObject AddModel(string fbx, Transform parent, string name, float worldScale, string startClip, params string[] oneShots)
    {
        GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
        if (asset == null) { Warn($"missing {fbx}"); return null; }
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
        model.name = name;
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        Vector3 ps = parent.lossyScale;
        model.transform.localScale = new Vector3(worldScale / Safe(ps.x), worldScale / Safe(ps.y), worldScale / Safe(ps.z));

        Animator animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        animator.runtimeAnimatorController = null;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        var clips = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        var ma = model.GetComponent<ModelAnimator>();
        if (ma == null) ma = model.AddComponent<ModelAnimator>();
        var so = new SerializedObject(ma);
        var list = so.FindProperty("clips");
        list.arraySize = clips.Length;
        for (int i = 0; i < clips.Length; i++)
        {
            string shortName = clips[i].name.Substring(clips[i].name.LastIndexOf('|') + 1);
            var e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("name").stringValue = shortName;
            e.FindPropertyRelative("clip").objectReferenceValue = clips[i];
            e.FindPropertyRelative("loop").boolValue = !oneShots.Contains(shortName);
            e.FindPropertyRelative("speed").floatValue = 1f;
        }
        so.FindProperty("startClip").stringValue = startClip;
        so.ApplyModifiedPropertiesWithoutUndo();
        if (clips.Length == 0) Warn($"{Path.GetFileName(fbx)}: no animation clips found");
        return model;
    }

    static float Safe(float v) => Mathf.Abs(v) < 0.0001f ? 1f : v;

    static void RemoveRenderer(GameObject go)
    {
        var r = go.GetComponent<MeshRenderer>();
        if (r != null) Object.DestroyImmediate(r, true);
    }

    static int SetMaterial(string objectName, Material m)
    {
        GameObject go = Find(objectName);
        if (go == null || m == null) return 0;
        var r = go.GetComponent<Renderer>();
        if (r == null || r.sharedMaterial == m) return 0;
        r.sharedMaterial = m;
        return 1;
    }

    static void SetActive(string name, bool active)
    {
        GameObject go = Find(name);
        if (go != null) go.SetActive(active);
    }

    // finds an object (active or not) by exact name in the open scene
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
        Debug.LogWarning("Set Up L2 Models: " + msg);
    }
}
#endif
