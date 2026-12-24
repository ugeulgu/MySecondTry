using System;
using UnityEngine;
using MySecondTry.Core;

namespace MySecondTry.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerWallCling2D : MonoBehaviour
    {
        [Header("연결 컴포넌트 (비워두면 같은 오브젝트에서 자동 검색)")]
        [Tooltip("점프 및 이동 입력을 받을 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("바닥 접지 여부를 확인할 PlayerGroundCheck")]
        [SerializeField] private PlayerGroundCheck groundCheck;

        [Tooltip("스텝 대시 및 구르기 상태를 확인할 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("벽점프 반동과 입력 잠금을 적용할 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("벽타기 및 벽점프 시 캐릭터 방향을 맞출 PlayerFacing")]
        [SerializeField] private PlayerFacing facing;

        [Header("벽 감지 박스 설정")]
        [Tooltip("캐릭터 중심 기준 측면 벽 감지 박스 오프셋 (X는 좌/우 양쪽에 대칭 적용)")]
        [SerializeField] private Vector2 wallCheckOffset = new Vector2(0.55f, 0f);

        [Tooltip("측면 벽 감지 박스 크기")]
        [SerializeField] private Vector2 wallCheckSize = new Vector2(0.16f, 1.1f);

        [Tooltip("벽으로 감지할 레이어 (기본: Ground)")]
        [SerializeField] private LayerMask wallLayers = ~0;

        [Header("끈끈이벽 고정 & 미끄러짐 수치")]
        [Tooltip("끈끈이벽에 처음 닿았을 때 미끄러지지 않고 딱 고정되는 시간(초) (기본 0.5초)")]
        [Min(0f)]
        [SerializeField] private float wallStickDuration = 0.5f;

        [Tooltip("고정 시간이 끝난 뒤 아래로 서서히 미끄러져 내려가는 속도")]
        [Min(0f)]
        [SerializeField] private float wallSlideSpeed = 2.2f;

        [Tooltip("벽점프 또는 벽 스텝대시 직후 같은 벽에 바로 다시 붙지 않도록 막는 시간(초)")]
        [Min(0.02f)]
        [SerializeField] private float wallReclingCooldown = 0.16f;

        [Header("벽점프 수치 (한쪽 벽 등반 조절 가능)")]
        [Tooltip("벽점프 시 벽의 반대 방향으로 튕겨 나가는 수평 반동 세기")]
        [Min(0f)]
        [SerializeField] private float wallJumpHorizontalVelocity = 9.5f;

        [Tooltip("벽점프 시 위로 솟구치는 수직 점프 세기")]
        [Min(0f)]
        [SerializeField] private float wallJumpVerticalVelocity = 14.5f;

        [Tooltip("벽점프 직후 반대 방향 반동이 유지되는 시간(초) (짧을수록 같은 한쪽 벽으로 빠르게 돌아가 위로 계속 올라가기 쉬움)")]
        [Range(0.02f, 0.4f)]
        [SerializeField] private float wallJumpControlLockDuration = 0.12f;

        [Header("디버그 기즈모")]
        [Tooltip("Scene 뷰에서 좌/우 벽 감지 박스를 표시할 색상")]
        [SerializeField] private Color gizmoColor = new Color(0.3f, 1f, 0.5f, 0.85f);

        private Rigidbody2D rb;
        private float stickTimer;
        private float reclingCooldownTimer;

        public bool IsWallClinging { get; private set; }
        public int ClingWallDirection { get; private set; }
        public float WallReclingCooldown => wallReclingCooldown;

        public event Action<int> OnWallClingStarted;
        public event Action OnWallClingEnded;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnJumpPressed += HandleJumpPressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnJumpPressed -= HandleJumpPressed;
            }

            ReleaseWallCling(0f);
        }

        private void Update()
        {
            if (reclingCooldownTimer > 0f)
            {
                reclingCooldownTimer -= Time.deltaTime;
            }
        }

        private void FixedUpdate()
        {
            bool isGrounded = groundCheck != null && groundCheck.IsGrounded;

            if (IsWallClinging)
            {
                if (isGrounded || !IsTouchingStickyWall(ClingWallDirection))
                {
                    ReleaseWallCling(0.05f);
                    return;
                }

                UpdateWallClingPhysics();
                return;
            }

            if (isGrounded || reclingCooldownTimer > 0f)
            {
                return;
            }

            if (dashController != null && dashController.IsRolling)
            {
                return;
            }

            int detectedWallDir = DetectStickyWallDirection();
            if (detectedWallDir == 0)
            {
                return;
            }

            // 스텝 대시 중 끈끈이벽에 부딪히면 대시를 멈추고 바로 벽타기 시작
            if (dashController != null && dashController.IsStepDashing)
            {
                if (dashController.ActionDirection != detectedWallDir)
                {
                    return;
                }

                dashController.CancelActiveAction(applyEndVelocityMultiplier: false);
            }

            StartWallCling(detectedWallDir);
        }

        private void StartWallCling(int wallDirection)
        {
            IsWallClinging = true;
            ClingWallDirection = wallDirection;
            stickTimer = wallStickDuration;

            rb.gravityScale = 0f;
            rb.linearVelocity = Vector2.zero;
            facing?.SetFacing(wallDirection);

            OnWallClingStarted?.Invoke(wallDirection);
        }

        private void UpdateWallClingPhysics()
        {
            rb.gravityScale = 0f;

            if (stickTimer > 0f)
            {
                stickTimer -= Time.fixedDeltaTime;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                rb.linearVelocity = new Vector2(0f, -wallSlideSpeed);
            }
        }

        private void HandleJumpPressed()
        {
            if (!IsWallClinging)
            {
                return;
            }

            int jumpDirection = -ClingWallDirection;
            ReleaseWallCling(wallReclingCooldown);

            motor?.ConsumePendingJumpPress();
            motor?.ApplyExternalImpulse(
                new Vector2(jumpDirection * wallJumpHorizontalVelocity, wallJumpVerticalVelocity),
                wallJumpControlLockDuration
            );
            facing?.SetFacing(jumpDirection);
        }

        public void ReleaseWallCling(float cooldownSeconds)
        {
            if (!IsWallClinging)
            {
                if (cooldownSeconds > 0f)
                {
                    reclingCooldownTimer = Mathf.Max(reclingCooldownTimer, cooldownSeconds);
                }
                return;
            }

            IsWallClinging = false;
            ClingWallDirection = 0;
            stickTimer = 0f;
            reclingCooldownTimer = Mathf.Max(reclingCooldownTimer, cooldownSeconds);

            OnWallClingEnded?.Invoke();
        }

        private int DetectStickyWallDirection()
        {
            if (IsTouchingStickyWall(1))
            {
                return 1;
            }

            if (IsTouchingStickyWall(-1))
            {
                return -1;
            }

            return 0;
        }

        private bool IsTouchingStickyWall(int direction)
        {
            Vector2 center = GetWallCheckCenter(direction);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, wallCheckSize, 0f, wallLayers);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.isTrigger || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                WallSurface surface = col.GetComponentInParent<WallSurface>();
                if (surface != null && surface.AllowsWallCling)
                {
                    return true;
                }
            }

            return false;
        }

        private Vector2 GetWallCheckCenter(int direction)
        {
            return (Vector2)transform.position + new Vector2(wallCheckOffset.x * direction, wallCheckOffset.y);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = gizmoColor;
            Vector3 size = new Vector3(wallCheckSize.x, wallCheckSize.y, 0.01f);

            Vector2 rightCenter = GetWallCheckCenter(1);
            Gizmos.DrawWireCube(new Vector3(rightCenter.x, rightCenter.y, 0f), size);

            Vector2 leftCenter = GetWallCheckCenter(-1);
            Gizmos.DrawWireCube(new Vector3(leftCenter.x, leftCenter.y, 0f), size);
        }
    }
}
