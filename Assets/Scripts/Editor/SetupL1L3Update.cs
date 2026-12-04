#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Tools > Set Up Paranoia Bar + Orbs + Library
// - new paranoia bar (skill check style) in Class204 and HallwayP2, replacing the butterfly sprites
// - healing particles in L1 become small glowing orbs instead of pink balls
// - the library (L3) gets a working first-person player so it can be walked through
// Safe to run more than once.
public static class SetupL1L3Update
{
    const string BarDir = "Assets/Sprites/UI/ParanoiaBar";
    const string HealingPrefab = "Assets/Prefab/HealingParticle.prefab";
    const string OrbMat = "Assets/Materials/HealingOrbGlow.mat";
    static readonly string[] BarScenes = { "Assets/Scenes/Class204.unity", "Assets/Scenes/Hallway/HallwayP2.unity" };
    const string LibraryScene = "Assets/Scenes/Library.unity";

    static readonly List<string> log = new List<string>();

    [MenuItem("Tools/Set Up Paranoia Bar + Orbs + Library")]
    public static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        log.Clear();
        SceneSetup[] previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            ImportSprites();
            foreach (string path in BarScenes) SetupBar(path);
            SetupOrbs();
            SetupLibrary();
        }
        finally
        {
            AssetDatabase.SaveAssets();
            if (previous != null && previous.Length > 0)
                EditorSceneManager.RestoreSceneManagerSetup(previous);
        }
        Debug.Log("Set Up Paranoia Bar + Orbs + Library finished:\n- " + string.Join("\n- ", log));
    }

    // ---------------------------------------------------------------- paranoia bar
    static void ImportSprites()
    {
        foreach (string name in new[] { "ParanoiaBarFrame", "ParanoiaBarFill", "ParanoiaButterfly" })
        {
            string path = $"{BarDir}/{name}.png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Warn($"missing {path}"); continue; }
            if (ti.textureType == TextureImporterType.Sprite && !ti.mipmapEnabled) continue;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
    }

    static Sprite LoadSprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{BarDir}/{name}.png");

    static void SetupBar(string scenePath)
    {
        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        ParanoiaMeter meter = Object.FindFirstObjectByType<ParanoiaMeter>(FindObjectsInactive.Include);
        ParanoiaUI[] old = Object.FindObjectsByType<ParanoiaUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (old.Length == 0) { Warn($"{scene.name}: no old paranoia UI found"); return; }
        Canvas canvas = old[0].GetComponentInParent<Canvas>(true);
        if (canvas == null) { Warn($"{scene.name}: paranoia UI has no canvas"); return; }
        canvas = canvas.rootCanvas;

        // old sprite butterfly off (ParanoiaMeter can still call it; it just isn't shown)
        foreach (ParanoiaUI ui in old)
        {
            Transform top = ui.transform;
            while (top.parent != null && top.parent != canvas.transform && top.parent.GetComponent<ParanoiaUI>() != null) top = top.parent;
            top.gameObject.SetActive(false);
        }

        Transform existing = canvas.transform.Find("ParanoiaBar");
        if (existing != null) Object.DestroyImmediate(existing.gameObject);

        var root = new GameObject("ParanoiaBar", typeof(RectTransform)).GetComponent<RectTransform>();
        root.SetParent(canvas.transform, false);
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(50f, -45f);
        root.sizeDelta = new Vector2(520f, 120f);

        Image track = MakeImage("Track", root, LoadSprite("ParanoiaBarFrame"), new Vector2(95f, 0f), new Vector2(410f, 53f), new Vector2(0f, 0.5f));
        Image fill = MakeImage("Fill", root, LoadSprite("ParanoiaBarFill"), new Vector2(95f, 0f), new Vector2(410f, 53f), new Vector2(0f, 0.5f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.fillOrigin = (int)Image.OriginHorizontal.Left;
        fill.fillAmount = 0f;
        Image moth = MakeImage("Moth", root, LoadSprite("ParanoiaButterfly"), new Vector2(72f, 0f), new Vector2(165f, 110f), new Vector2(0.5f, 0.5f));

        var bar = root.gameObject.AddComponent<ParanoiaBar>();
        var so = new SerializedObject(bar);
        so.FindProperty("meter").objectReferenceValue = meter;
        so.FindProperty("fill").objectReferenceValue = fill;
        so.FindProperty("moth").objectReferenceValue = moth.rectTransform;
        so.ApplyModifiedPropertiesWithoutUndo();

        log.Add($"{scene.name}: new paranoia bar (old butterfly sprites hidden)");
        Save(scene);
    }

    static Image MakeImage(string name, RectTransform parent, Sprite sprite, Vector2 pos, Vector2 size, Vector2 pivot)
    {
        var rt = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        Image img = rt.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.preserveAspect = true;
        return img;
    }

    // ---------------------------------------------------------------- healing orbs
    static void SetupOrbs()
    {
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(OrbMat);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, OrbMat);
        }
        // warm, soft glow; the scene's bloom turns the bright emission into a halo
        mat.SetColor("_BaseColor", new Color(1f, 0.93f, 0.78f));
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.5f) * 4.5f);
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        mat.SetFloat("_Smoothness", 0f);
        EditorUtility.SetDirty(mat);

        GameObject root = PrefabUtility.LoadPrefabContents(HealingPrefab);
        try
        {
            const float oldScale = 0.49f, newScale = 0.22f;
            bool first = Mathf.Abs(root.transform.localScale.x - newScale) > 0.001f;
            root.transform.localScale = Vector3.one * newScale;
            var col = root.GetComponent<SphereCollider>();
            if (col != null && first) col.radius = 0.5f * oldScale / newScale;   // same catch size as before
            var mr = root.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
            PrefabUtility.SaveAsPrefabAsset(root, HealingPrefab);
            log.Add("HealingParticle: small glowing orb (catch size unchanged)");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ---------------------------------------------------------------- library
    static void SetupLibrary()
    {
        var scene = EditorSceneManager.OpenScene(LibraryScene, OpenSceneMode.Single);
        GameObject player = null;
        foreach (CharacterController cc in Object.FindObjectsByType<CharacterController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            player = cc.gameObject;
        if (player == null) { Warn("Library: no player with a CharacterController"); return; }
        int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(player);
        if (player.GetComponent<LibraryPlayer>() == null) player.AddComponent<LibraryPlayer>();
        var mr = player.GetComponent<MeshRenderer>();
        if (mr != null) mr.enabled = false;   // the capsule placeholder body
        log.Add($"Library: {player.name} can walk now (WASD, mouse look, Shift to go faster){(removed > 0 ? ", removed its missing script" : "")}");
        Save(scene);
    }

    // ---------------------------------------------------------------- helpers
    static void Save(UnityEngine.SceneManagement.Scene scene)
    {
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void Warn(string msg)
    {
        log.Add("WARNING: " + msg);
        Debug.LogWarning("Set Up Paranoia Bar + Orbs + Library: " + msg);
    }
}
#endif
