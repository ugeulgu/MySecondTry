using TMPro;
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

        [Header("Item Name Label (Shown on Focus)")]
        [Tooltip("상호작용 가능 범위(흰 동그라미 표시)에 들어왔을 때 위에 띄울 게임 내 아이템 이름 (비워두면 표시 안 함)")]
        [TextArea(1, 3)]
        [SerializeField] private string itemDisplayName = "";

        [Tooltip("아이템 이름에 사용할 TMP 폰트 에셋 (예: Galmuri11 SDF)")]
        [SerializeField] private TMP_FontAsset customFont;

        [Tooltip("아이템 이름 글자 크기")]
        [Min(6f)]
        [SerializeField] private float labelFontSize = 18f;

        [Tooltip("아이템 중심 기준 이름 텍스트가 뜰 위치 오프셋 (월드 좌표, 흰 동그라미 1.05보다 살짝 위 추천)")]
        [SerializeField] private Vector2 labelOffset = new Vector2(0f, 1.48f);

        [Tooltip("월드 스페이스 캔버스 크기 배율")]
        [Min(0.001f)]
        [SerializeField] private float labelWorldScale = 0.01f;

        [Tooltip("아이템 이름 텍스트 색상")]
        [SerializeField] private Color labelColor = new Color(1f, 0.96f, 0.78f, 1f);

        [Tooltip("아이템 이름 렌더링 순서")]
        [SerializeField] private int labelSortingOrder = 50;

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
        private Canvas labelCanvas;
        private TMP_Text labelText;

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
            bool show = !collected && requireInteractKey && isFocused;

            if (interactPromptObject != null && interactPromptObject.activeSelf != show)
            {
                interactPromptObject.SetActive(show);
            }

            bool showLabel = show && !string.IsNullOrWhiteSpace(itemDisplayName);
            if (showLabel)
            {
                EnsureLabelVisual();
                if (labelCanvas != null && !labelCanvas.gameObject.activeSelf)
                {
                    labelCanvas.gameObject.SetActive(true);
                }
            }
            else if (labelCanvas != null && labelCanvas.gameObject.activeSelf)
            {
                labelCanvas.gameObject.SetActive(false);
            }
        }

        private void EnsureLabelVisual()
        {
            if (labelCanvas == null)
            {
                Transform existing = transform.Find("ItemNameCanvas");
                if (existing != null)
                {
                    labelCanvas = existing.GetComponent<Canvas>();
                    labelText = existing.GetComponentInChildren<TMP_Text>();
                }
            }

            if (labelCanvas == null)
            {
                GameObject canvasObj = new GameObject("ItemNameCanvas", typeof(RectTransform), typeof(Canvas));
                canvasObj.transform.SetParent(transform, false);
                labelCanvas = canvasObj.GetComponent<Canvas>();
                labelCanvas.renderMode = RenderMode.WorldSpace;

                GameObject textObj = new GameObject("ItemNameText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textObj.transform.SetParent(canvasObj.transform, false);
                labelText = textObj.GetComponent<TextMeshProUGUI>();
                labelText.raycastTarget = false;
            }

            labelCanvas.sortingOrder = labelSortingOrder;

            RectTransform canvasRect = labelCanvas.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(340f, 60f);

            Vector3 parentScale = transform.lossyScale;
            float invX = Mathf.Abs(parentScale.x) > 0.0001f ? 1f / parentScale.x : 1f;
            float invY = Mathf.Abs(parentScale.y) > 0.0001f ? 1f / parentScale.y : 1f;
            canvasRect.localScale = new Vector3(labelWorldScale * invX, labelWorldScale * invY, 1f);
            canvasRect.localPosition = new Vector3(labelOffset.x * invX, labelOffset.y * invY, 0f);

            if (labelText != null)
            {
                RectTransform textRect = labelText.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                if (customFont != null)
                {
                    labelText.font = customFont;
                }

                labelText.text = itemDisplayName;
                labelText.fontSize = labelFontSize;
                labelText.color = labelColor;
                labelText.alignment = TextAlignmentOptions.Center;
                labelText.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private void OnValidate()
        {
            if (labelCanvas != null)
            {
                EnsureLabelVisual();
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
