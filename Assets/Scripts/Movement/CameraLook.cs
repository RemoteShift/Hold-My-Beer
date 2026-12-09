using UnityEngine;

[DefaultExecutionOrder(-50)]
public class CameraLook : Singleton<CameraLook>
{
    [SerializeField] private float mouseSensitivity = 1f;
    [SerializeField] private float controllerLookSensitivity = 1f;
    [SerializeField] private Transform yawPivot;
    [SerializeField] private Transform pitchPivot;

    public bool canLook = false;
    public float MouseSensitivity => mouseSensitivity * MouseSensitivitySettings.Multiplier;
    // Physics and Cinemachine can lag the rendered transform. Movement uses the
    // same authoritative yaw as look, including when looking straight up/down.
    public Quaternion MovementRotation => (yawPivot && yawPivot.parent ? yawPivot.parent.rotation : Quaternion.identity)
        * Quaternion.Euler(0f, yaw, 0f);

    private float yaw;
    private float pitch;
    private Vector2 lookInput;
    private bool isUsingGamepad;
    private InputHandler input;

    private void Start()
    {
        // Start from the way the player faces in the scene rather than snapping to 0
        if (yawPivot) yaw = yawPivot.localEulerAngles.y;
    }

    private void OnEnable()
    {
        LockCursor();
        
        // Pass the action context or device info from your InputHandler
        input = InputHandler.Instance;
        input.OnLookInputChanged += HandleLookInput;
    }

    private void OnDisable()
    {
        UnlockCursor();
        
        if (input) input.OnLookInputChanged -= HandleLookInput;
        input = null;
    }

    public void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        canLook = false;
        lookInput = Vector2.zero;
    }

    public void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        canLook = true;
    }
    
    public void ResetRotation(float targetYaw = 0f, float targetPitch = 0f)
    {
        yaw = targetYaw;
        pitch = targetPitch;
        
        lookInput = Vector2.zero;

        ApplyRotation();
    }

    /// <summary>
    /// Writes the current look onto the pivots straight away. The yaw pivot is the player's Rigidbody,
    /// and physics interpolation rewinds its rotation at the start of every frame. Anything that reads
    /// the camera before this script's Update, such as a click handled by the InputHandler, would
    /// otherwise aim along a stale direction, so it calls this first.
    /// </summary>
    public void ApplyRotation()
    {
        if (yawPivot) yawPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        if (pitchPivot) pitchPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // Update your handler signature to accept a device flag (or check InputSystem directly)
    private void HandleLookInput(Vector2 input, bool isGamepad)
    {
        lookInput = PlayerParryFeedback.IsPlayerFrozen && !isGamepad ? Vector2.zero : input;
        isUsingGamepad = isGamepad;
    }

    private void Update()
    {
        if (PlayerParryFeedback.IsPlayerFrozen)
        {
            if (!isUsingGamepad) lookInput = Vector2.zero;
            return;
        }
        if (!canLook) return;
        
        // Pick sensitivity based on active device
        var currentSensitivity = isUsingGamepad ? controllerLookSensitivity : MouseSensitivity;

        // Frame-rate independence for controllers (mice already output delta per frame)
        if (isUsingGamepad)
        {
            yaw += lookInput.x * currentSensitivity * Time.deltaTime;
            pitch -= lookInput.y * currentSensitivity * Time.deltaTime;
        }
        else
        {
            yaw += lookInput.x * currentSensitivity;
            pitch -= lookInput.y * currentSensitivity;
        }

        pitch = Mathf.Clamp(pitch, -90f, 90f);

        ApplyRotation();
    }
}
