using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class CreditsScroller : MonoBehaviour
{
  [SerializeField]
  private float scrollSpeed = 80f;

  [SerializeField]
  private float holdDurationToSkip = 3f;

  [SerializeField]
  private Image skipProgressImage;

  [SerializeField]
  private GameObject skipPromptUI;

  [SerializeField]
  private float buffer = 20f;

  private RectTransform rectTransform;
  private float endYPosition;
  private float currentHoldTime = 0f;
  private bool isSkipping = false;

  void Start()
  {
    rectTransform = GetComponent<RectTransform>();

    LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);

    float canvasHeight = GetComponentInParent<Canvas>().GetComponent<RectTransform>().rect.height;
    Debug.Log($"canvasHeight: {canvasHeight}");
    Debug.Log(rectTransform.rect.height);
    endYPosition = rectTransform.rect.height + canvasHeight + buffer;

    if (skipProgressImage != null)
    {
      skipProgressImage.fillAmount = 0f;
    }
  }

  void Update()
  {
    if (isSkipping)
      return;

    rectTransform.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;

    if (rectTransform.anchoredPosition.y >= endYPosition)
    {
      FinishCredits();
      return;
    }

    if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
    {
      currentHoldTime += Time.deltaTime;

      if (skipProgressImage != null)
      {
        skipProgressImage.fillAmount = currentHoldTime / holdDurationToSkip;
      }

      if (currentHoldTime >= holdDurationToSkip)
      {
        FinishCredits();
      }
    }
    else if (currentHoldTime > 0f)
    {
      currentHoldTime = Mathf.Max(0f, currentHoldTime - Time.deltaTime);

      if (skipProgressImage != null)
      {
        skipProgressImage.fillAmount = currentHoldTime / holdDurationToSkip;
      }
    }
  }

  private void FinishCredits()
  {
    isSkipping = true;
    SceneManager.LoadScene("MainMenu");
  }
}
