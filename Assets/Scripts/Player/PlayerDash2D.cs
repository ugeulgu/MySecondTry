using System;
using UnityEngine;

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

        private Rigidbody2D rb;

        private float actionTimer;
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

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (wallCling == null) wallCling = GetComponent<PlayerWallCling2D>();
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

            if (movementData != null
                && groundCheck != null
                && groundCheck.IsGrounded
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

            if (actionTimer <= 0f)
            {
                EndCurrentAction();
            }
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
            OnRollStarted?.Invoke(direction);
        }

        private void TryStartStepDash(int direction)
        {
            if (movementData == null || IsPerformingAction || stepDashCooldownTimer > 0f || direction == 0)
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
    }
}
