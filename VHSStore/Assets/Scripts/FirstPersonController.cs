using UnityEngine;

// First-person idareetme: WASD + mouse look.
// Skill effektleri: Fast Feet (+15% suret), Sprint (Shift, stamina ile).
// UI menyusu achiq olanda hereket ve kursor kilidi dayanir.
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float mouseSensitivity = 2f;
    public float gravity = -18f;
    public float sprintMultiplier = 1.6f;
    public float maxStamina = 4f;

    CharacterController controller;
    Camera cam;
    float pitch;
    float velocityY;
    float stamina;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>(true);
        stamina = maxStamina;
        if (!GameState.uiOpen) LockCursor(true);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && !GameState.uiOpen) LockCursor(false);
        if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked && !GameState.uiOpen)
            LockCursor(true);

        bool active = Cursor.lockState == CursorLockMode.Locked && !GameState.uiOpen;

        if (active)
        {
            float mx = Input.GetAxis("Mouse X") * mouseSensitivity;
            float my = Input.GetAxis("Mouse Y") * mouseSensitivity;
            transform.Rotate(0f, mx, 0f);
            pitch = Mathf.Clamp(pitch - my, -85f, 85f);
            if (cam != null) cam.transform.localEulerAngles = new Vector3(pitch, 0f, 0f);
        }

        Vector3 move = Vector3.zero;
        if (active)
        {
            move = transform.right * Input.GetAxis("Horizontal")
                 + transform.forward * Input.GetAxis("Vertical");
            if (move.sqrMagnitude > 1f) move.Normalize();
        }

        // Suret: baza * Fast Feet * Sprint
        float speed = moveSpeed * GameState.SpeedMult;
        bool sprinting = active && GameState.Has("sprint") && Input.GetKey(KeyCode.LeftShift)
                         && move.sqrMagnitude > 0.01f && stamina > 0f;
        if (sprinting)
        {
            speed *= sprintMultiplier;
            stamina -= Time.deltaTime;
        }
        else
        {
            stamina = Mathf.Min(maxStamina, stamina + Time.deltaTime * 0.8f);
        }

        velocityY = controller.isGrounded ? -1f : velocityY + gravity * Time.deltaTime;
        controller.Move((move * speed + Vector3.up * velocityY) * Time.deltaTime);
    }

    void LockCursor(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }
}
