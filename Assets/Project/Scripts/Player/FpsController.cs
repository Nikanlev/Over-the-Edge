using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FpsController : MonoBehaviour
{
    [Header("Камера и мышь")]
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private float mouseSensitivity = 0.15f;
    [SerializeField] private float maxPitchAngle = 85f;

    [Header("Скорость")]
    [SerializeField] private float walkSpeed = 5.5f;
    [SerializeField] private float sprintSpeed = 9.0f;
    [SerializeField] private float sprintStaminaPerSecond = 20f;

    [Header("Рывок (по горизонтальному взгляду XZ)")]
    [SerializeField] private float dashDistance = 6.5f;
    [SerializeField] private float dashDuration = 0.16f;
    [SerializeField] private float dashStaminaCost = 10f;
    [SerializeField] private float baseDashCooldown = 5f;
    [SerializeField] private float minDashCooldown = 1f;
    [SerializeField] private float dashCooldownReduction = 0f;

    [Header("Гравитация")]
    [SerializeField] private float gravity = -20f;

    private CharacterController controller;
    private PlayerStatsAndAura statsAndAura;
    private ArmorInventory armorInventory;

    private float pitch = 0f;
    private float verticalVelocity = 0f;
    private float dashCooldownTimer = 0f;
    private float dashActiveTimer = 0f;
    private Vector3 dashDirectionXZ;

    public float CurrentDashCooldown => Mathf.Max(minDashCooldown, baseDashCooldown - dashCooldownReduction);

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        statsAndAura = GetComponent<PlayerStatsAndAura>();
        armorInventory = GetComponent<ArmorInventory>();
    }

    private void Update()
    {
        if (dashCooldownTimer > 0f)
            dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);

        if (GameFlowController.Instance != null && GameFlowController.Instance.CurrentMode != RunMode.Gameplay)
            return;

        HandleMouseLook();
        HandleMovement();
    }

    public void ResetLookStraight()
    {
        pitch = 0f;
        transform.localRotation = Quaternion.identity;
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.identity;
    }

    public void ReduceDashCooldownBy(float seconds)
    {
        dashCooldownReduction = Mathf.Max(0f, dashCooldownReduction + seconds);
    }

    private void HandleMouseLook()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 delta = mouse.delta.ReadValue();
        float mouseX = delta.x * mouseSensitivity;
        float mouseY = delta.y * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        pitch = Mathf.Clamp(pitch - mouseY, -maxPitchAngle, maxPitchAngle);
        if (cameraPivot != null)
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    private void HandleMovement()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool dashPressed = keyboard.leftCtrlKey.wasPressedThisFrame || keyboard.qKey.wasPressedThisFrame;
        if (dashPressed && dashCooldownTimer <= 0f && dashActiveTimer <= 0f)
        {
            if (statsAndAura != null && statsAndAura.TrySpendStamina(dashStaminaCost))
            {
                Vector3 forwardXZ = transform.forward;
                forwardXZ.y = 0f;
                if (forwardXZ.sqrMagnitude < 0.0001f) forwardXZ = Vector3.forward;
                dashDirectionXZ = forwardXZ.normalized;

                dashActiveTimer = dashDuration;
                dashCooldownTimer = CurrentDashCooldown;
                statsAndAura.NotifyMovementOrShotAction();
            }
        }

        if (dashActiveTimer > 0f)
        {
            dashActiveTimer -= Time.deltaTime;
            float dashSpeed = dashDistance / Mathf.Max(0.01f, dashDuration);
            Vector3 dashMove = dashDirectionXZ * dashSpeed;
            dashMove.y = GetGravityStep();
            controller.Move(dashMove * Time.deltaTime);
            return;
        }

        float moveX = 0f;
        float moveZ = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) moveX -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) moveX += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) moveZ -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) moveZ += 1f;

        Vector3 inputDir = transform.right * moveX + transform.forward * moveZ;
        inputDir.y = 0f;
        if (inputDir.sqrMagnitude > 1f) inputDir.Normalize();

        bool isMoving = inputDir.sqrMagnitude > 0.01f;
        if (isMoving && statsAndAura != null)
            statsAndAura.NotifyMovementOrShotAction();

        bool wantsSprint = keyboard.leftShiftKey.isPressed && isMoving;
        float speedMult = armorInventory != null ? armorInventory.MovementSpeedMultiplier : 1f;
        float sprintDrainMult = armorInventory != null ? armorInventory.SprintDrainMultiplier : 1f;

        bool isSprinting = false;
        if (wantsSprint && statsAndAura != null)
        {
            float drain = sprintStaminaPerSecond * sprintDrainMult * Time.deltaTime;
            if (statsAndAura.CurrentStamina > 0.01f)
            {
                statsAndAura.TrySpendStamina(drain);
                isSprinting = true;
            }
        }

        float currentSpeed = (isSprinting ? sprintSpeed : walkSpeed) * speedMult;
        Vector3 velocity = inputDir * currentSpeed;
        velocity.y = GetGravityStep();

        controller.Move(velocity * Time.deltaTime);
    }

    private float GetGravityStep()
    {
        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        else
            verticalVelocity += gravity * Time.deltaTime;

        return verticalVelocity;
    }
}