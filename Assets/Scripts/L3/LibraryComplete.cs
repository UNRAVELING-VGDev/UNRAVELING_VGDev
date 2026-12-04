using UnityEngine;

// Goes on the mirror. Walking toward it ramps up the paranoia screen effect and the heartbeat;
// getting very close plays the L3_End cutscene, which then goes to the main menu.
public class LibraryComplete : MonoBehaviour
{
    [Tooltip("Distance from the mirror where the effects start.")]
    [SerializeField] private float effectStartDistance = 15f;
    [Tooltip("Distance from the mirror that plays the ending.")]
    [SerializeField] private float endDistance = 1.5f;
    [Tooltip("Heartbeat speed right at the mirror (1 = normal).")]
    [SerializeField] private float maxHeartrateMultiplier = 2f;
    [SerializeField] private string nextScene = "MainMenu";

    private static readonly int Closeness = Shader.PropertyToID("_Closeness");

    private Transform player;
    private Material mirrorMaterial;
    private Vector3 halfSize;
    private bool heartbeatPlaying = false;
    private bool won = false;

    private void Start()
    {
        player = FindFirstObjectByType<LibraryPlayer>().transform;
        halfSize = GetComponent<MeshFilter>().sharedMesh.bounds.extents;
        mirrorMaterial = GetComponent<Renderer>().material;
        ParanoiaVFXFeature.SetTension(0f);
    }

    private void Update()
    {
        if (won) return;

        float distance = DistanceToMirror(player.position);
        float closeness = Mathf.InverseLerp(effectStartDistance, endDistance, distance);

        ParanoiaVFXFeature.SetTension(closeness);
        SetHeartbeat(closeness);
        mirrorMaterial.SetFloat(Closeness, closeness);

        if (distance <= endDistance) Win();
    }

    // distance to the nearest point on the mirror's surface, so walking up to any part of it counts
    private float DistanceToMirror(Vector3 point)
    {
        Vector3 local = transform.InverseTransformPoint(point);
        local.x = Mathf.Clamp(local.x, -halfSize.x, halfSize.x);
        local.y = 0f;
        local.z = Mathf.Clamp(local.z, -halfSize.z, halfSize.z);
        return Vector3.Distance(point, transform.TransformPoint(local));
    }

    private void SetHeartbeat(float closeness)
    {
        if (closeness > 0f && !heartbeatPlaying) AudioManager.instance.startEvent("heartbeat");
        else if (closeness <= 0f && heartbeatPlaying) AudioManager.instance.stopEvent("heartbeat");
        heartbeatPlaying = closeness > 0f;

        AudioManager.instance.setGlobalParameter("Heartbeat Intensity", closeness);
        AudioManager.instance.setHeartbeatPitch(1f + closeness * (maxHeartrateMultiplier - 1f));
    }

    public void Win()
    {
        if (won) return;
        won = true;

        StopEffects();
        AudioManager.instance.stopEvent("level03_music");
        CutsceneManager.Play("L3_End", nextScene);
    }

    private void OnDestroy() => StopEffects();

    private void StopEffects()
    {
        ParanoiaVFXFeature.SetTension(0f);
        if (heartbeatPlaying && AudioManager.instance != null) AudioManager.instance.stopEvent("heartbeat");
        heartbeatPlaying = false;
    }
}
