using UnityEngine;
using MySecondTry.Combat;
using MySecondTry.Player;

namespace MySecondTry.Core
{
    public enum PickupRewardType
    {
        StepDash,
        ArrowDoubleJump,
        MaxArrowUpgrade
    }

    [RequireComponent(typeof(Collider2D))]
    public class AbilityPickup2D : MonoBehaviour
    {
        [Header("획득 보상 설정")]
        [Tooltip("플레이어가 이 아이템에 닿았을 때 해금하거나 강화할 항목 선택")]
        [SerializeField] private PickupRewardType rewardType = PickupRewardType.StepDash;

        [Tooltip("MaxArrowUpgrade 선택 시 늘어나는 최대 화살 개수 (기본 +1)")]
        [Min(1)]
        [SerializeField] private int maxArrowBonus = 1;

        [Tooltip("획득 시 현재 화살도 늘어난 만큼 즉시 채워줄지 여부")]
        [SerializeField] private bool refillOnUpgrade = true;

        private bool collected;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || other == null)
            {
                return;
            }

            PlayerMotor2D player = other.GetComponentInParent<PlayerMotor2D>();
            if (player == null)
            {
                return;
            }

            switch (rewardType)
            {
                case PickupRewardType.StepDash:
                    PlayerAbilityUnlocks stepUnlocks = player.GetComponent<PlayerAbilityUnlocks>();
                    if (stepUnlocks == null) return;
                    stepUnlocks.UnlockAbility(PlayerAbilityType.StepDash);
                    break;

                case PickupRewardType.ArrowDoubleJump:
                    PlayerAbilityUnlocks jumpUnlocks = player.GetComponent<PlayerAbilityUnlocks>();
                    if (jumpUnlocks == null) return;
                    jumpUnlocks.UnlockAbility(PlayerAbilityType.ArrowDoubleJump);
                    break;

                case PickupRewardType.MaxArrowUpgrade:
                    ArrowInventory inventory = player.GetComponent<ArrowInventory>();
                    if (inventory == null) return;
                    inventory.IncreaseMaxArrows(maxArrowBonus, refillOnUpgrade);
                    break;
            }

            collected = true;
            Destroy(gameObject);
        }
    }
}
