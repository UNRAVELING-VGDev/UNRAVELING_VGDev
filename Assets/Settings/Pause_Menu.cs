using UnityEngine;

public class Pause_Menu : MonoBehaviour
{
    public GameObject Container;
    public static bool PauseActive = false;

    // the scene's own cursor setup, put back on resume
    private CursorLockMode cursorLockBeforePause;
    private bool cursorVisibleBeforePause;

    void Awake()
    {
        Container.SetActive(false);
        PauseActive = false;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            // if pause is active, set to unpaused. if pause is not active, set to paused.
            SetPaused(!PauseActive);
        }
    }

    public void ResumeButton()
    {
        SetPaused(false);
    }

    public void MainMenuButton()
    {
        SetPaused(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        MinigameManager.ResetProgress();
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }

    /* If setting to paused: set the time scale to 0, show/unlock the cursor, and toggle the audio.
       If setting to unpaused: set the time scale to 1, put the cursor back how the scene had it, and toggle the audio. */
    public void SetPaused(bool isPaused)
    {
        if (isPaused == PauseActive) return;

        if (isPaused)
        {
            cursorLockBeforePause = Cursor.lockState;
            cursorVisibleBeforePause = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = cursorLockBeforePause;
            Cursor.visible = cursorVisibleBeforePause;
        }

        Container.SetActive(isPaused);
        Time.timeScale = isPaused ? 0 : 1;
        PauseActive = isPaused;
        AudioManager.instance.togglePause();
    }
}
