using UnityEngine;
using UnityEngine.Events;


public class PickupItem : MonoBehaviour
{
    [Tooltip("The image shown full-screen when the player picks this up")]
    public Sprite image;

    [Tooltip("Optional: anything else that should happen when this is picked up")]
    public UnityEvent onPickedUp;

    public void PickUp()
    {
        onPickedUp?.Invoke();
        gameObject.SetActive(false);   // remove it from the scene
    }
}