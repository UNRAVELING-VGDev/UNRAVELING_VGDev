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
