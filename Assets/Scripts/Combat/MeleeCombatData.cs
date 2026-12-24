using UnityEngine;

namespace MySecondTry.Combat
{
    [CreateAssetMenu(fileName = "MeleeCombatData", menuName = "MySecondTry/Combat/Melee Combat Data")]
    public class MeleeCombatData : ScriptableObject
    {
        [Header("근접 2타 공격 수치 (우클릭)")]
        [Tooltip("1타 휘두르기 공격력")]
        [Min(0f)]
        [SerializeField] private float attack1Damage = 8f;

        [Tooltip("2타 휘두르기 공격력")]
        [Min(0f)]
        [SerializeField] private float attack2Damage = 12f;

        [Tooltip("공격 후 다음 타수를 입력할 수 있기까지의 최소 간격(초)")]
        [Min(0.05f)]
        [SerializeField] private float attackCooldown = 0.28f;

        [Tooltip("이 시간(초) 안에 다음 우클릭을 안 누르면 다시 1타부터 시작")]
        [Min(0.1f)]
        [SerializeField] private float comboResetWindow = 0.8f;

        [Tooltip("공격 히트박스가 활성화된 채 유지되는 시간(초)")]
        [Min(0.02f)]
        [SerializeField] private float hitboxActiveDuration = 0.14f;

        [Header("히트박스 위치 및 크기")]
        [Tooltip("캐릭터 기준 히트박스 오프셋 (X는 캐릭터가 바라보는 방향에 따라 자동 반전)")]
        [SerializeField] private Vector2 hitboxOffset = new Vector2(0.95f, 0f);

        [Tooltip("근접 공격 히트박스의 가로/세로 크기")]
        [SerializeField] private Vector2 hitboxSize = new Vector2(1.4f, 1.2f);

        [Tooltip("근접 공격으로 타격할 적의 레이어 (예: Enemy)")]
        [SerializeField] private LayerMask enemyLayers = ~0;

        [Header("공격 중 이동 속도")]
        [Tooltip("지상에서 근접 공격하는 동안의 이동 속도 배율 (공중 공격은 기존 이동 관성을 그대로 유지함)")]
        [Range(0f, 1f)]
        [SerializeField] private float groundAttackMoveSpeedMultiplier = 0.4f;

        [Header("임시 디버그 히트박스 시각화 (추후 아트 추가 시 체크 해제 가능)")]
        [Tooltip("체크하면 우클릭 공격 순간 Game 뷰에 임시 히트박스 사각형이 표시됩니다")]
        [SerializeField] private bool showDebugHitbox = true;

        [Tooltip("1타 공격 시 Game 뷰에 표시할 히트박스 색상")]
        [SerializeField] private Color attack1DebugColor = new Color(1f, 0.55f, 0.1f, 0.45f);

        [Tooltip("2타 공격 시 Game 뷰에 표시할 히트박스 색상")]
        [SerializeField] private Color attack2DebugColor = new Color(0.2f, 0.75f, 1f, 0.45f);

        public float Attack1Damage => attack1Damage;
        public float Attack2Damage => attack2Damage;
        public float AttackCooldown => attackCooldown;
        public float ComboResetWindow => comboResetWindow;
        public float HitboxActiveDuration => hitboxActiveDuration;

        public Vector2 HitboxOffset => hitboxOffset;
        public Vector2 HitboxSize => hitboxSize;
        public LayerMask EnemyLayers => enemyLayers;

        public float GroundAttackMoveSpeedMultiplier => groundAttackMoveSpeedMultiplier;

        public bool ShowDebugHitbox => showDebugHitbox;
        public Color Attack1DebugColor => attack1DebugColor;
        public Color Attack2DebugColor => attack2DebugColor;
    }
}
