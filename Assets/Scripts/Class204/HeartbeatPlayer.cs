using UnityEngine;


//Object component that plays heartbeat sounds, scaled by paranoia
public class HeartbeatPlayer : MonoBehaviour
{
    //max heartrate should never be below 1.0f
    [SerializeField]
    private float maxHeartrateMultiplier = 2.0f;
    [SerializeField]
    private AudioSource source;
    private ParanoiaMeter pm;
    private bool isPlaying;
    private static HeartbeatPlayer _instance;

    //call HeartbeatPlayer.Instance()._somefunction_ to use any of its functions
    public static HeartbeatPlayer Instance()
    {
        return _instance;
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
        } 
        else if (_instance != this)
        {
            Destroy(this);
            return;
        }
        pm = FindFirstObjectByType<ParanoiaMeter>();
        if (pm == null)
        {
            Debug.LogWarning("Paranoia Meter not found in scene, destroying heartbeat player");
            Destroy(this);
            return;
        }
        if (maxHeartrateMultiplier < 1.0f)
        {
            maxHeartrateMultiplier = 1.0f;
        }
    }

    void Update()
    {
        if (pm == null || AudioManager.instance == null) return;

        if (pm.paranoiaLevel > 0f && !isPlaying) PlayHeartbeat();
        else if (pm.paranoiaLevel <= 0f && isPlaying) StopHeartbeat();

        AudioManager.instance.setGlobalParameter("Heartbeat Intensity", pm.Normalized);

        //pitch is playback speed, 1.0 is baseline speed
        AudioManager.instance.setHeartbeatPitch((pm.Normalized * (maxHeartrateMultiplier - 1.0f)) + 1.0f);
    }

    public void PlayHeartbeat()
    {
        AudioManager.instance.startEvent("heartbeat");
        isPlaying = true;
    }

    public void StopHeartbeat()
    {
        AudioManager.instance.stopEvent("heartbeat");
        isPlaying = false;
    }

    private void OnDisable()
    {
        if (_instance == this)
            StopHeartbeat();
    }
}
