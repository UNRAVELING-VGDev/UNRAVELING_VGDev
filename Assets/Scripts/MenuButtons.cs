using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuButtons : MonoBehaviour
{
  [SerializeField]
  private GameObject mainPanel;
  private GameObject currentPanel;

  public void Start()
  {
    currentPanel = mainPanel;
  }

  public void PlayLevel1()
  {
    CutsceneManager.Play("Intro", "Class204");
  }

  public void PlayLevel2()
  {
    CutsceneManager.Play("L1_to_L2", "HallwayP1");
  }

  // no cutscene between L2 and L3 yet, so this just fades into the library
  public void PlayLevel3()
  {
    ScreenFader.FadeToScene("Library");
  }

  public void PlayCredits()
  {
    SceneManager.LoadScene("creditTest");
  }

  public void ShowPanel(GameObject panel)
  {
    currentPanel.SetActive(false);
    panel.SetActive(true);
    currentPanel = panel;
  }

  public void PlayClickSound()
  {
      AudioManager.instance.playOneShot("menu_click");
  }

  public void Quit()
  {
    Debug.Log("Quit button pressed.");
    Application.Quit();
  }
}
