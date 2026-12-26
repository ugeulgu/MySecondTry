using UnityEngine;
using MySecondTry.Combat;

namespace MySecondTry.Player
{
    public class PlayerAnimator2D : MonoBehaviour
    {
        [Header("References (Auto-Found if Empty)")]
        [Tooltip("애니메이션을 재생할 Animator 컴포넌트")]
        [SerializeField] private Animator animator;

        [Tooltip("속도와 방향 전환 상태를 읽을 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("접지 여부를 읽을 PlayerGroundCheck")]
        [SerializeField] private PlayerGroundCheck groundCheck;

        [Tooltip("구르기/대시 상태를 읽을 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("스텝대시점프 몸통박치기 유지 여부를 읽을 PlayerShoulderBash")]
        [SerializeField] private PlayerShoulderBash shoulderBash;

        [Tooltip("끈끈이벽 벽타기 상태를 읽을 PlayerWallCling2D")]
        [SerializeField] private PlayerWallCling2D wallCling;

        [Tooltip("근접 패링 공격 상태를 읽을 PlayerMeleeAttack")]
        [SerializeField] private PlayerMeleeAttack meleeAttack;

        [Tooltip("모서리 균형 시 낭떠러지 방향을 바라보게 할 PlayerFacing")]
        [SerializeField] private PlayerFacing facing;

        [Tooltip("활 조준 중에는 모서리 방향 자동 전환을 막기 위한 PlayerBowAttack")]
        [SerializeField] private PlayerBowAttack bowAttack;

        [Tooltip("입력 방향을 읽을 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Header("Speed Thresholds")]
        [Tooltip("이 속도 이상 움직이면 Standing -> Walking 으로 전환")]
        [Min(0.01f)]
        [SerializeField] private float walkSpeedThreshold = 0.25f;

        [Tooltip("이 속도 이상 빨라지면 Walking -> Running 으로 전환 (활 조준 감속 시 자동으로 Walking 유지)")]
        [Min(0.1f)]
        [SerializeField] private float runSpeedThreshold = 5.5f;

        [Header("Turnaround (Skid) Settings")]
        [Tooltip("이 속도 이상으로 달리다가 반대 키를 눌렀을 때만 방향 전환(Turn) 애니메이션 발동 (제자리 비비기 방지)")]
        [Min(0.5f)]
        [SerializeField] private float turnTriggerMinSpeed = 4.8f;

        [Tooltip("방향 전환 애니메이션이 너무 짧게 깜빡이지 않도록 유지할 최소 시간(초)")]
        [Range(0.05f, 0.4f)]
        [SerializeField] private float minTurnDuration = 0.14f;

        [Header("Animator Parameter Names")]
        [Tooltip("Animator의 float 파라미터 이름 (수평 이동 속력)")]
        [SerializeField] private string speedParam = "Speed";

        [Tooltip("Animator의 bool 파라미터 이름 (걷기 이상 이동 중)")]
        [SerializeField] private string isMovingParam = "IsMoving";

        [Tooltip("Animator의 bool 파라미터 이름 (달리기 속도 이상)")]
        [SerializeField] private string isRunningParam = "IsRunning";

        [Tooltip("Animator의 bool 파라미터 이름 (고속 급정거 방향 전환 중)")]
        [SerializeField] private string isTurningParam = "IsTurning";

        [Tooltip("Animator의 bool 파라미터 이름 (지면 접지 여부)")]
        [SerializeField] private string isGroundedParam = "IsGrounded";

        [Tooltip("Animator의 float 파라미터 이름 (수직 속도 - 추후 점프/낙하용)")]
        [SerializeField] private string verticalVelocityParam = "VerticalVelocity";

        [Tooltip("Animator의 bool 파라미터 이름 (구르기 중 - 추후 구르기 모션용)")]
        [SerializeField] private string isRollingParam = "IsRolling";

        [Tooltip("Animator의 bool 파라미터 이름 (스텝대시 또는 스텝대시점프 몸통박치기 중)")]
        [SerializeField] private string isStepDashingParam = "IsStepDashing";

        [Tooltip("Animator의 bool 파라미터 이름 (끈끈이벽 벽타기 중)")]
        [SerializeField] private string isWallClingingParam = "IsWallClinging";

        [Tooltip("Animator의 bool 파라미터 이름 (근접 패링 공격 중)")]
        [SerializeField] private string isMeleeAttackingParam = "IsMeleeAttacking";

        [Tooltip("Animator의 bool 파라미터 이름 (모서리에서 앞발이 허공에 떠 균형 잡는 중)")]
        [SerializeField] private string isEdgeBalancingParam = "IsEdgeBalancing";

        private int speedHash;
        private int isMovingHash;
        private int isRunningHash;
        private int isTurningHash;
        private int isGroundedHash;
        private int verticalVelocityHash;
        private int isRollingHash;
        private int isStepDashingHash;
        private int isWallClingingHash;
        private int isMeleeAttackingHash;
        private int isEdgeBalancingHash;

        private bool hasSpeedParam;
        private bool hasIsMovingParam;
        private bool hasIsRunningParam;
        private bool hasIsTurningParam;
        private bool hasIsGroundedParam;
        private bool hasVerticalVelocityParam;
        private bool hasIsRollingParam;
        private bool hasIsStepDashingParam;
        private bool hasIsWallClingingParam;
        private bool hasIsMeleeAttackingParam;
        private bool hasIsEdgeBalancingParam;

        private bool isTurningState;
        private float turnHoldTimer;
        private int turnTargetDirection;

        public bool IsTurning => isTurningState;
        public bool IsStandingIdle { get; private set; }

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (shoulderBash == null) shoulderBash = GetComponent<PlayerShoulderBash>();
            if (wallCling == null) wallCling = GetComponent<PlayerWallCling2D>();
            if (meleeAttack == null) meleeAttack = GetComponent<PlayerMeleeAttack>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (bowAttack == null) bowAttack = GetComponent<PlayerBowAttack>();
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();

            CacheAnimatorParameters();
        }

        private void Update()
        {
            if (animator == null || motor == null)
            {
                return;
            }

            float vx = motor.HorizontalVelocity;
            float speed = Mathf.Abs(vx);
            float vy = motor.VerticalVelocity;
            bool isGrounded = groundCheck == null || groundCheck.IsGrounded;
            bool isRolling = dashController != null && dashController.IsRolling;
            bool isStepDashing = (dashController != null && dashController.IsStepDashing)
                || (shoulderBash != null && shoulderBash.IsShoulderBashing);
            bool isWallClinging = wallCling != null && wallCling.IsWallClinging;
            bool isMeleeAttacking = meleeAttack != null && meleeAttack.IsAttacking;
            float inputX = inputReader != null ? inputReader.HorizontalInput : 0f;

            UpdateTurnState(vx, speed, inputX, isGrounded, isRolling);

            bool isMoving = speed >= walkSpeedThreshold;
            bool isRunning = speed >= runSpeedThreshold;
            bool isAimingBow = bowAttack != null && bowAttack.IsCharging;
            bool isEdgeBalancing = isGrounded
                && !isMoving
                && !isTurningState
                && !isRolling
                && !isStepDashing
                && !isWallClinging
                && !isMeleeAttacking
                && !isAimingBow
                && groundCheck != null
                && groundCheck.LedgeDropDirection != 0;

            if (isEdgeBalancing && facing != null)
            {
                facing.SetFacing(groundCheck.LedgeDropDirection);
            }

            IsStandingIdle = isGrounded && !isMoving && !isTurningState && !isRolling && !isStepDashing && !isWallClinging && !isMeleeAttacking && !isEdgeBalancing;

            if (hasSpeedParam) animator.SetFloat(speedHash, speed);
            if (hasIsMovingParam) animator.SetBool(isMovingHash, isMoving);
            if (hasIsRunningParam) animator.SetBool(isRunningHash, isRunning);
            if (hasIsTurningParam) animator.SetBool(isTurningHash, isTurningState);
            if (hasIsGroundedParam) animator.SetBool(isGroundedHash, isGrounded);
            if (hasVerticalVelocityParam) animator.SetFloat(verticalVelocityHash, vy);
            if (hasIsRollingParam) animator.SetBool(isRollingHash, isRolling);
            if (hasIsStepDashingParam) animator.SetBool(isStepDashingHash, isStepDashing);
            if (hasIsWallClingingParam) animator.SetBool(isWallClingingHash, isWallClinging);
            if (hasIsMeleeAttackingParam) animator.SetBool(isMeleeAttackingHash, isMeleeAttacking);
            if (hasIsEdgeBalancingParam) animator.SetBool(isEdgeBalancingHash, isEdgeBalancing);
        }

        private void UpdateTurnState(float vx, float speed, float inputX, bool isGrounded, bool isRolling)
        {
            if (!isGrounded || isRolling || (dashController != null && dashController.IsStepDashing))
            {
                isTurningState = false;
                turnHoldTimer = 0f;
                return;
            }

            bool hasOppositeInput = Mathf.Abs(inputX) > 0.1f
                && Mathf.Abs(vx) > 0.1f
                && Mathf.Sign(inputX) != Mathf.Sign(vx);

            if (!isTurningState)
            {
                if (hasOppositeInput && speed >= turnTriggerMinSpeed)
                {
                    isTurningState = true;
                    turnHoldTimer = minTurnDuration;
                    turnTargetDirection = inputX > 0f ? 1 : -1;
                }
            }
            else
            {
                if (turnHoldTimer > 0f)
                {
                    turnHoldTimer -= Time.deltaTime;
                }

                bool reachedOppositeRunSpeed = Mathf.Sign(vx) == turnTargetDirection && speed >= runSpeedThreshold * 0.85f;
                bool stoppedPressingTarget = Mathf.Abs(inputX) <= 0.1f || (inputX > 0f ? 1 : -1) != turnTargetDirection;

                if (turnHoldTimer <= 0f && (reachedOppositeRunSpeed || stoppedPressingTarget))
                {
                    isTurningState = false;
                }
            }
        }

        private void CacheAnimatorParameters()
        {
            speedHash = Animator.StringToHash(speedParam);
            isMovingHash = Animator.StringToHash(isMovingParam);
            isRunningHash = Animator.StringToHash(isRunningParam);
            isTurningHash = Animator.StringToHash(isTurningParam);
            isGroundedHash = Animator.StringToHash(isGroundedParam);
            verticalVelocityHash = Animator.StringToHash(verticalVelocityParam);
            isRollingHash = Animator.StringToHash(isRollingParam);
            isStepDashingHash = Animator.StringToHash(isStepDashingParam);
            isWallClingingHash = Animator.StringToHash(isWallClingingParam);
            isMeleeAttackingHash = Animator.StringToHash(isMeleeAttackingParam);
            isEdgeBalancingHash = Animator.StringToHash(isEdgeBalancingParam);

            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;
            for (int i = 0; i < parameters.Length; i++)
            {
                int hash = parameters[i].nameHash;
                if (hash == speedHash) hasSpeedParam = true;
                else if (hash == isMovingHash) hasIsMovingParam = true;
                else if (hash == isRunningHash) hasIsRunningParam = true;
                else if (hash == isTurningHash) hasIsTurningParam = true;
                else if (hash == isGroundedHash) hasIsGroundedParam = true;
                else if (hash == verticalVelocityHash) hasVerticalVelocityParam = true;
                else if (hash == isRollingHash) hasIsRollingParam = true;
                else if (hash == isStepDashingHash) hasIsStepDashingParam = true;
                else if (hash == isWallClingingHash) hasIsWallClingingParam = true;
                else if (hash == isMeleeAttackingHash) hasIsMeleeAttackingParam = true;
                else if (hash == isEdgeBalancingHash) hasIsEdgeBalancingParam = true;
            }
        }
    }
}
