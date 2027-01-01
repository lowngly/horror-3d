using UnityEngine;
using UnityEngine.InputSystem;

namespace HorrorGame
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Movement & Stamina")]
        [SerializeField] private float walkSpeed = 3.45f;
        [SerializeField] private float crouchSpeed = 2.25f;
        [SerializeField] private float sprintSpeed = 5.95f;
        [SerializeField] private float maxStamina = 100f;
        [SerializeField] private float sprintDrainRate = 20f;
        [SerializeField] private float staminaRegenRate = 22f;
        [SerializeField] private float staminaRegenDelay = 0.75f;
        [SerializeField] private float exhaustRecoverThreshold = 20f;
        [SerializeField] private float gravity = -18f;

        [Header("Crouch (Toggle)")]
        [SerializeField] private float standingCameraY = 1.58f;
        [SerializeField] private float crouchingCameraY = 0.92f;
        [SerializeField] private float crouchTransitionSpeed = 11f;

        [Header("Look")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float mouseSensitivity = 0.14f;
        [SerializeField] private float minPitch = -80f;
        [SerializeField] private float maxPitch = 80f;

        [Header("Head Bob & Footsteps")]
        [SerializeField] private float bobFrequency = 9f;
        [SerializeField] private float bobAmplitude = 0.045f;
        [SerializeField] private float walkStepInterval = 0.54f;
        [SerializeField] private float sprintStepInterval = 0.32f;
        [SerializeField] private HorrorAudioManager audioManager;
        [SerializeField] private HorrorHUD hud;

        private CharacterController controller;
        private GhostAI cachedGhost;
        private float pitch;
        private float hideYawOffset;
        private float hideYawLimit = 45f;
        private Quaternion hideBaseRotation;
        private float verticalVelocity;
        private float bobTimer;
        private float stepTimer;
        private float stamina;
        private float staminaDelayTimer;
        private bool isExhausted;
        private float currentCameraY;
        private Vector3 defaultCameraLocalPos;
        private bool controlEnabled = true;
        private Transform forcedLookTarget;
        private float jumpscareShakeTimer;

        public bool IsMoving { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsHidden { get; private set; }
        public bool IsExhausted => isExhausted;
        public float StaminaNormalized => maxStamina > 0f ? stamina / maxStamina : 1f;
        public HidingSpot CurrentHidingSpot { get; private set; }
        public Transform CameraTransform => cameraPivot;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            stamina = maxStamina;
            if (cameraPivot == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam != null) cameraPivot = cam.transform;
            }
            if (cameraPivot != null)
            {
                defaultCameraLocalPos = cameraPivot.localPosition;
                standingCameraY = defaultCameraLocalPos.y;
                currentCameraY = standingCameraY;
            }
        }

        private void Start()
        {
            cachedGhost = FindFirstObjectByType<GhostAI>();
            if (hud == null) hud = FindFirstObjectByType<HorrorHUD>();
        }

        private void Update()
        {
            if (!controlEnabled)
            {
                HandleForcedLook();
                return;
            }

            HandleCursorToggle();

            if (IsHidden)
            {
                RegenerateStamina(Time.deltaTime);
                UpdateStaminaHUD();
                HandleHidingPeekLook();
                return;
            }

            HandleMouseLook();
            HandleMovement();
            UpdateStaminaHUD();
        }

        private void UpdateStaminaHUD()
        {
            if (hud != null)
            {
                hud.UpdateStamina(StaminaNormalized, isExhausted, IsCrouching);
            }
        }

        private void RegenerateStamina(float dt)
        {
            if (staminaDelayTimer > 0f)
            {
                staminaDelayTimer -= dt;
                return;
            }
            stamina = Mathf.Min(maxStamina, stamina + staminaRegenRate * dt);
            if (isExhausted && stamina >= exhaustRecoverThreshold)
            {
                isExhausted = false;
            }
        }

        private void HandleCursorToggle()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void HandleHidingPeekLook()
        {
            var mouse = Mouse.current;
            if (mouse == null || cameraPivot == null) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 delta = mouse.delta.ReadValue();
            hideYawOffset = Mathf.Clamp(hideYawOffset + delta.x * mouseSensitivity, -hideYawLimit, hideYawLimit);
            pitch = Mathf.Clamp(pitch - delta.y * mouseSensitivity, -35f, 35f);
            transform.rotation = hideBaseRotation * Quaternion.Euler(0f, hideYawOffset, 0f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMouseLook()
        {
            var mouse = Mouse.current;
            if (mouse == null || cameraPivot == null) return;
            if (Cursor.lockState != CursorLockMode.Locked) return;

            Vector2 delta = mouse.delta.ReadValue();
            float yawDelta = delta.x * mouseSensitivity;
            float pitchDelta = delta.y * mouseSensitivity;

            transform.Rotate(Vector3.up * yawDelta);
            pitch = Mathf.Clamp(pitch - pitchDelta, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            var kb = Keyboard.current;
            Vector2 input = Vector2.zero;
            bool sprintHeld = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                sprintHeld = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;

                // Toggle crouch on single press of C or Left Ctrl (no painful hold!)
                if (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame)
                {
                    IsCrouching = !IsCrouching;
                }
            }

            if (input.sqrMagnitude > 1f) input.Normalize();

            IsMoving = input.sqrMagnitude > 0.01f;

            // Pressing Shift while moving automatically stands up from crouch to sprint smoothly!
            if (IsMoving && sprintHeld && IsCrouching && !isExhausted && stamina > 5f)
            {
                IsCrouching = false;
            }

            bool wantsSprint = IsMoving && sprintHeld && !IsCrouching && !isExhausted && stamina > 0.5f;
            if (wantsSprint)
            {
                IsSprinting = true;
                stamina = Mathf.Max(0f, stamina - sprintDrainRate * Time.deltaTime);
                staminaDelayTimer = staminaRegenDelay;
                if (stamina <= 0.1f)
                {
                    isExhausted = true;
                    IsSprinting = false;
                }
            }
            else
            {
                IsSprinting = false;
                RegenerateStamina(Time.deltaTime);
            }

            float speed = IsCrouching ? crouchSpeed : (IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 move = (transform.right * input.x + transform.forward * input.y) * speed;

            if (controller.isGrounded && verticalVelocity < 0f)
            {
                verticalVelocity = -2f;
            }
            verticalVelocity += gravity * Time.deltaTime;
            move.y = verticalVelocity;

            controller.Move(move * Time.deltaTime);

            float targetCamY = IsCrouching ? crouchingCameraY : standingCameraY;
            currentCameraY = Mathf.Lerp(currentCameraY, targetCamY, Time.deltaTime * crouchTransitionSpeed);

            UpdateHeadBobAndSteps();
        }

        private void UpdateHeadBobAndSteps()
        {
            if (cameraPivot == null) return;

            Vector3 baseLocalPos = new Vector3(defaultCameraLocalPos.x, currentCameraY, defaultCameraLocalPos.z);

            if (IsMoving && controller.isGrounded)
            {
                float speedMult = IsSprinting ? 1.45f : (IsCrouching ? 0.65f : 1f);
                bobTimer += Time.deltaTime * bobFrequency * speedMult;
                float bobScale = IsSprinting ? 1.3f : (IsCrouching ? 0.45f : 1f);
                float offsetY = Mathf.Sin(bobTimer) * bobAmplitude * bobScale;
                float offsetX = Mathf.Cos(bobTimer * 0.5f) * bobAmplitude * 0.45f * bobScale;
                Vector3 targetPos = baseLocalPos + new Vector3(offsetX, offsetY, 0f);
                cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, targetPos, Time.deltaTime * 12f);

                stepTimer -= Time.deltaTime;
                if (stepTimer <= 0f)
                {
                    stepTimer = IsSprinting ? sprintStepInterval : (IsCrouching ? walkStepInterval * 1.45f : walkStepInterval);
                    if (audioManager != null)
                    {
                        audioManager.PlayFootstep(IsSprinting);
                    }

                    // Only SPRINTING alerts Sackhead (10.5m); walking & crouching are quiet!
                    if (IsSprinting)
                    {
                        if (cachedGhost == null) cachedGhost = FindFirstObjectByType<GhostAI>();
                        if (cachedGhost != null)
                        {
                            cachedGhost.HearNoise(transform.position, 10.5f);
                        }
                    }
                }
            }
            else
            {
                bobTimer = 0f;
                stepTimer = 0.1f;
                cameraPivot.localPosition = Vector3.Lerp(cameraPivot.localPosition, baseLocalPos, Time.deltaTime * 10f);
            }
        }

        private void HandleForcedLook()
        {
            if (forcedLookTarget == null || cameraPivot == null) return;

            jumpscareShakeTimer += Time.deltaTime;

            // Keep player body & camera locked DEAD-CENTER onto Sackhead's face!
            Vector3 flatToTarget = forcedLookTarget.position - transform.position;
            flatToTarget.y = 0f;
            if (flatToTarget.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(flatToTarget.normalized);
            }

            Vector3 camBaseWorld = transform.TransformPoint(defaultCameraLocalPos);
            Vector3 dir = (forcedLookTarget.position - camBaseWorld).normalized;
            if (dir.sqrMagnitude > 0.001f)
            {
                cameraPivot.rotation = Quaternion.LookRotation(dir);
            }

            float shakeAmt = Mathf.Lerp(0.055f, 0.012f, jumpscareShakeTimer / 1.3f);
            Vector3 jitter = new Vector3(
                Mathf.Sin(jumpscareShakeTimer * 57f) * shakeAmt,
                Mathf.Cos(jumpscareShakeTimer * 63f) * shakeAmt,
                0f
            );
            cameraPivot.localPosition = defaultCameraLocalPos + jitter;
        }

        public void EnterHiding(Transform hideCamTarget, float yawLimit, HidingSpot spot)
        {
            IsHidden = true;
            IsMoving = false;
            IsSprinting = false;
            IsCrouching = false;
            currentCameraY = standingCameraY;
            CurrentHidingSpot = spot;
            hideYawLimit = yawLimit;
            hideYawOffset = 0f;
            pitch = 0f;

            controller.enabled = false;
            Vector3 targetPos = hideCamTarget.position - new Vector3(0f, defaultCameraLocalPos.y, 0f);
            transform.position = targetPos;
            hideBaseRotation = Quaternion.Euler(0f, hideCamTarget.eulerAngles.y, 0f);
            transform.rotation = hideBaseRotation;
            if (cameraPivot != null)
            {
                cameraPivot.localPosition = defaultCameraLocalPos;
                cameraPivot.localRotation = Quaternion.identity;
            }
        }

        public void ExitHiding(Vector3 exitPos, Quaternion exitRot)
        {
            IsHidden = false;
            CurrentHidingSpot = null;
            transform.position = exitPos;
            transform.rotation = exitRot;
            pitch = 0f;
            if (cameraPivot != null)
            {
                cameraPivot.localPosition = defaultCameraLocalPos;
                cameraPivot.localRotation = Quaternion.identity;
            }
            controller.enabled = true;
        }

        public void SetControlEnabled(bool enabled)
        {
            controlEnabled = enabled;
            if (!enabled)
            {
                IsMoving = false;
                IsSprinting = false;
                IsCrouching = false;
                currentCameraY = standingCameraY;
            }
        }

        public void LookAtTargetSmooth(Transform target)
        {
            forcedLookTarget = target;
            jumpscareShakeTimer = 0f;
            IsCrouching = false;
            currentCameraY = standingCameraY;

            // Snap IMMEDIATELY on frame 0 so the player NEVER stares at a wall when caught from behind!
            if (forcedLookTarget != null && cameraPivot != null)
            {
                cameraPivot.localPosition = defaultCameraLocalPos;
                Vector3 flatToTarget = forcedLookTarget.position - transform.position;
                flatToTarget.y = 0f;
                if (flatToTarget.sqrMagnitude > 0.001f)
                {
                    transform.rotation = Quaternion.LookRotation(flatToTarget.normalized);
                }
                Vector3 dir = (forcedLookTarget.position - cameraPivot.position).normalized;
                if (dir.sqrMagnitude > 0.001f)
                {
                    cameraPivot.rotation = Quaternion.LookRotation(dir);
                }
            }
        }
    }
}
