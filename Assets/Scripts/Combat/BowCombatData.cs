using UnityEngine;

namespace MySecondTry.Combat
{
    [CreateAssetMenu(fileName = "BowCombatData", menuName = "MySecondTry/Combat/Bow Combat Data")]
    public class BowCombatData : ScriptableObject
    {
        [Header("화살 개수 (Ammo)")]
        [Tooltip("플레이어가 최대로 소지할 수 있는 화살 개수")]
        [Min(1)]
        [SerializeField] private int maxArrows = 5;

        [Tooltip("게임 시작 시 가지고 시작하는 화살 개수")]
        [Min(0)]
        [SerializeField] private int startingArrows = 5;

        [Header("일반 사격 - 포물선 화살 (Normal Shot)")]
        [Tooltip("일반 화살이 날아가는 초기 속도 (높을수록 더 멀리 직선에 가깝게 날아감)")]
        [Min(1f)]
        [SerializeField] private float normalArrowSpeed = 18f;

        [Tooltip("일반 화살에 적용되는 중력 배율 (높을수록 포물선이 급하게 아래로 꺾임)")]
        [Min(0f)]
        [SerializeField] private float normalArrowGravityScale = 1.5f;

        [Tooltip("일반 화살의 공격력 (추후 적 체력 시스템과 연동)")]
        [Min(0f)]
        [SerializeField] private float normalArrowDamage = 10f;

        [Tooltip("발사된 화살이 벽이나 바닥에 박힌 뒤 자동으로 사라지기까지의 시간(초)")]
        [Min(0.5f)]
        [SerializeField] private float arrowLifetime = 8f;

        [Header("풀차지 사격 - 직진 히트스캔 (Full Charge)")]
        [Tooltip("좌클릭을 몇 초 동안 유지해야 풀차지 상태가 되는지 설정 (기본 2초)")]
        [Min(0.1f)]
        [SerializeField] private float fullChargeTime = 2.0f;

        [Tooltip("풀차지 히트스캔 사격의 공격력")]
        [Min(0f)]
        [SerializeField] private float hitscanDamage = 30f;

        [Tooltip("풀차지 히트스캔 레이저의 최대 사거리")]
        [Min(1f)]
        [SerializeField] private float hitscanMaxDistance = 35f;

        [Tooltip("풀차지 히트스캔이 충돌할 레이어 (예: Ground, Enemy)")]
        [SerializeField] private LayerMask hitscanHitLayers = ~0;

        [Tooltip("풀차지 발사 후 붉은 레이저가 투명해지며 사라지는 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float laserFadeDuration = 0.3f;

        [Tooltip("풀차지 붉은 레이저의 굵기")]
        [Min(0.01f)]
        [SerializeField] private float laserWidth = 0.14f;

        [Tooltip("풀차지 레이저 색상")]
        [SerializeField] private Color laserColor = new Color(1f, 0.15f, 0.15f, 1f);

        [Header("공격 루틴 & 이동 속도 감소")]
        [Tooltip("화살을 쏜 뒤 다음 화살을 시위에 걸 때까지 걸리는 시간(초) - 연사 간격")]
        [Min(0f)]
        [SerializeField] private float nockDuration = 0.45f;

        [Tooltip("활을 당기는(조준/차지) 동안의 이동 속도 배율 (1 = 정상 속도, 0.5 = 절반 속도)")]
        [Range(0f, 1f)]
        [SerializeField] private float chargeMoveSpeedMultiplier = 0.55f;

        [Tooltip("발사 직후 다음 화살을 시위에 거는 동안의 이동 속도 배율 (1 = 정상 속도)")]
        [Range(0f, 1f)]
        [SerializeField] private float nockMoveSpeedMultiplier = 0.85f;

        [Header("차지 캔슬 규칙")]
        [Tooltip("체크하면 차지 중 점프할 때 차지가 취소됨")]
        [SerializeField] private bool cancelChargeOnJump = true;

        [Tooltip("체크하면 차지 중 구르기(Shift)를 할 때 차지가 취소됨")]
        [SerializeField] private bool cancelChargeOnRoll = true;

        [Tooltip("체크하면 차지 중 스텝 대시(더블탭)를 할 때 차지가 취소됨 (해제 시 차지 유지!)")]
        [SerializeField] private bool cancelChargeOnStepDash = false;

        [Header("예상 궤도 점선 (Trajectory Preview)")]
        [Tooltip("예상 궤도에 찍을 점의 개수 (많을수록 더 긴 궤도를 보여줌)")]
        [Range(4, 50)]
        [SerializeField] private int trajectoryPointCount = 18;

        [Tooltip("점과 점 사이의 시간 간격(초) (클수록 점 사이가 넓어지고 더 멀리 예측함)")]
        [Range(0.01f, 0.15f)]
        [SerializeField] private float trajectoryTimeStep = 0.045f;

        [Tooltip("예상 궤도 점선이 막혀서 끊길 레이어 (예: Ground, Enemy)")]
        [SerializeField] private LayerMask trajectoryCollisionLayers = ~0;

        [Tooltip("예상 궤도 점 하나의 크기")]
        [Min(0.02f)]
        [SerializeField] private float trajectoryDotSize = 0.12f;

        [Tooltip("일반 사격 조준 시 예상 궤도 점선 색상")]
        [SerializeField] private Color normalTrajectoryColor = new Color(1f, 1f, 1f, 0.7f);

        [Tooltip("풀차지 도달 시 직선 예상 궤도 점선 색상")]
        [SerializeField] private Color fullChargeTrajectoryColor = new Color(1f, 0.3f, 0.3f, 0.85f);

        [Header("풀차지 시각 연출 (Flash & Shake)")]
        [Tooltip("풀차지 도달 순간 활이 흰색으로 반짝이는 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float flashDuration = 0.12f;

        [Tooltip("풀차지 도달 순간 반짝일 색상 (기본: 흰색)")]
        [SerializeField] private Color flashColor = Color.white;

        [Tooltip("풀차지 유지 중 활이 떨리는 최대 거리 (클수록 격하게 떨림)")]
        [Min(0f)]
        [SerializeField] private float shakeAmplitude = 0.04f;

        [Tooltip("풀차지 유지 중 활이 떨리는 속도")]
        [Min(1f)]
        [SerializeField] private float shakeFrequency = 45f;

        [Header("화살 자동 회수 & 트레일 (Arrow Recall)")]
        [Tooltip("벽이나 바닥에 박힌 화살이 자동으로 플레이어에게 날아오기까지 기다리는 시간(초)")]
        [Min(0.1f)]
        [SerializeField] private float groundRecallDelay = 4.0f;

        [Tooltip("적에게서 몸통박치기로 뽑혀 나온 화살이 바닥에 떨어진 뒤 자동으로 날아오기까지 기다리는 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float dislodgedRecallDelay = 0.5f;

        [Tooltip("벽/바닥에 박힌 화살에 플레이어가 직접 가까이 갔을 때 즉시 주워지는 거리")]
        [Min(0.1f)]
        [SerializeField] private float manualPickupRadius = 1.0f;

        [Tooltip("허공으로 날아가 아무 곳에도 안 박힌 화살이 자동 회수로 전환되는 최대 비행 시간(초)")]
        [Min(0.5f)]
        [SerializeField] private float maxUnstuckFlightTime = 4.0f;

        [Tooltip("자동 회수 시작 시 화살이 플레이어 쪽으로 날아가는 초기 속도")]
        [Min(1f)]
        [SerializeField] private float recallStartSpeed = 12f;

        [Tooltip("자동 회수 중 화살이 플레이어를 향해 빨라지는 가속도")]
        [Min(0f)]
        [SerializeField] private float recallAcceleration = 45f;

        [Tooltip("자동 회수 화살이 남기는 그라데이션 트레일이 사라지는 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float recallTrailTime = 0.5f;

        [Tooltip("자동 회수 트레일의 시작 굵기")]
        [Min(0.01f)]
        [SerializeField] private float recallTrailWidth = 0.14f;

        [Tooltip("자동 회수 트레일의 시작 색상")]
        [SerializeField] private Color recallTrailStartColor = new Color(1f, 0.92f, 0.55f, 0.9f);

        [Tooltip("자동 회수 트레일의 끝 색상 (알파 0이면 자연스럽게 투명해짐)")]
        [SerializeField] private Color recallTrailEndColor = new Color(1f, 0.6f, 0.2f, 0f);

        [Tooltip("회수 중인 화살 주변에 은은하게 나는 빛 색상")]
        [SerializeField] private Color recallGlowColor = new Color(1f, 0.95f, 0.7f, 0.45f);

        [Tooltip("회수 중인 화살 주변 빛의 크기")]
        [Min(0.1f)]
        [SerializeField] private float recallGlowSize = 1.1f;

        [Tooltip("적에게서 뽑혀 나온 화살이 튕겨 나가는 최소 힘")]
        [Min(0f)]
        [SerializeField] private float dislodgedPopForceMin = 4f;

        [Tooltip("적에게서 뽑혀 나온 화살이 튕겨 나가는 최대 힘")]
        [Min(0f)]
        [SerializeField] private float dislodgedPopForceMax = 7.5f;

        [Tooltip("적에게서 뽑혀 나온 화살이 떨어질 때 적용되는 중력 배율")]
        [Min(0f)]
        [SerializeField] private float dislodgedGravityScale = 2.2f;

        [Header("화살 더블점프 (해금 능력 - 공중에서 S + 좌클릭)")]
        [Tooltip("공중에서 아래로 화살을 쏘아 반동으로 더블점프할 때 위로 솟구치는 힘")]
        [Min(1f)]
        [SerializeField] private float arrowDoubleJumpVelocity = 13.5f;

        [Tooltip("착지하기 전까지 공중에서 화살 더블점프를 사용할 수 있는 최대 횟수 (기본 1회)")]
        [Min(1)]
        [SerializeField] private int maxAirArrowJumps = 1;

        [Header("Arrow Double-Jump Recoil VFX")]
        [Tooltip("화살 더블점프 반동 충격파 이펙트가 사라지는 전체 시간(초)")]
        [Range(0.08f, 0.6f)]
        [SerializeField] private float arrowJumpVfxDuration = 0.24f;

        [Tooltip("납작한 타원형 바람 충격파 고리의 최대 가로 반지름")]
        [Min(0.2f)]
        [SerializeField] private float arrowJumpRingRadiusX = 1.15f;

        [Tooltip("납작한 타원형 바람 충격파 고리의 최대 세로 반지름 (작을수록 납작해 보임)")]
        [Min(0.05f)]
        [SerializeField] private float arrowJumpRingRadiusY = 0.26f;

        [Tooltip("충격파 고리 및 도트 바람 입자 색상")]
        [SerializeField] private Color arrowJumpRingColor = new Color(1f, 0.96f, 0.86f, 0.92f);

        [Tooltip("발밑 아래쪽 화살 발사 섬광 색상")]
        [SerializeField] private Color arrowJumpFlashColor = new Color(1f, 0.84f, 0.4f, 1f);

        [Tooltip("좌우로 톡 튀는 작은 도트 티끌 개수")]
        [Range(0, 12)]
        [SerializeField] private int arrowJumpSparkCount = 6;

        [Tooltip("플레이어 중심 기준 반동 이펙트가 생성될 발밑 Y 오프셋")]
        [SerializeField] private float arrowJumpVfxYOffset = -0.85f;

        public int MaxArrows => maxArrows;
        public int StartingArrows => Mathf.Clamp(startingArrows, 0, maxArrows);

        public float NormalArrowSpeed => normalArrowSpeed;
        public float NormalArrowGravityScale => normalArrowGravityScale;
        public float NormalArrowDamage => normalArrowDamage;
        public float ArrowLifetime => arrowLifetime;

        public float FullChargeTime => fullChargeTime;
        public float HitscanDamage => hitscanDamage;
        public float HitscanMaxDistance => hitscanMaxDistance;
        public LayerMask HitscanHitLayers => hitscanHitLayers;
        public float LaserFadeDuration => laserFadeDuration;
        public float LaserWidth => laserWidth;
        public Color LaserColor => laserColor;

        public float NockDuration => nockDuration;
        public float ChargeMoveSpeedMultiplier => chargeMoveSpeedMultiplier;
        public float NockMoveSpeedMultiplier => nockMoveSpeedMultiplier;

        public bool CancelChargeOnJump => cancelChargeOnJump;
        public bool CancelChargeOnRoll => cancelChargeOnRoll;
        public bool CancelChargeOnStepDash => cancelChargeOnStepDash;

        public int TrajectoryPointCount => trajectoryPointCount;
        public float TrajectoryTimeStep => trajectoryTimeStep;
        public LayerMask TrajectoryCollisionLayers => trajectoryCollisionLayers;
        public float TrajectoryDotSize => trajectoryDotSize;
        public Color NormalTrajectoryColor => normalTrajectoryColor;
        public Color FullChargeTrajectoryColor => fullChargeTrajectoryColor;

        public float FlashDuration => flashDuration;
        public Color FlashColor => flashColor;
        public float ShakeAmplitude => shakeAmplitude;
        public float ShakeFrequency => shakeFrequency;

        public float GroundRecallDelay => groundRecallDelay;
        public float DislodgedRecallDelay => dislodgedRecallDelay;
        public float ManualPickupRadius => manualPickupRadius;
        public float MaxUnstuckFlightTime => maxUnstuckFlightTime;
        public float RecallStartSpeed => recallStartSpeed;
        public float RecallAcceleration => recallAcceleration;
        public float RecallTrailTime => recallTrailTime;
        public float RecallTrailWidth => recallTrailWidth;
        public Color RecallTrailStartColor => recallTrailStartColor;
        public Color RecallTrailEndColor => recallTrailEndColor;
        public Color RecallGlowColor => recallGlowColor;
        public float RecallGlowSize => recallGlowSize;
        public float DislodgedPopForceMin => dislodgedPopForceMin;
        public float DislodgedPopForceMax => dislodgedPopForceMax;
        public float DislodgedGravityScale => dislodgedGravityScale;

        public float ArrowDoubleJumpVelocity => arrowDoubleJumpVelocity;
        public int MaxAirArrowJumps => maxAirArrowJumps;

        public float ArrowJumpVfxDuration => arrowJumpVfxDuration;
        public float ArrowJumpRingRadiusX => arrowJumpRingRadiusX;
        public float ArrowJumpRingRadiusY => arrowJumpRingRadiusY;
        public Color ArrowJumpRingColor => arrowJumpRingColor;
        public Color ArrowJumpFlashColor => arrowJumpFlashColor;
        public int ArrowJumpSparkCount => arrowJumpSparkCount;
        public float ArrowJumpVfxYOffset => arrowJumpVfxYOffset;
    }
}
