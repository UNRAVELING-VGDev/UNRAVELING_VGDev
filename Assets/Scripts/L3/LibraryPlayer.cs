using UnityEngine;
using UnityEngine.InputSystem;

// First-person walking for the library (L3): WASD to move, mouse to look, Shift to walk faster,
// Esc frees the mouse, click to grab it again.
// (The library's TestPlayer used a movement script that was never committed, so nothing moved it.)
[RequireComponent(typeof(CharacterController))]
public class LibraryPlayer : MonoBehaviour
{
    [SerializeField] Transform cameraTransform;
    [SerializeField] float walkSpeed = 3.5f;
    [SerializeField] float runSpeed = 6f;
    [SerializeField] float acceleration = 12f;
    [SerializeField] float gravity = 20f;
    [SerializeField] float mouseSensitivity = 0.1f;
    [SerializeField] float pitchLimit = 85f;

    CharacterController controller;
    Vector3 velocity;
    float pitch;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null) cameraTransform = cam.transform;
        }
        if (cameraTransform != null)
        {
            pitch = cameraTransform.localEulerAngles.x;
            if (pitch > 180f) pitch -= 360f;
        }
    }

    void OnEnable() => Lock(true);
    void OnDisable() => Lock(false);

    static void Lock(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        // while paused the pause menu owns the cursor (Esc opens it and frees the cursor)
        if (Time.timeScale <= 0f) return;
        if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) Lock(true);

        if (mouse != null && cameraTransform != null && Cursor.lockState == CursorLockMode.Locked)
        {
            Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(Vector3.up, d.x);
            pitch = Mathf.Clamp(pitch - d.y, -pitchLimit, pitchLimit);
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        Vector2 input = Vector2.zero;
        bool run = false;
        if (kb != null)
        {
            if (kb.wKey.isPressed) input.y += 1f;
            if (kb.sKey.isPressed) input.y -= 1f;
            if (kb.dKey.isPressed) input.x += 1f;
            if (kb.aKey.isPressed) input.x -= 1f;
            run = kb.leftShiftKey.isPressed;
        }
        input = Vector2.ClampMagnitude(input, 1f);
        Vector3 wanted = (transform.right * input.x + transform.forward * input.y) * (run ? runSpeed : walkSpeed);
        Vector3 flat = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), wanted, acceleration * Time.deltaTime);
        velocity.x = flat.x;
        velocity.z = flat.z;
        velocity.y = controller.isGrounded ? -2f : velocity.y - gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}
