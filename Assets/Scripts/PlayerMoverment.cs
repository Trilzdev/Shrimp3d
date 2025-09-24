using UnityEngine;
using Cinemachine;
using System.Collections;
using UnityEngine.UI;

[RequireComponent(typeof(CharacterController))]
public class PlayerFlyingMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 5f;
    public float sprintSpeed = 8f;
    public float rotationSpeed = 10f;
    public float acceleration = 10f;
    public float deceleration = 10f;
    public float tiltForwardAngle = 15f; 
    public float tiltSideAngle = 10f;
    public float tiltSpeed = 5f;
    public float groundCheckDistance = 2f;
    public LayerMask groundLayer;

    [Header("Stamina Settings")]
    public float maxStamina = 100f;
    public float staminaDrainRate = 15f;
    public float staminaRegenRate = 10f;
    public float staminaRegenDelay = 2f;
    private float currentStamina;
    private float lastSprintTime;
    private bool isSprinting;
    private bool isSprintToggled = false;

    [Header("Knockback Settings")]
    public float knockbackDecayRate = 10f;
    private Vector3 knockbackVelocity = Vector3.zero;

    [Header("Idle Floating Effect")]
    public float floatingAmplitude = 0.5f;
    public float floatingSpeed = 1.0f;
    private Vector3 initialVisualsPosition;

    [Header("References")]
    public Transform visualsTransform;
    public Animator animator;
    public Transform cameraTransform;
    public ParticleSystem sprintParticles;
    public Slider staminaBar;

    [Header("Cinemachine FreeLook Settings")]
    public CinemachineFreeLook freeLookCam;
    public float normalFOV = 60f;
    public float sprintFOV = 75f;
    public float fovSpeed = 5f;

    private CharacterController controller;
    private Vector3 currentVelocity = Vector3.zero;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        if (animator == null && visualsTransform != null)
            animator = visualsTransform.GetComponent<Animator>();

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (visualsTransform != null)
        {
            initialVisualsPosition = visualsTransform.localPosition;
        }

        currentStamina = maxStamina;

        if (staminaBar != null)
        {
            staminaBar.maxValue = maxStamina;
            staminaBar.value = currentStamina;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        // --- Input ---
        float horizontal = Input.GetAxis("Horizontal");
        float vertical = Input.GetAxis("Vertical");

        // --- Vertical Input using keys ---
        float verticalInput = 0f;
        if (Input.GetKey(KeyCode.Space))
        {
            verticalInput = 1f;
        }
        else if (Input.GetKey(KeyCode.LeftControl))
        {
            verticalInput = -1f;
        }

        // --- NEW: Determine if character is moving once here ---
        Vector3 combinedMovement = new Vector3(horizontal, verticalInput, vertical);
        bool isMoving = combinedMovement.magnitude > 0.1f;

        // --- Toggle Sprint Logic ---
        if (Input.GetKeyDown(KeyCode.LeftShift))
        {
            if (isMoving)
            {
                isSprintToggled = !isSprintToggled;
            }
        }

        // Determine if sprinting is currently active based on the toggle state and stamina
        isSprinting = isSprintToggled && currentStamina > 0 && isMoving;

        // --- Stamina Logic ---
        if (isSprinting)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            lastSprintTime = Time.time;
            
            if (currentStamina <= 0)
            {
                isSprintToggled = false;
            }
            
            if (sprintParticles != null && !sprintParticles.isPlaying)
            {
                sprintParticles.Play();
            }
        }
        else
        {
            if (!isMoving)
            {
                isSprintToggled = false;
            }

            if (sprintParticles != null && sprintParticles.isEmitting)
            {
                sprintParticles.Stop();
            }

            if (Time.time - lastSprintTime > staminaRegenDelay)
            {
                currentStamina += staminaRegenRate * Time.deltaTime;
                currentStamina = Mathf.Min(currentStamina, maxStamina);
            }
        }

        UpdateStaminaUI();

        // --- Target Speed ---
        float targetSpeed = isSprinting ? sprintSpeed : speed;

        // --- Camera-relative movement ---
        Vector3 camForward = cameraTransform.forward;
        Vector3 camRight = cameraTransform.right;

        camForward.y = 0f;
        camRight.y = 0f;
        camForward.Normalize();
        camRight.Normalize();
        
        Vector3 moveDirection = camForward * vertical + camRight * horizontal;
        moveDirection.y = verticalInput;

        if (moveDirection.magnitude > 0.01f)
        {
            Vector3 targetVelocity = moveDirection.normalized * targetSpeed;
            currentVelocity = Vector3.Lerp(currentVelocity, targetVelocity, acceleration * Time.deltaTime);

            Vector3 horizontalMove = new Vector3(moveDirection.x, 0f, moveDirection.z);
            if (horizontalMove.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(horizontalMove);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
            }

            if (visualsTransform != null)
            {
                visualsTransform.localPosition = Vector3.Lerp(visualsTransform.localPosition, initialVisualsPosition, deceleration * Time.deltaTime);
            }
        }
        else
        {
            currentVelocity = Vector3.Lerp(currentVelocity, Vector3.zero, deceleration * Time.deltaTime);

            if (visualsTransform != null)
            {
                float floatingOffset = Mathf.Sin(Time.time * floatingSpeed) * floatingAmplitude;
                visualsTransform.localPosition = initialVisualsPosition + Vector3.up * floatingOffset;
            }
        }

        // Apply knockback velocity on top of regular movement
        Vector3 finalVelocity = currentVelocity + knockbackVelocity;
        
        controller.Move(finalVelocity * Time.deltaTime);

        // Decay knockback velocity over time for a smooth effect
        if (knockbackVelocity.magnitude > 0.01f)
        {
            knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, knockbackDecayRate * Time.deltaTime);
        }

        // --- Tilt visual model based on ALL keyboard input ---
        if (visualsTransform != null)
        {
            Vector3 localEuler = visualsTransform.localEulerAngles;

            if (localEuler.x > 180) localEuler.x -= 360;
            if (localEuler.z > 180) localEuler.z -= 360;

            float combinedForwardInput = vertical - verticalInput;
            float targetForwardTilt = Mathf.Clamp(combinedForwardInput * tiltForwardAngle, -tiltForwardAngle, tiltForwardAngle);
            
            float targetSideTilt = Mathf.Clamp(-horizontal * tiltSideAngle, -tiltSideAngle, tiltSideAngle);

            localEuler.x = Mathf.Lerp(localEuler.x, targetForwardTilt, tiltSpeed * Time.deltaTime);
            localEuler.z = Mathf.Lerp(localEuler.z, targetSideTilt, tiltSpeed * Time.deltaTime);

            visualsTransform.localEulerAngles = new Vector3(localEuler.x, visualsTransform.localEulerAngles.y, localEuler.z);
        }

        // --- Animator ---
        if (animator)
        {
            bool isIdle = !isMoving;
            animator.SetBool("IsWalking", isMoving && !isSprinting);
            animator.SetBool("IsSprinting", isSprinting);
            animator.SetBool("IsIdle", isIdle);
        }

        // --- Sprint FOV ---
        if (freeLookCam != null)
        {
            float targetFOV = isSprinting ? sprintFOV : normalFOV;
            freeLookCam.m_Lens.FieldOfView = Mathf.Lerp(freeLookCam.m_Lens.FieldOfView, targetFOV, fovSpeed * Time.deltaTime);
        }

        // --- Cursor Lock ---
        if (Input.GetMouseButtonDown(0))
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    public void ApplyKnockback(Vector3 direction, float force)
    {
        knockbackVelocity = direction.normalized * force;
    }

    void UpdateStaminaUI()
    {
        if (staminaBar != null)
        {
            staminaBar.value = currentStamina;
        }
    }
}