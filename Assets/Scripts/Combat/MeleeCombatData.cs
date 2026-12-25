using UnityEngine;

namespace MySecondTry.Combat
{
    [CreateAssetMenu(fileName = "MeleeCombatData", menuName = "MySecondTry/Combat/Melee Combat Data")]
    public class MeleeCombatData : ScriptableObject
    {
        [Header("Melee Parry Attack (Right Click)")]
        [Tooltip("근접 활 휘두르기 공격력")]
        [Min(0f)]
        [SerializeField] private float attackDamage = 10f;

        [Tooltip("허공에 휘둘렀을 때 다음 근접공격까지의 쿨타임(초) — 패링 성공 시 즉시 초기화됨")]
        [Min(0.05f)]
        [SerializeField] private float attackCooldown = 0.42f;

        [Tooltip("근접공격 애니메이션이 유지되는 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float swingAnimationDuration = 0.22f;

        [Tooltip("공격 및 패링 판정이 활성화되어 있는 시간(초)")]
        [Min(0.02f)]
        [SerializeField] private float hitboxActiveDuration = 0.16f;

        [Header("Projectile Parry Settings")]
        [Tooltip("투사체 패링 성공 시 반사 방식 (ReflectToMouse: 마우스 방향 / ReflectBack: 반대 방향 / Destroy: 파괴)")]
        [SerializeField] private ParryReflectMode parryReflectMode = ParryReflectMode.ReflectToMouse;

        [Tooltip("패링 성공 시 쿨타임을 즉시 초기화해 연속 패링이 가능하게 합니다")]
        [SerializeField] private bool resetCooldownOnParry = true;

        [Tooltip("패링 성공 순간 짧은 타격감 정지(히트스톱) 시간(초)")]
        [Range(0f, 0.2f)]
        [SerializeField] private float parryHitstopDuration = 0.06f;

        [Tooltip("패링 성공 직후 플레이어에게 주어지는 짧은 무적 시간(초)")]
        [Range(0f, 0.5f)]
        [SerializeField] private float parryInvulnerabilityDuration = 0.2f;

        [Header("Hitbox Position & Size")]
        [Tooltip("캐릭터 기준 히트박스 오프셋 (X는 공격 방향에 따라 자동 반전)")]
        [SerializeField] private Vector2 hitboxOffset = new Vector2(0.95f, 0f);

        [Tooltip("근접 공격 및 패링 판정 박스의 가로/세로 크기 (패링이 쾌적하도록 약간 넉넉하게 설정)")]
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.75f, 1.55f);

        [Tooltip("근접 공격으로 타격할 적의 레이어 (예: Enemy)")]
        [SerializeField] private LayerMask enemyLayers = ~0;

        [Tooltip("패링으로 쳐낼 투사체가 속한 레이어 (기본값: 모든 레이어에서 IParryableProjectile 탐색)")]
        [SerializeField] private LayerMask projectileLayers = ~0;

        [Header("Movement During Swing")]
        [Tooltip("지상에서 근접 공격하는 동안의 이동 속도 배율 (공중 공격은 기존 이동 관성을 그대로 유지함)")]
        [Range(0f, 1f)]
        [SerializeField] private float groundAttackMoveSpeedMultiplier = 0.4f;

        [Header("Debug Hitbox Visual")]
        [Tooltip("체크하면 우클릭 공격 순간 Game 뷰에 임시 히트박스 사각형이 표시됩니다 (평소엔 꺼두세요)")]
        [SerializeField] private bool showDebugHitbox = false;

        [Tooltip("근접 패링 시 Game 뷰에 표시할 디버그 히트박스 색상")]
        [SerializeField] private Color debugHitboxColor = new Color(1f, 0.78f, 0.2f, 0.4f);

        public float AttackDamage => attackDamage;
        public float AttackCooldown => attackCooldown;
        public float SwingAnimationDuration => swingAnimationDuration;
        public float HitboxActiveDuration => hitboxActiveDuration;

        public ParryReflectMode ParryReflectMode => parryReflectMode;
        public bool ResetCooldownOnParry => resetCooldownOnParry;
        public float ParryHitstopDuration => parryHitstopDuration;
        public float ParryInvulnerabilityDuration => parryInvulnerabilityDuration;

        public Vector2 HitboxOffset => hitboxOffset;
        public Vector2 HitboxSize => hitboxSize;
        public LayerMask EnemyLayers => enemyLayers;
        public LayerMask ProjectileLayers => projectileLayers;

        public float GroundAttackMoveSpeedMultiplier => groundAttackMoveSpeedMultiplier;

        public bool ShowDebugHitbox => showDebugHitbox;
        public Color DebugHitboxColor => debugHitboxColor;
    }
}
