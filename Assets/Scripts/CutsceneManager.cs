using System.IO;
using UnityEngine;
using UnityEngine.Video;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// To play a cutscene, call CutsceneManager.Play(clipName, sceneAfter);
// clipName is the file name of a VideoClip in the CutsceneManager object's Cutscenes list (in the Cutscenes scene),
// sceneAfter is the scene to load when the cutscene ends or is skipped.
// Example: CutsceneManager.Play("Intro", "Class204");
// If no clip with that name is found, it logs a warning and goes straight to sceneAfter.
// Transitions in and out fade through black (see ScreenFader).
// The video plays without sound. Its audio is a separate file, StreamingAssets/Cutscenes/<clipName>.ogg,
// streamed through FMOD and started on the video's first frame.
public class CutsceneManager : MonoBehaviour
{
    [SerializeField]
    private VideoPlayer videoPlayer;
    [SerializeField]
    private VideoClip[] cutscenes;
    [SerializeField]
    private Image skipProgressImage;
    [SerializeField]
    private Graphic skipPrompt;

    private static string cutsceneName = "";
    private static string nextScene = "MainMenu";

    private const float HoldToSkipSeconds = 5f;
    private const float AudioFadeSeconds = 0.5f;
    private const float SkipPromptSeconds = 3f;
    private const float SkipPromptFadeSeconds = 1f;

    private bool ending = false;
    private bool shown = false;
    private float holdTime = 0f;
    private float shownTime;
    private bool promptFaded = false;
    private float audioVolume = 1f;

    private FMOD.Sound sound;
    private FMOD.Channel channel;
    private FMOD.Studio.Bus musicBus;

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
        videoPlayer.audioOutputMode = VideoAudioOutputMode.None;

        LoadAudio(clip.name);

        videoPlayer.clip = clip;
        videoPlayer.prepareCompleted += OnPrepared;
        videoPlayer.loopPointReached += OnVideoFinished;
        videoPlayer.Prepare();
    }

    // opens the cutscene's audio as a paused FMOD stream; it starts once the video is on screen
    private void LoadAudio(string clipName)
    {
        string path = Path.Combine(Application.streamingAssetsPath, "Cutscenes", clipName + ".ogg");
        FMOD.System core = FMODUnity.RuntimeManager.CoreSystem;
        FMOD.RESULT result = core.createSound(path, FMOD.MODE.CREATESTREAM, out sound);
        if (result != FMOD.RESULT.OK)
        {
            Debug.LogWarning($"CutsceneManager: couldn't open cutscene audio '{path}' ({result}), playing without sound.");
            return;
        }
        // play through bus:/Music so the music volume setting applies
        musicBus = FMODUnity.RuntimeManager.GetBus("bus:/Music");
        musicBus.lockChannelGroup();
        FMODUnity.RuntimeManager.StudioSystem.flushCommands();
        musicBus.getChannelGroup(out FMOD.ChannelGroup music);
        core.playSound(sound, music, true, out channel);
    }

    private void Update()
    {
        // audio fades out with the picture
        if (ending && channel.hasHandle())
        {
            audioVolume = Mathf.MoveTowards(audioVolume, 0f, Time.unscaledDeltaTime / AudioFadeSeconds);
            channel.setVolume(audioVolume);
        }

        // fade in and start the audio once the video is actually on screen
        if (!shown && videoPlayer.isPlaying && videoPlayer.frame > 0)
        {
            shown = true;
            shownTime = Time.unscaledTime;
            ScreenFader.Release();
            if (channel.hasHandle())
            {
                channel.setPosition((uint)(videoPlayer.time * 1000), FMOD.TIMEUNIT.MS);
                channel.setPaused(false);
            }
        }

        if (shown && !promptFaded && skipPrompt != null && Time.unscaledTime - shownTime >= SkipPromptSeconds)
        {
            promptFaded = true;
            skipPrompt.CrossFadeAlpha(0f, SkipPromptFadeSeconds, true);
        }

        Keyboard kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
            Skip();

        if (kb != null && kb.spaceKey.isPressed)
            holdTime += Time.unscaledDeltaTime;
        else
            holdTime = Mathf.Max(0f, holdTime - Time.unscaledDeltaTime);

        if (skipProgressImage != null)
            skipProgressImage.fillAmount = holdTime / HoldToSkipSeconds;

        if (holdTime >= HoldToSkipSeconds)
            Skip();
    }

    private void OnPrepared(VideoPlayer vp)
    {
        vp.prepareCompleted -= OnPrepared;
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

    private void OnDestroy()
    {
        if (channel.hasHandle()) channel.stop();
        if (sound.hasHandle()) sound.release();
        if (musicBus.isValid()) musicBus.unlockChannelGroup();
    }
}
