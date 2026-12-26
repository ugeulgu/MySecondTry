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

        [Header("Auto Step-Up (Low Ledge)")]
        [Tooltip("체크하면 발목 높이 이하의 낮은 단차를 점프 없이 걸어서 자연스럽게 올라갑니다")]
        [SerializeField] private bool enableAutoStepUp = true;

        [Tooltip("걸어서 자동으로 올라갈 수 있는 최대 단차 높이")]
        [Range(0.05f, 0.6f)]
        [SerializeField] private float maxStepHeight = 0.32f;

        [Tooltip("발 앞쪽의 낮은 단차를 감지할 전방 거리")]
        [Range(0.04f, 0.3f)]
        [SerializeField] private float stepCheckDistance = 0.14f;

        private Rigidbody2D rb;
        private Collider2D playerCollider;
        private PhysicsMaterial2D runtimeZeroFrictionMaterial;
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
            playerCollider = GetComponent<Collider2D>();

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (wallCling == null) wallCling = GetComponent<PlayerWallCling2D>();

            if (movementData != null)
            {
                rb.gravityScale = movementData.BaseGravityScale;
            }

            if (runtimeZeroFrictionMaterial == null)
            {
                runtimeZeroFrictionMaterial = new PhysicsMaterial2D("PlayerZeroFriction")
                {
                    friction = 0f,
                    bounciness = 0f
                };
            }

            if (rb != null && rb.sharedMaterial == null)
            {
                rb.sharedMaterial = runtimeZeroFrictionMaterial;
            }

            if (playerCollider != null && playerCollider.sharedMaterial == null)
            {
                playerCollider.sharedMaterial = runtimeZeroFrictionMaterial;
            }
        }

        private void OnDestroy()
        {
            if (runtimeZeroFrictionMaterial != null)
            {
                Destroy(runtimeZeroFrictionMaterial);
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

            // 공중에서 세로 벽을 향해 파고드는 수평 속도 차단 (Box2D 벽 걸림/달라붙기 100% 원천 방지)
            if (!isGrounded && Mathf.Abs(velocity.x) > 0.01f && IsPushingIntoVerticalWall(velocity.x > 0f ? 1 : -1))
            {
                velocity.x = 0f;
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

            if (enableAutoStepUp && isGrounded && externalControlLockTimer <= 0f && Mathf.Abs(inputX) > horizontalDeadzone)
            {
                TryAutoStepUp(inputX > 0f ? 1 : -1);
            }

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

        private bool IsPushingIntoVerticalWall(int moveDir)
        {
            if (playerCollider == null || groundCheck == null)
            {
                return false;
            }

            Bounds bounds = playerCollider.bounds;
            Vector2 castSize = new Vector2(0.06f, Mathf.Max(0.1f, bounds.size.y - 0.14f));
            Vector2 castOrigin = new Vector2(
                moveDir > 0 ? bounds.max.x - 0.04f : bounds.min.x + 0.04f,
                bounds.center.y
            );

            RaycastHit2D[] hits = Physics2D.BoxCastAll(
                castOrigin,
                castSize,
                0f,
                new Vector2(moveDir, 0f),
                0.08f,
                groundCheck.GroundLayer
            );

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col == playerCollider || col.isTrigger)
                {
                    continue;
                }

                if (Physics2D.GetIgnoreCollision(playerCollider, col))
                {
                    continue;
                }

                // 세로 벽면(normal.x가 이동 방향의 반대)에 닿아 있으면 벽으로 파고드는 중
                if (Mathf.Abs(hits[i].normal.x) > 0.7f && Mathf.Sign(hits[i].normal.x) == -moveDir)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryAutoStepUp(int moveDir)
        {
            if (playerCollider == null || groundCheck == null || rb == null)
            {
                return;
            }

            LayerMask groundMask = groundCheck.GroundLayer;
            Bounds bounds = playerCollider.bounds;
            float frontX = moveDir > 0 ? bounds.max.x : bounds.min.x;
            float bottomY = bounds.min.y;

            // 1. 발끝 높이에서 앞쪽에 낮은 턱이 있는지 확인
            Vector2 lowerOrigin = new Vector2(frontX - moveDir * 0.02f, bottomY + 0.04f);
            RaycastHit2D lowerHit = Physics2D.Raycast(lowerOrigin, new Vector2(moveDir, 0f), stepCheckDistance, groundMask);
            if (lowerHit.collider == null || lowerHit.collider == playerCollider || lowerHit.collider.isTrigger)
            {
                return;
            }

            // 2. 최대 단차 높이(maxStepHeight) 위는 비어 있는지 확인 (높은 벽이면 무시)
            Vector2 upperOrigin = new Vector2(frontX - moveDir * 0.02f, bottomY + maxStepHeight + 0.03f);
            RaycastHit2D upperHit = Physics2D.Raycast(upperOrigin, new Vector2(moveDir, 0f), stepCheckDistance + 0.06f, groundMask);
            if (upperHit.collider != null && !upperHit.collider.isTrigger)
            {
                return;
            }

            // 3. 단차의 정확한 윗면 높이를 아래로 레이캐스트해서 계산
            Vector2 topProbeOrigin = new Vector2(lowerHit.point.x + moveDir * 0.04f, bottomY + maxStepHeight + 0.04f);
            RaycastHit2D topHit = Physics2D.Raycast(topProbeOrigin, Vector2.down, maxStepHeight + 0.05f, groundMask);
            if (topHit.collider == null || topHit.normal.y < 0.7f)
            {
                return;
            }

            float stepDeltaY = topHit.point.y - bottomY;
            if (stepDeltaY <= 0.01f || stepDeltaY > maxStepHeight)
            {
                return;
            }

            // 4. 머리 위 천장 여유 공간 확인 (낮은 천장에 끼지 않도록)
            Vector2 ceilingCheckOrigin = new Vector2(bounds.center.x, bounds.max.y + stepDeltaY * 0.5f + 0.02f);
            Vector2 ceilingCheckSize = new Vector2(Mathf.Max(0.1f, bounds.size.x - 0.06f), stepDeltaY);
            if (Physics2D.OverlapBox(ceilingCheckOrigin, ceilingCheckSize, 0f, groundMask) != null)
            {
                return;
            }

            // 단차 위로 부드럽게 올려줌
            rb.position = new Vector2(rb.position.x + moveDir * 0.03f, rb.position.y + stepDeltaY + 0.02f);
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
            if (groundCheck != null && groundCheck.IsStandingOnOneWayPlatform
                && inputReader != null && inputReader.VerticalInput <= -0.5f)
            {
                return;
            }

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
