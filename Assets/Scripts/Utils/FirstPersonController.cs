using UnityEngine;

/// <summary>
/// Prosty First Person Controller z obsługą WASD, skakaniem i kamerą.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FirstPersonController : MonoBehaviour
{
    [Header("🏃 Movement")]
    [Tooltip("Prędkość chodzenia")]
    public float walkSpeed = 8f;  // 6 -> 8 (szybszy żeby kompensować małość)

    [Tooltip("Prędkość biegu (trzymaj Shift)")]
    public float runSpeed = 16f;  // 12 -> 16

    [Tooltip("Prędkość skoku")]
    public float jumpForce = 8f;

    [Tooltip("Grawitacja")]
    public float gravity = 20f;

    [Header("🎥 Mouse Look")]
    [Tooltip("Czułość myszy poziomo")]
    public float mouseSensitivityX = 2f;

    [Tooltip("Czułość myszy pionowo")]
    public float mouseSensitivityY = 2f;

    [Tooltip("Minimalny kąt patrzenia w górę")]
    public float minYRotation = -90f;

    [Tooltip("Maksymalny kąt patrzenia w dół")]
    public float maxYRotation = 90f;

    [Header("🎮 Camera")]
    [Tooltip("Kamera pierwszej osoby (automatycznie znajdzie dziecko z tagiem MainCamera)")]
    public Camera playerCamera;

    [Tooltip("Wysokość kamery nad podłożem")]
    public float cameraHeight = 0.8f;  // 1.4 -> 0.8 (bardzo mały gracz)

    [Header("⚙️ Settings")]
    [Tooltip("Zablokuj kursor na środku ekranu")]
    public bool lockCursor = true;

    [Tooltip("Czy gracz jest na ziemi (debug)")]
    public bool isGrounded;

    // Private
    private CharacterController characterController;
    private Vector3 moveDirection = Vector3.zero;
    private float rotationX = 0f;
    private Transform cameraTransform;

    void Start()
    {
        characterController = GetComponent<CharacterController>();

        // Znajdź lub stwórz kamerę
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
            
            if (playerCamera == null)
            {
                // Stwórz kamerę jeśli nie ma
                GameObject cameraObject = new GameObject("PlayerCamera");
                cameraObject.transform.parent = transform;
                cameraObject.transform.localPosition = new Vector3(0, cameraHeight, 0);
                playerCamera = cameraObject.AddComponent<Camera>();
                cameraObject.tag = "MainCamera";
                
                // Dodaj AudioListener
                if (cameraObject.GetComponent<AudioListener>() == null)
                {
                    cameraObject.AddComponent<AudioListener>();
                }
            }
        }

        cameraTransform = playerCamera.transform;

        // Ustaw pozycję kamery
        if (cameraTransform.parent == transform)
        {
            cameraTransform.localPosition = new Vector3(0, cameraHeight, 0);
        }

        // Zablokuj kursor
        if (lockCursor)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        // Ustaw początkową rotację
        rotationX = transform.localEulerAngles.x;
    }

    void Update()
    {
        HandleMouseLook();
        HandleMovement();
        HandleCursorToggle();
    }

    void HandleMouseLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        // Obracanie w poziomie (ciało gracza)
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivityX;
        transform.Rotate(0, mouseX, 0);

        // Obracanie w pionie (tylko kamera)
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivityY;
        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, minYRotation, maxYRotation);

        if (cameraTransform != null)
        {
            cameraTransform.localRotation = Quaternion.Euler(rotationX, 0, 0);
        }
    }

    void HandleMovement()
    {
        isGrounded = characterController.isGrounded;

        if (isGrounded)
        {
            // WASD Input
            float moveX = Input.GetAxis("Horizontal");
            float moveZ = Input.GetAxis("Vertical");

            Vector3 move = transform.right * moveX + transform.forward * moveZ;

            // Bieg (Shift)
            float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? runSpeed : walkSpeed;

            moveDirection = move * currentSpeed;

            // Skok (Space)
            if (Input.GetButtonDown("Jump"))
            {
                moveDirection.y = jumpForce;
            }
        }

        // Grawitacja
        moveDirection.y -= gravity * Time.deltaTime;

        // Zastosuj ruch
        characterController.Move(moveDirection * Time.deltaTime);
    }

    void HandleCursorToggle()
    {
        // ESC aby odblokować kursor
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Kliknięcie aby zablokować z powrotem
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.None)
        {
            if (lockCursor)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        // Pokaż kierunek patrzenia
        if (Application.isPlaying && cameraTransform != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(cameraTransform.position, cameraTransform.position + cameraTransform.forward * 5f);
        }
    }

    // Pomocnicze metody dla innych skryptów
    public Vector3 GetVelocity()
    {
        return characterController.velocity;
    }

    public float GetSpeed()
    {
        return characterController.velocity.magnitude;
    }

    public bool IsMoving()
    {
        return characterController.velocity.magnitude > 0.1f;
    }

    public bool IsRunning()
    {
        return Input.GetKey(KeyCode.LeftShift) && IsMoving();
    }
}
