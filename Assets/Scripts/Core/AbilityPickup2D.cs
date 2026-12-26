using UnityEngine;
using MySecondTry.Combat;
using MySecondTry.Player;

namespace MySecondTry.Core
{
    public enum PickupRewardType
    {
        StepDash,
        ArrowDoubleJump,
        AutoRecall,
        ChargeShot,
        ShoulderBash,
        MaxArrowUpgrade
    }

    [RequireComponent(typeof(Collider2D))]
    public class AbilityPickup2D : MonoBehaviour, IInteractable
    {
        [Header("Interaction Mode")]
        [Tooltip("체크하면 아이템 근처에서 Z 키를 눌러야 획득합니다 (해제하면 몸이 닿기만 해도 즉시 획득)")]
        [SerializeField] private bool requireInteractKey = true;

        [Tooltip("가까이 다가갔을 때 띄울 [Z] 안내 아이콘 오브젝트 (선택 사항)")]
        [SerializeField] private GameObject interactPromptObject;

        [Header("Pickup Reward Settings")]
        [Tooltip("플레이어가 이 아이템을 획득했을 때 해금하거나 강화할 항목 선택")]
        [SerializeField] private PickupRewardType rewardType = PickupRewardType.StepDash;

        [Tooltip("MaxArrowUpgrade 선택 시 늘어나는 최대 화살 개수 (기본 +1)")]
        [Min(1)]
        [SerializeField] private int maxArrowBonus = 1;

        [Tooltip("획득 시 현재 화살도 늘어난 만큼 즉시 채워줄지 여부")]
        [SerializeField] private bool refillOnUpgrade = true;

        private bool collected;
        private bool isFocused;
        private bool managedByInteractor;
        private PlayerMotor2D playerInRange;
        private PlayerInputReader fallbackInputReader;

        public bool CanInteract => !collected && requireInteractKey;
        public Transform InteractTransform => transform;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            UpdatePromptVisual();
        }

        private void OnDisable()
        {
            UnsubscribeFallbackInput();
        }

        public void OnInteract(GameObject interactor)
        {
            if (collected || interactor == null)
            {
                return;
            }

            PlayerMotor2D player = interactor.GetComponentInParent<PlayerMotor2D>();
            if (player != null)
            {
                CollectFor(player);
            }
        }

        public void SetInteractFocused(bool focused)
        {
            managedByInteractor = true;
            isFocused = focused;
            UpdatePromptVisual();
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

            if (!requireInteractKey)
            {
                CollectFor(player);
                return;
            }

            playerInRange = player;
            isFocused = true;

            if (player.GetComponent<PlayerInteractor2D>() == null)
            {
                managedByInteractor = false;
                SubscribeFallbackInput(player.GetComponent<PlayerInputReader>());
            }

            UpdatePromptVisual();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            PlayerMotor2D player = other.GetComponentInParent<PlayerMotor2D>();
            if (player != null && player == playerInRange)
            {
                playerInRange = null;
                isFocused = false;
                UnsubscribeFallbackInput();
                UpdatePromptVisual();
            }
        }

        private void CollectFor(PlayerMotor2D player)
        {
            if (collected || player == null)
            {
                return;
            }

            switch (rewardType)
            {
                case PickupRewardType.StepDash:
                    if (!TryUnlock(player, PlayerAbilityType.StepDash)) return;
                    break;

                case PickupRewardType.ArrowDoubleJump:
                    if (!TryUnlock(player, PlayerAbilityType.ArrowDoubleJump)) return;
                    break;

                case PickupRewardType.AutoRecall:
                    if (!TryUnlock(player, PlayerAbilityType.AutoRecall)) return;
                    break;

                case PickupRewardType.ChargeShot:
                    if (!TryUnlock(player, PlayerAbilityType.ChargeShot)) return;
                    break;

                case PickupRewardType.ShoulderBash:
                    if (!TryUnlock(player, PlayerAbilityType.ShoulderBash)) return;
                    break;

                case PickupRewardType.MaxArrowUpgrade:
                    ArrowInventory inventory = player.GetComponent<ArrowInventory>();
                    if (inventory == null) return;
                    inventory.IncreaseMaxArrows(maxArrowBonus, refillOnUpgrade);
                    break;
            }

            collected = true;
            UnsubscribeFallbackInput();
            if (interactPromptObject != null)
            {
                interactPromptObject.SetActive(false);
            }

            Destroy(gameObject);
        }

        private void UpdatePromptVisual()
        {
            if (interactPromptObject != null)
            {
                bool show = !collected && requireInteractKey && isFocused;
                if (interactPromptObject.activeSelf != show)
                {
                    interactPromptObject.SetActive(show);
                }
            }
        }

        private void SubscribeFallbackInput(PlayerInputReader reader)
        {
            if (reader == null || fallbackInputReader == reader)
            {
                return;
            }

            UnsubscribeFallbackInput();
            fallbackInputReader = reader;
            fallbackInputReader.OnInteractPressed += HandleFallbackInteractPressed;
        }

        private void UnsubscribeFallbackInput()
        {
            if (fallbackInputReader != null)
            {
                fallbackInputReader.OnInteractPressed -= HandleFallbackInteractPressed;
                fallbackInputReader = null;
            }
        }

        private void HandleFallbackInteractPressed()
        {
            if (!managedByInteractor && playerInRange != null)
            {
                CollectFor(playerInRange);
            }
        }

        private bool TryUnlock(PlayerMotor2D player, PlayerAbilityType abilityType)
        {
            PlayerAbilityUnlocks unlocks = player.GetComponent<PlayerAbilityUnlocks>();
            if (unlocks == null)
            {
                return false;
            }

            unlocks.UnlockAbility(abilityType);
            return true;
        }
    }
}
