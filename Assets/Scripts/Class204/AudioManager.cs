using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.SceneManagement;
using FMODUnity;
using FMOD.Studio;
using Unity.VisualScripting;

public class AudioManager : MonoBehaviour
{
    public static AudioManager instance { get; private set; }
        
    [Header("General")]
    [SerializeField] private EventReference clayDodgeSFX;
    [SerializeField] private EventReference clayHurtSFX;
    [SerializeField] private EventReference clayHeartbeatSFX;

    [SerializeField] private EventReference menuMusic;
    [SerializeField] private EventReference menuClickSFX;

    [SerializeField] private EventReference pauseSnapshot;

    [Header("Level 01")]
    [SerializeField] private EventReference level01Music;

    [SerializeField] private EventReference diverSFX;
    [SerializeField] private EventReference weaverSFX;
    [SerializeField] private EventReference teacherStaredownSFX;
    [SerializeField] private EventReference teacherChalkWriteSFX;

    [Header("Level 02")]
    [SerializeField] private EventReference level02Music;
    [SerializeField] private EventReference level02BossMusic;

    [SerializeField] private EventReference hallMonitorDash;
    [SerializeField] private EventReference fireflyBuzz;

    [Header("Level 03")]
    [SerializeField] private EventReference level03Music;

    [Header("Credit")]
    [SerializeField] private EventReference creditMusic;


    private EventInstance menuMusicInstance;
    private EventInstance level01MusicInstance;
    private EventInstance level02MusicInstance;
    private EventInstance level02BossMusicInstance;
    private EventInstance level03MusicInstance;
    private EventInstance creditMusicInstance;
    private EventInstance teacherStaredownSFXInstance;
    private EventInstance clayHeartbeatSFXInstance;


    private EventInstance pauseSnapshotInstance;
    private bool isPauseSnapshotActive;

    private static readonly EVENT_CALLBACK level01MusicCallback = OnLevel01MusicMarker;
    private static volatile bool level01MusicEndReached;
    public bool Level01MusicEnded => level01MusicEndReached;

    void Awake()
    {
        // Who up singling their ton
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (instance != this)
        {
            Destroy(gameObject);
        }
    }

    void Start()
    {
        setBusVolume("Music", getBusVolume("Music"));
        setBusVolume("SFX", getBusVolume("SFX"));
    }

    // volume is 0..1 and is remembered between sessions
    public void setBusVolume(string bus, float volume)
    {
        RuntimeManager.GetBus("bus:/" + bus).setVolume(volume);
        PlayerPrefs.SetFloat("volume_" + bus, volume);
    }

    public float getBusVolume(string bus)
    {
        return PlayerPrefs.GetFloat("volume_" + bus, 1f);
    }

    void OnEnable()
    {
        LevelClock.onStageChange += OnStageChange;
        SceneManager.sceneLoaded += OnSceneLoaded;
        LoseState.onGameOver += OnGameOver;

        menuMusicInstance = CreateInstance(menuMusic);
        level01MusicInstance = CreateInstance(level01Music);
        level01MusicInstance.setCallback(level01MusicCallback, EVENT_CALLBACK_TYPE.TIMELINE_MARKER);
        level02MusicInstance = CreateInstance(level02Music);
        level02BossMusicInstance = CreateInstance(level02BossMusic);
        level03MusicInstance = CreateInstance(level03Music);
        creditMusicInstance = CreateInstance(creditMusic);


        teacherStaredownSFXInstance = CreateInstance(teacherStaredownSFX);
        clayHeartbeatSFXInstance = CreateInstance(clayHeartbeatSFX);
        pauseSnapshotInstance = CreateInstance(pauseSnapshot);
    }

    void OnDisable()
    {
        LevelClock.onStageChange -= OnStageChange;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        LoseState.onGameOver -= OnGameOver;
        menuMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        level01MusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        level02MusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        level02BossMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        level03MusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        creditMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
        if (clayHeartbeatSFXInstance.isValid())
        {
            clayHeartbeatSFXInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            clayHeartbeatSFXInstance.release();
            clayHeartbeatSFXInstance.clearHandle();
        }
        if (pauseSnapshotInstance.isValid())
        {
            pauseSnapshotInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
            pauseSnapshotInstance.release();
            pauseSnapshotInstance.clearHandle();
        }
        isPauseSnapshotActive = false;
    }


    public void playOneShot(string sound, Vector3? worldPos = null)
    {
        switch (sound)
        {
            case "clay_dodge":
                playOneShot(clayDodgeSFX, worldPos);
                break;

            case "clay_hurt":
                playOneShot(clayHurtSFX);
                break;

            case "teacher_chalk":
                playOneShot(teacherChalkWriteSFX, worldPos);
                break;

            case "menu_click":
                playOneShot(menuClickSFX);
                break;

            case "hall_monitor_dash":
                playOneShot(hallMonitorDash);
                break;

            default:
                return;
        }
    }

    public void playOneShotAttached(string sound, GameObject target)
    {
        switch (sound)
        {
            case "diver":
                RuntimeManager.PlayOneShotAttached(diverSFX, target);
                break;

            case "weaver":
                RuntimeManager.PlayOneShotAttached(weaverSFX, target);
                break;

            case "hall_monitor_dash":
                RuntimeManager.PlayOneShotAttached(hallMonitorDash, target);
                break;
        }
    }

    public void playOneShot(EventReference sound, Vector3? worldPos = null)
    {
        Vector3 position = worldPos ?? Camera.main.transform.position;
        RuntimeManager.PlayOneShot(sound, position);
    }

    public EventInstance startAttached(string sound, GameObject target)
    {
        EventReference eventReference;
        switch (sound)
        {
            case "firefly_buzz":
                eventReference = fireflyBuzz;
                break;

            default:
                return default;
        }

        EventInstance eventInstance = CreateInstance(eventReference);
        RuntimeManager.AttachInstanceToGameObject(eventInstance, target);
        eventInstance.start();
        return eventInstance;
    }

    public EventInstance CreateInstance(EventReference eventReference)
    {
        EventInstance eventInstance = RuntimeManager.CreateInstance(eventReference); 
        return eventInstance;
    }

    public void startEvent(string sound)
    {
        switch (sound)
        {
            case "heartbeat":
                clayHeartbeatSFXInstance.start();
                break;

            case "menu_music":
                menuMusicInstance.start();
                break;

            case "level01_music":
                setGlobalParameter("Level 01 Music End", 0);
                level01MusicInstance.start();
                break;

            case "level02_music":
                level02MusicInstance.start();
                break;

            case "level02_boss_music":
                setGlobalParameter("level 02 boss music end", 0);
                level02BossMusicInstance.start();
                break;

            case "level03_music":
                level03MusicInstance.start();
                break;

            case "credit_music":
                creditMusicInstance.start();
                break;

            case "teacher_staredown":
                setGlobalParameter("Teacher Stare End", 0);
                teacherStaredownSFXInstance.start();
                break;
        }
    }

    public void stopEvent(string sound)
    {
        switch (sound)
        {
            case "heartbeat":
                clayHeartbeatSFXInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "menu_music":
                menuMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "level01_music":
                level01MusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "level02_music":
                level02MusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "level02_boss_music":
                level02BossMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "level03_music":
                level03MusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "credit_music":
                creditMusicInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;

            case "teacher_staredown":
                teacherStaredownSFXInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
                break;
        }
    }

    public void setHeartbeatPitch(float pitch)
    {
        if (clayHeartbeatSFXInstance.isValid())
            clayHeartbeatSFXInstance.setPitch(pitch);
    }

    public void setGlobalParameter(string parameter, float value)
    {
        RuntimeManager.StudioSystem.setParameterByName(parameter, value);
    }

    public bool isEventPlaying(string sound)
    {
        EventInstance eventInstance;
        switch (sound)
        {
            case "level01_music":
                eventInstance = level01MusicInstance;
                break;

            case "level02_music":
                eventInstance = level02MusicInstance;
                break;

            case "level02_boss_music":
                eventInstance = level02BossMusicInstance;
                break;

            case "level03_music":
                eventInstance = level03MusicInstance;
                break;

            case "credit_music":
                eventInstance = creditMusicInstance;
                break;

            default:
                return false;
        }

        eventInstance.getPlaybackState(out PLAYBACK_STATE state);
        return state != PLAYBACK_STATE.STOPPED;
    }

    [AOT.MonoPInvokeCallback(typeof(EVENT_CALLBACK))]
    static FMOD.RESULT OnLevel01MusicMarker(EVENT_CALLBACK_TYPE type, IntPtr instancePtr, IntPtr parameterPtr)
    {
        var marker = Marshal.PtrToStructure<TIMELINE_MARKER_PROPERTIES>(parameterPtr);
        if ((string)marker.name == "End")
            level01MusicEndReached = true;
        return FMOD.RESULT.OK;
    }

    public void triggerEnd(string eventName)
    {
        if (eventName == "Level 01 Music")
            level01MusicEndReached = false;

        setGlobalParameter(eventName + " End", 1);
    }

    public void togglePause()
    {
        FMOD.RESULT result = isPauseSnapshotActive
            ? pauseSnapshotInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT)
            : pauseSnapshotInstance.start();
        isPauseSnapshotActive = !isPauseSnapshotActive;
    }


    void OnGameOver()
    {
        RuntimeManager.GetBus("bus:/").stopAllEvents(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu")
        {
            stopEvent("level01_music");
            stopEvent("teacher_staredown");
            stopEvent("level02_music");
            stopEvent("level02_boss_music");
            stopEvent("level03_music");
            stopEvent("credit_music");
            startEvent("menu_music");
        }
        else
        {
            stopEvent("menu_music");
        }

        if (scene.name == "HallwayP1" && !isEventPlaying("level02_music"))
        {
            startEvent("level02_music");
        }
        else if (scene.name == "HallwayP2" && !isEventPlaying("level02_boss_music"))
        {
            stopEvent("level02_music");
            startEvent("level02_boss_music");
        }
        else if (scene.name == "Library" && !isEventPlaying("level03_music"))
        {
            startEvent("level03_music");
        }
        else if (scene.name == "Credits" && !isEventPlaying("credit_music"))
        {
          startEvent("credit_music");
        }
    }

    void OnStageChange(int stage)
    {
        if (stage == 1)
        {
            Debug.Log("i think the game started.. maybe just me tho");
            startEvent("level01_music");
        }
        else if (stage == 4)
        {
            startEvent("teacher_staredown");
        }

        Debug.Log("[AudioManager] Switching to Stage " + stage);
        setGlobalParameter("Level 01 Suspicion Intensity", stage-1);
    }
    
}
