using UnityEngine;
using UnityEngine.Video;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// To play a cutscene, call CutsceneManager.Play(clipName, sceneAfter);
// clipName is the file name of a VideoClip in the CutsceneManager object's Cutscenes list (in the Cutscenes scene),
// sceneAfter is the scene to load when the cutscene ends or is skipped.
// Example: CutsceneManager.Play("Intro", "Class204");
// If no clip with that name is found, it logs a warning and goes straight to sceneAfter.
// Transitions in and out fade through black (see ScreenFader).
public class CutsceneManager : MonoBehaviour
{
    [SerializeField]
    private VideoPlayer videoPlayer;
    [SerializeField]
    private VideoClip[] cutscenes;
    [SerializeField]
    private AudioSource audioSource;

    private static string cutsceneName = "";
    private static string nextScene = "MainMenu";

    private const float HoldToSkipSeconds = 5f;

    private bool ending = false;
    private VideoFMODAudio fmodAudio;
    private float musicVolume = 1f;
    private bool shown = false;
    private float holdTime = 0f;

    public static void Play(string clipName, string sceneAfter)
    {
        cutsceneName = clipName;
        nextScene = sceneAfter;
        // hold: stay black until the video's first frame is showing
        ScreenFader.FadeToScene("Cutscenes", hold: true);
    }

    private void Start()
    {
        // previous scene may have paused the game or locked the cursor
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        VideoClip clip = System.Array.Find(cutscenes, c => c != null && c.name == cutsceneName);
        if (clip == null)
        {
            Debug.LogWarning($"CutsceneManager: no cutscene named '{cutsceneName}' in the Cutscenes list, skipping to '{nextScene}'.");
            EndCutscene();
            return;
        }

        videoPlayer.playOnAwake = false;
        videoPlayer.skipOnDrop = true;
        videoPlayer.waitForFirstFrame = true;

        videoPlayer.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        // Unity's built-in audio is off in this project (FMOD does all the sound), so the video's music
        // is handed to VideoFMODAudio, which plays it through FMOD.
        videoPlayer.audioOutputMode = VideoAudioOutputMode.APIOnly;
        videoPlayer.controlledAudioTrackCount = 1;
        videoPlayer.EnableAudioTrack(0, true);
        fmodAudio = GetComponent<VideoFMODAudio>();
        if (fmodAudio == null) fmodAudio = gameObject.AddComponent<VideoFMODAudio>();

        videoPlayer.clip = clip;
        videoPlayer.prepareCompleted += OnPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.Prepare();
    }

    private void Update()
    {
        // music fades out with the picture
        if (ending && fmodAudio != null)
        {
            musicVolume = Mathf.MoveTowards(musicVolume, 0f, Time.unscaledDeltaTime / 0.5f);
            fmodAudio.SetVolume(musicVolume);
        }

        // fade in once the video is actually on screen
        if (!shown && videoPlayer.isPlaying && videoPlayer.frame > 0)
        {
            shown = true;
            ScreenFader.Release();
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            Skip();

        Mouse mouse = Mouse.current;
        if (mouse != null && mouse.leftButton.isPressed)
        {
            holdTime += Time.unscaledDeltaTime;
            if (holdTime >= HoldToSkipSeconds)
                Skip();
        }
        else
        {
            holdTime = 0f;
        }
    }

    private void OnPrepared(VideoPlayer vp)
    {
        vp.prepareCompleted -= OnPrepared;
        if (fmodAudio != null) fmodAudio.Begin(vp);
        vp.Play();
    }

    private void OnVideoFinished(VideoPlayer vp) => EndCutscene();

    public void Skip() => EndCutscene();

    private void EndCutscene()
    {
        if (ending) return;
        ending = true;

        videoPlayer.loopPointReached -= OnVideoFinished;
        videoPlayer.prepareCompleted -= OnPrepared;
        // video keeps playing underneath while the screen fades out
        ScreenFader.FadeToScene(nextScene);
    }
}
