using UnityEngine;

namespace MySecondTry.Player
{
    [CreateAssetMenu(fileName = "PlayerMovementData", menuName = "MySecondTry/Player/Movement Data")]
    public class PlayerMovementData : ScriptableObject
    {
        [Header("Horizontal Movement - Ground")]
        [Tooltip("최대 좌우 이동 속도")]
        [Min(0f)]
        [SerializeField] private float maxMoveSpeed = 8f;

        [Tooltip("지상에서 최대 속도까지 도달하는 가속도")]
        [Min(0f)]
        [SerializeField] private float groundAcceleration = 55f;

        [Tooltip("지상에서 입력을 뗐을 때 멈추는 감속도 (낮을수록 관성이 크게 남음)")]
        [Min(0f)]
        [SerializeField] private float groundDeceleration = 40f;

        [Tooltip("지상에서 반대 방향으로 꺾을 때의 방향 전환 가속도")]
        [Min(0f)]
        [SerializeField] private float groundTurnAcceleration = 90f;

        [Header("Horizontal Movement - Air")]
        [Tooltip("공중에서 좌우 입력 시 가속도")]
        [Min(0f)]
        [SerializeField] private float airAcceleration = 32f;

        [Tooltip("공중에서 입력을 뗐을 때 감속도")]
        [Min(0f)]
        [SerializeField] private float airDeceleration = 16f;

        [Tooltip("공중에서 반대 방향으로 꺾을 때의 방향 전환 가속도")]
        [Min(0f)]
        [SerializeField] private float airTurnAcceleration = 48f;

        [Header("Jump & Gravity")]
        [Tooltip("점프 초기 상승 속도")]
        [Min(0f)]
        [SerializeField] private float jumpVelocity = 14f;

        [Tooltip("상승 중 점프 버튼을 뗐을 때 수직 속도에 곱할 비율 (낮을수록 짧은 점프 가능)")]
        [Range(0.1f, 1f)]
        [SerializeField] private float jumpCutMultiplier = 0.5f;

        [Tooltip("발판 끝을 벗어난 뒤에도 점프가 인정되는 코요테 타임(초)")]
        [Min(0f)]
        [SerializeField] private float coyoteTime = 0.12f;

        [Tooltip("착지 직전 미리 누른 점프 입력을 기억하는 버퍼 시간(초)")]
        [Min(0f)]
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Tooltip("기본 중력 배율")]
        [Min(0f)]
        [SerializeField] private float baseGravityScale = 3.2f;

        [Tooltip("낙하 시 추가되는 중력 배율")]
        [Min(1f)]
        [SerializeField] private float fallGravityMultiplier = 1.6f;

        [Tooltip("최대 낙하 속도 제한")]
        [Min(0f)]
        [SerializeField] private float maxFallSpeed = 22f;

        [Header("Roll (Shift)")]
        [Tooltip("구르기 이동 속도")]
        [Min(0f)]
        [SerializeField] private float rollSpeed = 12.5f;

        [Tooltip("구르기 지속 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float rollDuration = 0.3f;

        [Tooltip("구르기 재사용 대기시간(초)")]
        [Min(0f)]
        [SerializeField] private float rollCooldown = 0.55f;

        [Tooltip("구르기 종료 시 남는 수평 속도 비율 (관성 유지)")]
        [Range(0f, 1f)]
        [SerializeField] private float rollEndVelocityMultiplier = 0.5f;

        [Tooltip("구르기 중 적용할 중력 배율")]
        [Min(0f)]
        [SerializeField] private float rollGravityScale = 1.5f;

        [Tooltip("공중에서 구르기 허용 여부")]
        [SerializeField] private bool allowAirRoll = false;

        [Tooltip("구르기 시작 후 무적(i-frame)이 유지되는 시간(초) (구르기 지속시간보다 길면 구르기 끝날 때 함께 종료)")]
        [Min(0f)]
        [SerializeField] private float rollInvulnerabilityDuration = 0.28f;

        [Tooltip("구르기 중 캐릭터 콜라이더 높이 축소 비율 (0.5 = 절반 키로 줄어들어 천장이 낮은 통로를 통과 가능)")]
        [Range(0.25f, 1f)]
        [SerializeField] private float rollColliderHeightMultiplier = 0.5f;

        [Tooltip("구르기 무적 프레임 중 캐릭터 스프라이트의 반투명도 (무적 여부를 눈으로 확인하기 위함)")]
        [Range(0.15f, 1f)]
        [SerializeField] private float rollInvulnerableAlpha = 0.5f;

        [Header("Step Dash (Double-Tap)")]
        [Tooltip("짧은 스텝 대시 이동 속도")]
        [Min(0f)]
        [SerializeField] private float stepDashSpeed = 18f;

        [Tooltip("짧은 스텝 대시 지속 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float stepDashDuration = 0.14f;

        [Tooltip("짧은 스텝 대시 재사용 대기시간(초)")]
        [Min(0f)]
        [SerializeField] private float stepDashCooldown = 0.35f;

        [Tooltip("스텝 대시 종료 시 남는 수평 속도 비율")]
        [Range(0f, 1f)]
        [SerializeField] private float stepDashEndVelocityMultiplier = 0.4f;

        [Tooltip("스텝 대시 중 적용할 중력 배율 (0이면 수평 직선 돌진)")]
        [Min(0f)]
        [SerializeField] private float stepDashGravityScale = 0f;

        [Tooltip("같은 방향 연속 입력(더블탭)으로 인정할 최대 간격(초)")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float doubleTapWindow = 0.25f;

        [Tooltip("공중에서 스텝 대시 허용 여부")]
        [SerializeField] private bool allowAirStepDash = true;

        [Tooltip("착지 전까지 공중에서 사용할 수 있는 스텝 대시 횟수")]
        [Min(0)]
        [SerializeField] private int maxAirStepDashes = 1;

        [Header("Step Dash Jump (대시 관성 점프)")]
        [Tooltip("스텝 대시 종료 후 이 시간(초) 이내에 점프하면 대시 관성을 유지한 원거리 점프가 발동됨 (기본 0.2초)")]
        [Min(0f)]
        [SerializeField] private float stepDashJumpWindow = 0.2f;

        [Tooltip("대시 점프 시 스텝 대시 속도의 몇 배를 수평 관성으로 유지할지 배율")]
        [Min(0.5f)]
        [SerializeField] private float stepDashJumpSpeedMultiplier = 1.0f;

        [Tooltip("대시 점프 시 기본 점프력의 몇 배로 수직 상승할지 배율")]
        [Range(0.5f, 1.5f)]
        [SerializeField] private float stepDashJumpVerticalMultiplier = 1.0f;

        [Tooltip("공중에서 기본 최대 이동속도보다 빠르게 날아갈 때 적용되는 공기 저항 (0이면 관성 100% 유지, 낮을수록 멀리 날아감)")]
        [Min(0f)]
        [SerializeField] private float highSpeedAirDrag = 4f;

        public float MaxMoveSpeed => maxMoveSpeed;
        public float GroundAcceleration => groundAcceleration;
        public float GroundDeceleration => groundDeceleration;
        public float GroundTurnAcceleration => groundTurnAcceleration;

        public float AirAcceleration => airAcceleration;
        public float AirDeceleration => airDeceleration;
        public float AirTurnAcceleration => airTurnAcceleration;

        public float JumpVelocity => jumpVelocity;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float CoyoteTime => coyoteTime;
        public float JumpBufferTime => jumpBufferTime;
        public float BaseGravityScale => baseGravityScale;
        public float FallGravityMultiplier => fallGravityMultiplier;
        public float MaxFallSpeed => maxFallSpeed;

        public float RollSpeed => rollSpeed;
        public float RollDuration => rollDuration;
        public float RollCooldown => rollCooldown;
        public float RollEndVelocityMultiplier => rollEndVelocityMultiplier;
        public float RollGravityScale => rollGravityScale;
        public bool AllowAirRoll => allowAirRoll;
        public float RollInvulnerabilityDuration => rollInvulnerabilityDuration;
        public float RollColliderHeightMultiplier => rollColliderHeightMultiplier;
        public float RollInvulnerableAlpha => rollInvulnerableAlpha;

        public float StepDashSpeed => stepDashSpeed;
        public float StepDashDuration => stepDashDuration;
        public float StepDashCooldown => stepDashCooldown;
        public float StepDashEndVelocityMultiplier => stepDashEndVelocityMultiplier;
        public float StepDashGravityScale => stepDashGravityScale;
        public float DoubleTapWindow => doubleTapWindow;
        public bool AllowAirStepDash => allowAirStepDash;
        public int MaxAirStepDashes => maxAirStepDashes;

        public float StepDashJumpWindow => stepDashJumpWindow;
        public float StepDashJumpSpeedMultiplier => stepDashJumpSpeedMultiplier;
        public float StepDashJumpVerticalMultiplier => stepDashJumpVerticalMultiplier;
        public float HighSpeedAirDrag => highSpeedAirDrag;
    }
}
