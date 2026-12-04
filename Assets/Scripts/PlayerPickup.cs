using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using TMPro;

// Put this on the player's camera.
// Look at a PickupItem, press E to pick it up and see its image full-screen, press E again to close.
public class PlayerPickup : MonoBehaviour
{
    [Header("Picking up")]
    [SerializeField] private float reach = 3f;                 // how close the player has to be
    [SerializeField] private KeyCode pickupKey = KeyCode.E;
    [Tooltip("Tick to print what the player is looking at in the Console (for testing)")]
    [SerializeField] private bool debugLookAt = false;

    [Header("UI")]
    [SerializeField] private GameObject prompt;                // e.g. text "Press E to pick up"
    [SerializeField] private GameObject viewer;                // full-screen panel shown after picking up
    [SerializeField] private Image viewerImage;                // the Image inside that panel
    [SerializeField] private TMP_Text counterText;             // optional, e.g. "2 / 5"

    [Header("While looking at a picked-up image")]
    [Tooltip("Scripts to switch off while the image is open, e.g. the player's look and movement scripts")]
    [SerializeField] private Behaviour[] disableWhileViewing;

    [Header("Events")]
    public UnityEvent onAllCollected;                          // fires once every item has been picked up

    private int collected;
    private int total;
    private bool viewing;
    private string lastSeen;

    private void Start()
    {
        // tell us clearly which slot is empty instead of crashing later
        if (prompt == null) Debug.LogWarning("PlayerPickup: the Prompt slot is empty", this);
        if (viewer == null) Debug.LogWarning("PlayerPickup: the Viewer slot is empty (drag the Panel in)", this);
        if (viewerImage == null) Debug.LogWarning("PlayerPickup: the Viewer Image slot is empty (drag the Image inside the Panel in)", this);

        total = FindObjectsByType<PickupItem>(FindObjectsSortMode.None).Length;
        if (prompt != null) prompt.SetActive(false);
        if (viewer != null) viewer.SetActive(false);
        UpdateCounter();
    }

    private void Update()
    {
        if (viewing) {
            if (Input.GetKeyDown(pickupKey)) CloseViewer();
            return;
        }

        PickupItem target = null;
        if (Physics.Raycast(transform.position, transform.forward, out RaycastHit hit, reach)) {
            target = hit.collider.GetComponentInParent<PickupItem>();
        }

        if (debugLookAt) {
            string seen = hit.collider != null ? hit.collider.name : "nothing (within reach)";
            if (seen != lastSeen) {
                Debug.Log($"PlayerPickup looking at: {seen}" + (target != null ? "  -> can pick up" : ""), this);
                lastSeen = seen;
            }
        }

        if (prompt != null) prompt.SetActive(target != null);

        if (target != null && Input.GetKeyDown(pickupKey)) {
            PickUp(target);
        }
    }

    private void PickUp(PickupItem item)
    {
        collected++;
        UpdateCounter();

        if (prompt != null) prompt.SetActive(false);
        if (item.image == null) Debug.LogWarning($"PlayerPickup: {item.name} has no Image set on its Pickup Item", item);
        if (viewer != null && viewerImage != null && item.image != null) {
            viewerImage.sprite = item.image;
            viewerImage.preserveAspect = true;
            viewer.SetActive(true);
            viewing = true;
            SetPlayerControls(false);
        }

        item.PickUp();

        // no image to show: check for "all collected" straight away
        if (!viewing && collected >= total) onAllCollected?.Invoke();
    }

    private void CloseViewer()
    {
        if (viewer != null) viewer.SetActive(false);
        viewing = false;
        SetPlayerControls(true);

        if (collected >= total) onAllCollected?.Invoke();
    }

    private void SetPlayerControls(bool on)
    {
        if (disableWhileViewing == null) return;
        foreach (var b in disableWhileViewing) {
            if (b != null) b.enabled = on;
        }
    }

    private void UpdateCounter()
    {
        if (counterText != null) counterText.text = $"{collected} / {total}";
    }

    // shows the pickup reach in the Scene view when the camera is selected
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position, transform.forward * reach);
    }
}