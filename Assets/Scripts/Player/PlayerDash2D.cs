using System;
using UnityEngine;
using MySecondTry.Combat;

namespace MySecondTry.Player
{
    public enum MobilityActionType
    {
        None,
        Roll,
        StepDash
    }

    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerDash2D : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private PlayerMovementData movementData;
        [SerializeField] private PlayerInputReader inputReader;
        [SerializeField] private PlayerGroundCheck groundCheck;
        [SerializeField] private PlayerFacing facing;
        [SerializeField] private PlayerWallCling2D wallCling;
        [Tooltip("스텝 대시 해금 여부를 확인할 PlayerAbilityUnlocks (없으면 기본 해금 상태로 동작)")]
        [SerializeField] private PlayerAbilityUnlocks abilityUnlocks;

        [Header("구르기 무적 · 적 통과 · 낮은 천장 설정")]
        [Tooltip("구르기 무적 프레임을 연동할 플레이어의 HealthComponent (비워두면 자동 검색)")]
        [SerializeField] private HealthComponent healthComponent;

        [Tooltip("구르기 무적 중 반투명 피드백을 줄 스프라이트 렌더러 (비워두면 자동 검색)")]
        [SerializeField] private SpriteRenderer playerSpriteRenderer;

        [Tooltip("구르기 도중 몸을 가로질러 통과할 적의 레이어 (예: Enemy 레이어 체크)")]
        [SerializeField] private LayerMask rollPassThroughLayers;

        [Tooltip("구르기 종료 시 머리 위 천장이 막혀 있는지 확인할 지형 레이어 (예: Ground)")]
        [SerializeField] private LayerMask ceilingCheckLayers;

        private Rigidbody2D rb;
        private CapsuleCollider2D capsuleCollider;
        private BoxCollider2D boxCollider;
        private Vector2 originalColliderSize;
        private Vector2 originalColliderOffset;
        private Color originalSpriteColor = Color.white;
        private bool isColliderShrunk;
        private bool isPassingThroughLayers;

        private float actionTimer;
        private float rollInvulnTimer;
        private float rollCooldownTimer;
        private float stepDashCooldownTimer;
        private float airStepDashRefillLockTimer;
        private int remainingAirStepDashes;

        public MobilityActionType ActiveAction { get; private set; } = MobilityActionType.None;
        public bool IsPerformingAction => ActiveAction != MobilityActionType.None;
        public bool IsRolling => ActiveAction == MobilityActionType.Roll;
        public bool IsStepDashing => ActiveAction == MobilityActionType.StepDash;
        public int ActionDirection { get; private set; } = 1;
        public float LastStepDashEndTime { get; private set; } = -999f;
        public int LastStepDashDirection { get; private set; } = 1;
        public bool HasPendingWallStepDashJump { get; private set; }

        public event Action<int> OnRollStarted;
        public event Action OnRollEnded;
        public event Action<int> OnStepDashStarted;
        public event Action OnStepDashEnded;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            capsuleCollider = GetComponent<CapsuleCollider2D>();
            boxCollider = GetComponent<BoxCollider2D>();

            if (capsuleCollider != null)
            {
                originalColliderSize = capsuleCollider.size;
                originalColliderOffset = capsuleCollider.offset;
            }
            else if (boxCollider != null)
            {
                originalColliderSize = boxCollider.size;
                originalColliderOffset = boxCollider.offset;
            }

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (wallCling == null) wallCling = GetComponent<PlayerWallCling2D>();
            if (abilityUnlocks == null) abilityUnlocks = GetComponent<PlayerAbilityUnlocks>();
            if (healthComponent == null) healthComponent = GetComponent<HealthComponent>();
            if (playerSpriteRenderer == null) playerSpriteRenderer = GetComponent<SpriteRenderer>();

            if (playerSpriteRenderer != null)
            {
                originalSpriteColor = playerSpriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnRollPressed += TryStartRoll;
                inputReader.OnStepDashRequested += TryStartStepDash;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnRollPressed -= TryStartRoll;
                inputReader.OnStepDashRequested -= TryStartStepDash;
            }

            RestoreRollEffects();
        }

        private void Update()
        {
            if (rollCooldownTimer > 0f)
            {
                rollCooldownTimer -= Time.deltaTime;
            }

            if (stepDashCooldownTimer > 0f)
            {
                stepDashCooldownTimer -= Time.deltaTime;
            }

            if (airStepDashRefillLockTimer > 0f)
            {
                airStepDashRefillLockTimer -= Time.deltaTime;
            }

            if (IsRolling && rollInvulnTimer > 0f)
            {
                rollInvulnTimer -= Time.deltaTime;
                if (rollInvulnTimer <= 0f)
                {
                    SetRollInvulnerableVisual(false);
                    healthComponent?.SetExternalInvulnerability(false);
                }
            }

            bool isGroundedOrWallClinging = (groundCheck != null && groundCheck.IsGrounded)
                || (wallCling != null && wallCling.IsWallClinging);

            if (movementData != null
                && isGroundedOrWallClinging
                && !IsStepDashing
                && airStepDashRefillLockTimer <= 0f)
            {
                remainingAirStepDashes = movementData.MaxAirStepDashes;
            }
        }

        private void FixedUpdate()
        {
            if (!IsPerformingAction || movementData == null)
            {
                return;
            }

            actionTimer -= Time.fixedDeltaTime;

            float speed = ActiveAction == MobilityActionType.Roll
                ? movementData.RollSpeed
                : movementData.StepDashSpeed;

            float gravityScale = ActiveAction == MobilityActionType.Roll
                ? movementData.RollGravityScale
                : movementData.StepDashGravityScale;

            rb.gravityScale = gravityScale;

            float verticalVelocity = gravityScale <= 0f ? 0f : rb.linearVelocity.y;
            rb.linearVelocity = new Vector2(ActionDirection * speed, verticalVelocity);

            if (ActiveAction == MobilityActionType.Roll && IsHittingWallAhead() && !HasLowCeilingAbove())
            {
                rb.linearVelocity = new Vector2(0f, verticalVelocity);
                EndCurrentAction();
                return;
            }

            if (actionTimer <= 0f)
            {
                if (ActiveAction == MobilityActionType.Roll && HasLowCeilingAbove())
                {
                    return;
                }

                EndCurrentAction();
            }
        }

        private bool IsHittingWallAhead()
        {
            Collider2D activeCol = (Collider2D)boxCollider ?? capsuleCollider;
            if (activeCol == null || groundCheck == null)
            {
                return false;
            }

            Bounds bounds = activeCol.bounds;
            Vector2 castSize = new Vector2(0.06f, Mathf.Max(0.1f, bounds.size.y - 0.12f));
            Vector2 castOrigin = new Vector2(
                ActionDirection > 0 ? bounds.max.x - 0.03f : bounds.min.x + 0.03f,
                bounds.center.y
            );

            RaycastHit2D[] hits = Physics2D.BoxCastAll(
                castOrigin,
                castSize,
                0f,
                new Vector2(ActionDirection, 0f),
                0.08f,
                groundCheck.GroundLayer
            );

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col == activeCol || col.isTrigger)
                {
                    continue;
                }

                if (Physics2D.GetIgnoreCollision(activeCol, col))
                {
                    continue;
                }

                if (Mathf.Abs(hits[i].normal.x) > 0.7f && Mathf.Sign(hits[i].normal.x) == -ActionDirection)
                {
                    return true;
                }
            }

            return false;
        }

        private void TryStartRoll()
        {
            if (movementData == null || IsPerformingAction || rollCooldownTimer > 0f)
            {
                return;
            }

            bool isGrounded = groundCheck == null || groundCheck.IsGrounded;
            if (!isGrounded && !movementData.AllowAirRoll)
            {
                return;
            }

            int direction = ResolveRollDirection();
            StartAction(MobilityActionType.Roll, direction, movementData.RollDuration);
            rollCooldownTimer = movementData.RollCooldown;
            ApplyRollEffects();
            OnRollStarted?.Invoke(direction);
        }

        private void TryStartStepDash(int direction)
        {
            if (movementData == null || IsPerformingAction || stepDashCooldownTimer > 0f || direction == 0)
            {
                return;
            }

            if (abilityUnlocks != null && !abilityUnlocks.IsStepDashUnlocked)
            {
                return;
            }

            int normalizedDir = direction > 0 ? 1 : -1;
            bool startedFromWall = false;

            if (wallCling != null && wallCling.IsWallClinging)
            {
                if (normalizedDir != -wallCling.ClingWallDirection)
                {
                    return;
                }

                wallCling.ReleaseWallCling(wallCling.WallReclingCooldown);
                startedFromWall = true;
            }
            else
            {
                bool isGrounded = groundCheck == null || groundCheck.IsGrounded;
                if (!isGrounded)
                {
                    if (!movementData.AllowAirStepDash || remainingAirStepDashes <= 0)
                    {
                        return;
                    }

                    remainingAirStepDashes--;
                }
            }

            HasPendingWallStepDashJump = startedFromWall;
            StartAction(MobilityActionType.StepDash, normalizedDir, movementData.StepDashDuration);
            stepDashCooldownTimer = movementData.StepDashCooldown;
            OnStepDashStarted?.Invoke(normalizedDir);
        }

        public void ConsumeWallStepDashJump()
        {
            HasPendingWallStepDashJump = false;
        }

        private int ResolveRollDirection()
        {
            if (inputReader != null && Mathf.Abs(inputReader.HorizontalInput) > 0.1f)
            {
                return inputReader.HorizontalInput > 0f ? 1 : -1;
            }

            return facing != null ? facing.FacingDirection : 1;
        }

        private void StartAction(MobilityActionType actionType, int direction, float duration)
        {
            ActiveAction = actionType;
            ActionDirection = direction;
            actionTimer = duration;
            facing?.SetFacing(direction);
        }

        private void EndCurrentAction()
        {
            MobilityActionType finishedAction = ActiveAction;
            float endMultiplier = finishedAction == MobilityActionType.Roll
                ? movementData.RollEndVelocityMultiplier
                : movementData.StepDashEndVelocityMultiplier;

            rb.linearVelocity = new Vector2(rb.linearVelocity.x * endMultiplier, rb.linearVelocity.y);
            rb.gravityScale = movementData.BaseGravityScale;
            ActiveAction = MobilityActionType.None;

            if (finishedAction == MobilityActionType.Roll)
            {
                RestoreRollEffects();
                OnRollEnded?.Invoke();
            }
            else if (finishedAction == MobilityActionType.StepDash)
            {
                LastStepDashEndTime = Time.time;
                LastStepDashDirection = ActionDirection;
                OnStepDashEnded?.Invoke();
            }
        }

        public void CancelActiveAction(bool applyEndVelocityMultiplier = false)
        {
            if (!IsPerformingAction)
            {
                return;
            }

            MobilityActionType canceledAction = ActiveAction;
            if (applyEndVelocityMultiplier && movementData != null)
            {
                float endMultiplier = canceledAction == MobilityActionType.Roll
                    ? movementData.RollEndVelocityMultiplier
                    : movementData.StepDashEndVelocityMultiplier;
                rb.linearVelocity = new Vector2(rb.linearVelocity.x * endMultiplier, rb.linearVelocity.y);
            }

            if (movementData != null)
            {
                rb.gravityScale = movementData.BaseGravityScale;
            }

            ActiveAction = MobilityActionType.None;
            actionTimer = 0f;

            if (canceledAction == MobilityActionType.Roll)
            {
                RestoreRollEffects();
                OnRollEnded?.Invoke();
            }
            else if (canceledAction == MobilityActionType.StepDash)
            {
                LastStepDashEndTime = Time.time;
                LastStepDashDirection = ActionDirection;
                OnStepDashEnded?.Invoke();
            }
        }

        public void ConsumeAllAirStepDashes(float refillLockDuration = 0.15f)
        {
            remainingAirStepDashes = 0;
            airStepDashRefillLockTimer = Mathf.Max(airStepDashRefillLockTimer, refillLockDuration);
        }

        private void ApplyRollEffects()
        {
            if (movementData == null)
            {
                return;
            }

            if (movementData.RollInvulnerabilityDuration > 0f)
            {
                rollInvulnTimer = movementData.RollInvulnerabilityDuration;
                healthComponent?.SetExternalInvulnerability(true);
                SetRollInvulnerableVisual(true);
            }

            SetPassThroughLayersIgnored(true);
            ShrinkColliderForRoll(movementData.RollColliderHeightMultiplier);
        }

        private void RestoreRollEffects()
        {
            rollInvulnTimer = 0f;
            healthComponent?.SetExternalInvulnerability(false);
            SetRollInvulnerableVisual(false);
            SetPassThroughLayersIgnored(false);
            RestoreColliderFromRoll();
        }

        private void SetRollInvulnerableVisual(bool active)
        {
            if (playerSpriteRenderer == null || movementData == null)
            {
                return;
            }

            Color c = playerSpriteRenderer.color;
            c.a = active ? movementData.RollInvulnerableAlpha : originalSpriteColor.a;
            playerSpriteRenderer.color = c;
        }

        private void SetPassThroughLayersIgnored(bool ignore)
        {
            if (isPassingThroughLayers == ignore)
            {
                return;
            }

            int myLayer = gameObject.layer;
            int mask = rollPassThroughLayers.value;
            for (int layer = 0; layer < 32; layer++)
            {
                if ((mask & (1 << layer)) != 0 && layer != myLayer)
                {
                    Physics2D.IgnoreLayerCollision(myLayer, layer, ignore);
                }
            }

            isPassingThroughLayers = ignore;
        }

        private void ShrinkColliderForRoll(float heightMultiplier)
        {
            if (isColliderShrunk || originalColliderSize.y <= 0.01f)
            {
                return;
            }

            float newHeight = originalColliderSize.y * Mathf.Clamp(heightMultiplier, 0.25f, 1f);
            float heightDelta = originalColliderSize.y - newHeight;
            Vector2 newSize = new Vector2(originalColliderSize.x, newHeight);
            Vector2 newOffset = new Vector2(originalColliderOffset.x, originalColliderOffset.y - heightDelta * 0.5f);

            if (capsuleCollider != null)
            {
                capsuleCollider.size = newSize;
                capsuleCollider.offset = newOffset;
                isColliderShrunk = true;
            }
            else if (boxCollider != null)
            {
                boxCollider.size = newSize;
                boxCollider.offset = newOffset;
                isColliderShrunk = true;
            }
        }

        private void RestoreColliderFromRoll()
        {
            if (!isColliderShrunk)
            {
                return;
            }

            if (capsuleCollider != null)
            {
                capsuleCollider.size = originalColliderSize;
                capsuleCollider.offset = originalColliderOffset;
            }
            else if (boxCollider != null)
            {
                boxCollider.size = originalColliderSize;
                boxCollider.offset = originalColliderOffset;
            }

            isColliderShrunk = false;
        }

        private bool HasLowCeilingAbove()
        {
            if (!isColliderShrunk || ceilingCheckLayers.value == 0)
            {
                return false;
            }

            float currentHeight = capsuleCollider != null ? capsuleCollider.size.y : (boxCollider != null ? boxCollider.size.y : 0f);
            float missingHeight = originalColliderSize.y - currentHeight;
            if (missingHeight <= 0.02f)
            {
                return false;
            }

            Vector2 checkSize = new Vector2(originalColliderSize.x * 0.85f, missingHeight);
            Vector2 checkCenter = (Vector2)transform.position
                + new Vector2(originalColliderOffset.x, originalColliderOffset.y + (originalColliderSize.y * 0.5f) - (missingHeight * 0.5f));

            Collider2D[] hits = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f, ceilingCheckLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != null && !hits[i].isTrigger && !hits[i].transform.IsChildOf(transform))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
