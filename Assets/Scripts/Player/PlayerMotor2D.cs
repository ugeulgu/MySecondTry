using System;
using UnityEngine;

namespace MySecondTry.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerMotor2D : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerMovementData movementData;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerGroundCheck groundCheck;
        [SerializeField] private PlayerDash2D dashController;
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private PlayerWallCling2D wallCling;

        [Header("Input Deadzone")]
        [Tooltip("수평 이동 입력을 0으로 간주할 데드존")]
        [Range(0.001f, 0.2f)]
        [SerializeField] private float horizontalDeadzone = 0.01f;

        private Rigidbody2D rb;
        private float coyoteTimer;
        private bool isJumpHeld;
        private bool hasUnconsumedJumpPress;
        private float moveSpeedMultiplier = 1f;
        private float fallGravityMultiplierOverride = 1f;
        private float externalControlLockTimer;

        public float HorizontalVelocity => rb != null ? rb.linearVelocity.x : 0f;
        public float VerticalVelocity => rb != null ? rb.linearVelocity.y : 0f;

        public event Action OnJumped;
        public event Action<int> OnStepDashJumped;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (wallCling == null) wallCling = GetComponent<PlayerWallCling2D>();

            if (movementData != null)
            {
                rb.gravityScale = movementData.BaseGravityScale;
            }
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnJumpPressed += HandleJumpPressed;
                inputReader.OnJumpReleased += HandleJumpReleased;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnJumpPressed -= HandleJumpPressed;
                inputReader.OnJumpReleased -= HandleJumpReleased;
            }

            isJumpHeld = false;
            hasUnconsumedJumpPress = false;
        }

        public void SetMoveSpeedMultiplier(float multiplier)
        {
            moveSpeedMultiplier = Mathf.Max(0f, multiplier);
        }

        public void ResetMoveSpeedMultiplier()
        {
            moveSpeedMultiplier = 1f;
        }

        public void SetFallGravityMultiplierOverride(float multiplier)
        {
            fallGravityMultiplierOverride = Mathf.Max(0f, multiplier);
        }

        public void ResetFallGravityMultiplierOverride()
        {
            fallGravityMultiplierOverride = 1f;
        }

        public void ConsumePendingJumpPress()
        {
            hasUnconsumedJumpPress = false;
            coyoteTimer = 0f;
        }

        public void ApplyExternalImpulse(Vector2 impulseVelocity, float controlLockDuration = 0.12f)
        {
            if (movementData != null)
            {
                rb.gravityScale = movementData.BaseGravityScale;
            }

            rb.linearVelocity = impulseVelocity;
            externalControlLockTimer = Mathf.Max(externalControlLockTimer, controlLockDuration);
        }

        private void Update()
        {
            if (movementData == null)
            {
                return;
            }

            bool isGrounded = groundCheck != null && groundCheck.IsGrounded;
            if (isGrounded)
            {
                coyoteTimer = movementData.CoyoteTime;
            }
            else if (coyoteTimer > 0f)
            {
                coyoteTimer -= Time.deltaTime;
            }

            if (externalControlLockTimer > 0f)
            {
                externalControlLockTimer -= Time.deltaTime;
            }
        }

        private void FixedUpdate()
        {
            if (movementData == null)
            {
                return;
            }

            if (wallCling != null && wallCling.IsWallClinging)
            {
                return;
            }

            bool isWithinStepDashJumpWindow = dashController != null
                && (dashController.IsStepDashing
                    || (Time.time - dashController.LastStepDashEndTime) <= movementData.StepDashJumpWindow);

            bool canDashJumpFromGroundOrWall = coyoteTimer > 0f
                || (dashController != null && dashController.HasPendingWallStepDashJump);

            if (hasUnconsumedJumpPress && isJumpHeld && isWithinStepDashJumpWindow && canDashJumpFromGroundOrWall)
            {
                int dashDir = dashController.IsStepDashing
                    ? dashController.ActionDirection
                    : dashController.LastStepDashDirection;

                if (dashController.IsStepDashing)
                {
                    dashController.CancelActiveAction(applyEndVelocityMultiplier: false);
                }

                dashController.ConsumeWallStepDashJump();

                float dashJumpVx = dashDir * movementData.StepDashSpeed * movementData.StepDashJumpSpeedMultiplier;
                float dashJumpVy = movementData.JumpVelocity * movementData.StepDashJumpVerticalMultiplier;

                rb.gravityScale = movementData.BaseGravityScale;
                rb.linearVelocity = new Vector2(dashJumpVx, dashJumpVy);
                facing?.SetFacing(dashDir);

                hasUnconsumedJumpPress = false;
                coyoteTimer = 0f;
                OnJumped?.Invoke();
                OnStepDashJumped?.Invoke(dashDir);
                return;
            }

            if (dashController != null && dashController.IsPerformingAction)
            {
                return;
            }

            Vector2 velocity = rb.linearVelocity;
            bool isGrounded = groundCheck != null && groundCheck.IsGrounded;
            float inputX = inputReader != null ? inputReader.HorizontalInput : 0f;

            if (externalControlLockTimer <= 0f)
            {
                velocity.x = ComputeHorizontalVelocity(velocity.x, inputX, isGrounded);
            }

            if (hasUnconsumedJumpPress && isJumpHeld && coyoteTimer > 0f)
            {
                velocity.y = movementData.JumpVelocity;
                hasUnconsumedJumpPress = false;
                coyoteTimer = 0f;
                OnJumped?.Invoke();
            }

            ApplyGravitySettings(velocity.y);
            velocity.y = Mathf.Max(velocity.y, -movementData.MaxFallSpeed);

            rb.linearVelocity = velocity;
            if (externalControlLockTimer <= 0f)
            {
                bool isSkiddingOnGround = isGrounded
                    && Mathf.Abs(inputX) > horizontalDeadzone
                    && Mathf.Abs(velocity.x) > 0.25f
                    && Mathf.Sign(inputX) != Mathf.Sign(velocity.x);

                if (!isSkiddingOnGround)
                {
                    facing?.UpdateFacingFromInput(inputX);
                }
            }
        }

        private float ComputeHorizontalVelocity(float currentVx, float inputX, bool isGrounded)
        {
            bool hasInput = Mathf.Abs(inputX) > horizontalDeadzone;
            float maxAllowedSpeed = movementData.MaxMoveSpeed * moveSpeedMultiplier;
            float targetSpeed = hasInput ? inputX * maxAllowedSpeed : 0f;

            float accelerationRate;
            if (hasInput)
            {
                bool isTurning = Mathf.Abs(currentVx) > horizontalDeadzone
                    && Mathf.Sign(inputX) != Mathf.Sign(currentVx);

                if (isGrounded)
                {
                    accelerationRate = isTurning
                        ? movementData.GroundTurnAcceleration
                        : movementData.GroundAcceleration;
                }
                else
                {
                    bool isPreservingHighSpeedMomentum = !isTurning && Mathf.Abs(currentVx) > maxAllowedSpeed;
                    if (isPreservingHighSpeedMomentum)
                    {
                        accelerationRate = movementData.HighSpeedAirDrag;
                    }
                    else
                    {
                        accelerationRate = isTurning
                            ? movementData.AirTurnAcceleration
                            : movementData.AirAcceleration;
                    }
                }
            }
            else
            {
                accelerationRate = isGrounded
                    ? movementData.GroundDeceleration
                    : movementData.AirDeceleration;
            }

            return Mathf.MoveTowards(currentVx, targetSpeed, accelerationRate * Time.fixedDeltaTime);
        }

        private void ApplyGravitySettings(float verticalVelocity)
        {
            rb.gravityScale = verticalVelocity < 0f
                ? movementData.BaseGravityScale * movementData.FallGravityMultiplier * fallGravityMultiplierOverride
                : movementData.BaseGravityScale;
        }

        private void HandleJumpPressed()
        {
            isJumpHeld = true;
            hasUnconsumedJumpPress = true;
        }

        private void HandleJumpReleased()
        {
            isJumpHeld = false;
            hasUnconsumedJumpPress = false;

            if (movementData == null)
            {
                return;
            }

            if (dashController != null && dashController.IsPerformingAction)
            {
                return;
            }

            if (rb.linearVelocity.y > 0f)
            {
                rb.linearVelocity = new Vector2(
                    rb.linearVelocity.x,
                    rb.linearVelocity.y * movementData.JumpCutMultiplier
                );
            }
        }
    }
}
