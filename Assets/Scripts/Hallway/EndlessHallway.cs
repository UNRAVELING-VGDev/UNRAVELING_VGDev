using System.Collections.Generic;
using UnityEngine;

// Builds an endless hallway out of section models (HallwayA, HallwayB...).
// Sections are laid end to end along this object's forward (+Z) axis, starting at this object's position.
// Sections far behind the player are recycled to the front, and each one is randomized when placed:
// random model, random left/right mirror, and random props removed.
//
// Setup: put this on an empty object at the start of the hallway (floor height, centered, facing down the hallway),
// drag the hallway models into Section Prefabs and the player into Player.
// Child objects in the models named "Prop_..." or "Locker_..." can be randomly removed.
public class EndlessHallway : MonoBehaviour
{
    [Header("Sections")]
    [SerializeField] private GameObject[] sectionPrefabs;
    [SerializeField] private Transform player;
    [Tooltip("How far ahead of the player the hallway is always built (meters).")]
    [SerializeField] private float buildAhead = 100f;
    [Tooltip("How far behind the player sections are kept before being recycled (meters).")]
    [SerializeField] private float keepBehind = 35f;
    [Tooltip("Where the first section starts, relative to this object (negative = behind it).")]
    [SerializeField] private float startOffset = -35f;

    [Header("Randomizing")]
    [SerializeField] private bool randomMirror = true;
    [Range(0f, 1f)] [SerializeField] private float propRemoveChance = 0.35f;
    [Range(0f, 1f)] [SerializeField] private float lockerRemoveChance = 0.1f;
    [Tooltip("0 = different every time.")]
    [SerializeField] private int seed = 0;

    [Header("Colliders")]
    [Tooltip("Adds mesh colliders to children with these names (floor, walls, ceiling).")]
    [SerializeField] private string[] colliderObjectNames = { "Shell", "Ceiling" };

    [Header("Lights")]
    [SerializeField] private GameObject lightPrefab;
    [SerializeField] private int lightsPerSection = 3;
    [SerializeField] private float lightHeight = 5.4f;
    [Tooltip("Overrides the light prefab's brightness (0 = keep the prefab's own).")]
    [SerializeField] private float lightIntensity = 8f;
    [SerializeField] private float lightRange = 16f;

    [Header("Red Lights")]
    [Tooltip("Extra red point lights per section, near the ceiling panels, alternating sides so the walls glow red.")]
    [SerializeField] private int redLightsPerSection = 3;
    [SerializeField] private Color redLightColor = new Color(1f, 0.06f, 0.05f);
    [SerializeField] private float redLightIntensity = 6f;
    [SerializeField] private float redLightRange = 10f;
    [SerializeField] private float redLightHeight = 4.6f;
    [Tooltip("How much the red lights flicker (0 = steady).")]
    [Range(0f, 1f)] [SerializeField] private float redFlicker = 0.35f;

    [Header("Fog (hides the far end)")]
    [SerializeField] private bool useFog = true;
    [SerializeField] private Color fogColor = new Color(0.04f, 0.005f, 0.01f);
    [SerializeField] private float fogDensity = 0.035f;
    [Tooltip("Paint the camera background in the fog color, so the far end and the windows fade to dark instead of showing the sky.")]
    [SerializeField] private bool fogBackground = true;

    private class Section
    {
        public GameObject root;
        public int prefabIndex;
        public float start;
        public float end;
    }

    private struct PrefabInfo
    {
        public Quaternion rotation;  // turns the model so it runs along +Z
        public Vector3 offset;       // moves the model so it starts at z = 0 and is centered on x
        public float length;
    }

    private readonly LinkedList<Section> active = new LinkedList<Section>();
    private readonly List<Stack<Section>> pools = new List<Stack<Section>>();
    private PrefabInfo[] infos;
    private System.Random rng;
    private float frontEnd;
    private readonly List<Light> redLights = new List<Light>();

    private void Start()
    {
        if (sectionPrefabs == null || sectionPrefabs.Length == 0)
        {
            Debug.LogError("EndlessHallway: no section prefabs assigned.", this);
            enabled = false;
            return;
        }
        if (player == null)
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        rng = seed == 0 ? new System.Random() : new System.Random(seed);

        if (useFog)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = fogColor;
            RenderSettings.fogDensity = fogDensity;

            Camera cam = player != null ? player.GetComponentInChildren<Camera>() : null;
            if (cam == null) cam = Camera.main;
            if (fogBackground && cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = fogColor;
            }
        }

        infos = new PrefabInfo[sectionPrefabs.Length];
        for (int i = 0; i < sectionPrefabs.Length; i++)
        {
            infos[i] = Measure(sectionPrefabs[i]);
            pools.Add(new Stack<Section>());
        }

        frontEnd = startOffset;
        UpdateSections();
    }

    private void Update()
    {
        UpdateSections();
        FlickerRedLights();
    }

    // creepy uneven flicker: mostly steady with occasional dips
    private void FlickerRedLights()
    {
        if (redFlicker <= 0f) return;
        float t = Time.time;
        for (int i = 0; i < redLights.Count; i++)
        {
            Light l = redLights[i];
            if (l == null || !l.isActiveAndEnabled) continue;
            float n = Mathf.PerlinNoise(t * 3f, i * 7.13f);
            float dip = n < 0.25f ? (0.25f - n) * 4f : 0f;
            l.intensity = redLightIntensity * (1f - redFlicker * dip);
        }
    }

    private void UpdateSections()
    {
        float playerZ = player != null ? transform.InverseTransformPoint(player.position).z : 0f;

        // build ahead
        int safety = 0;
        while (frontEnd < playerZ + buildAhead && safety++ < 50)
            AddSectionAtFront();

        // recycle behind
        while (active.Count > 1 && active.First.Value.end < playerZ - keepBehind)
        {
            Section s = active.First.Value;
            active.RemoveFirst();
            s.root.SetActive(false);
            pools[s.prefabIndex].Push(s);
        }
    }

    private void AddSectionAtFront()
    {
        int index = rng.Next(sectionPrefabs.Length);
        Section s = pools[index].Count > 0 ? pools[index].Pop() : CreateSection(index);

        s.start = frontEnd;
        s.end = frontEnd + infos[index].length;
        frontEnd = s.end;

        s.root.transform.localPosition = new Vector3(0f, 0f, s.start);
        s.root.transform.localRotation = Quaternion.identity;
        // mirroring flips left/right around the hallway's center line
        bool mirror = randomMirror && rng.NextDouble() < 0.5;
        s.root.transform.localScale = new Vector3(mirror ? -1f : 1f, 1f, 1f);

        Randomize(s.root.transform);
        s.root.SetActive(true);
        active.AddLast(s);
    }

    private Section CreateSection(int index)
    {
        GameObject root = new GameObject($"HallwaySection ({sectionPrefabs[index].name})");
        root.transform.SetParent(transform, false);

        GameObject model = Instantiate(sectionPrefabs[index], root.transform);
        model.transform.localRotation = infos[index].rotation;
        model.transform.localPosition = infos[index].offset;

        foreach (MeshFilter mf in model.GetComponentsInChildren<MeshFilter>(true))
        {
            if (!NameMatches(mf.name, colliderObjectNames) || mf.GetComponent<Collider>() != null) continue;
            MeshCollider mc = mf.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mf.sharedMesh;
        }

        if (lightPrefab != null && lightsPerSection > 0)
        {
            for (int i = 0; i < lightsPerSection; i++)
            {
                float z = infos[index].length * (i + 0.5f) / lightsPerSection;
                GameObject light = Instantiate(lightPrefab, root.transform);
                light.transform.localPosition = new Vector3(0f, lightHeight, z);
                Light l = light.GetComponentInChildren<Light>();
                if (l != null && lightIntensity > 0f)
                {
                    l.intensity = lightIntensity;
                    l.range = lightRange;
                }
            }
        }

        for (int i = 0; i < redLightsPerSection; i++)
        {
            float z = infos[index].length * (i + 0.25f) / redLightsPerSection;
            var go = new GameObject("RedLight");
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(i % 2 == 0 ? -2.8f : 2.8f, redLightHeight, z);
            Light l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = redLightColor;
            l.intensity = redLightIntensity;
            l.range = redLightRange;
            l.shadows = LightShadows.None;
            redLights.Add(l);
        }

        return new Section { root = root, prefabIndex = index };
    }

    // measures a model once: which way it runs, how long it is, and how to line it up
    private PrefabInfo Measure(GameObject prefab)
    {
        GameObject probe = Instantiate(prefab, Vector3.zero, Quaternion.identity);
        Bounds b = WorldBounds(probe);

        Quaternion rot = Quaternion.identity;
        if (b.size.x > b.size.z)
        {
            // model runs along X: turn it to run along Z
            rot = Quaternion.Euler(0f, 90f, 0f);
            probe.transform.rotation = rot;
            b = WorldBounds(probe);
        }

        Destroy(probe);
        return new PrefabInfo
        {
            rotation = rot,
            offset = new Vector3(-b.center.x, 0f, -b.min.z),
            length = b.size.z,
        };
    }

    private static Bounds WorldBounds(GameObject go)
    {
        Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = renderers[0].bounds;
        foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
        return b;
    }

    private void Randomize(Transform root)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name.StartsWith("Prop_"))
                t.gameObject.SetActive(rng.NextDouble() >= propRemoveChance);
            else if (t.name.StartsWith("Locker_"))
                t.gameObject.SetActive(rng.NextDouble() >= lockerRemoveChance);
        }
    }

    private static bool NameMatches(string name, string[] names)
    {
        foreach (string n in names)
            if (name == n) return true;
        return false;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(new Vector3(0f, 3.5f, startOffset + 50f), new Vector3(9.6f, 7f, 100f));
        Gizmos.DrawLine(Vector3.zero, Vector3.forward * 5f);
    }
}
