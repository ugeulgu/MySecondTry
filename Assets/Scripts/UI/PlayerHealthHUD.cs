using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MySecondTry.Combat;
using MySecondTry.Player;

namespace MySecondTry.UI
{
    public class PlayerHealthHUD : MonoBehaviour
    {
        [Header("연결 설정")]
        [Tooltip("체력 변경을 알려줄 플레이어의 HealthComponent")]
        [SerializeField] private HealthComponent playerHealth;

        [Tooltip("앞쪽 붉은색 메인 체력 게이지 (Image Type = Filled, Horizontal 권장)")]
        [SerializeField] private Image redFillImage;

        [Tooltip("뒤쪽 흰색 지연 체력 게이지 (피해가 멈춘 뒤 2초 후 뒤따라 닳는 바)")]
        [SerializeField] private Image whiteDelayedFillImage;

        [Tooltip("게이지바 배경/테두리 이미지 (선택 사항 - 20% 미만일 때 함께 핑크빛을 띔)")]
        [SerializeField] private Image backgroundImage;

        [Tooltip("체력 숫자를 표시할 TextMeshPro(TMP_Text) (예: 100 / 100)")]
        [SerializeField] private TMP_Text healthNumberText;

        [Header("표시 형식 & 지연 게이지 설정")]
        [Tooltip("숫자 표시 형식 ({0} = 현재 체력, {1} = 최대 체력)")]
        [SerializeField] private string numberFormat = "{0:0} / {1:0}";

        [Tooltip("마지막 피해 이후 흰색 게이지가 닳기 시작할 때까지 기다리는 시간(초) (기본 2초)")]
        [Min(0f)]
        [SerializeField] private float whiteDrainDelay = 2.0f;

        [Tooltip("2초 대기 후 흰색 게이지가 붉은색 게이지를 따라 줄어드는 속도")]
        [Min(0.05f)]
        [SerializeField] private float whiteDrainSpeed = 0.65f;

        [Header("20% 미만 핑크빛 경고 색상 설정")]
        [Tooltip("체력이 최대 체력의 이 비율 미만으로 떨어지면 게이지바 전체가 핑크빛으로 변합니다 (0.2 = 20%)")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float lowHealthThreshold = 0.2f;

        [Tooltip("평소 메인 체력바 색상 (붉은색)")]
        [SerializeField] private Color normalRedColor = new Color(0.88f, 0.16f, 0.16f, 1f);

        [Tooltip("평소 지연 체력바 색상 (흰색)")]
        [SerializeField] private Color normalWhiteColor = Color.white;

        [Tooltip("평소 게이지바 배경 색상")]
        [SerializeField] private Color normalBackgroundColor = new Color(0.15f, 0.15f, 0.15f, 0.85f);

        [Tooltip("체력 20% 미만일 때 메인 체력바 핑크 색상")]
        [SerializeField] private Color lowHealthPinkMainColor = new Color(1f, 0.35f, 0.72f, 1f);

        [Tooltip("체력 20% 미만일 때 지연 체력바 연핑크 색상")]
        [SerializeField] private Color lowHealthPinkDelayedColor = new Color(1f, 0.75f, 0.9f, 1f);

        [Tooltip("체력 20% 미만일 때 게이지바 배경 핑크 틴트 색상")]
        [SerializeField] private Color lowHealthPinkBackgroundColor = new Color(0.45f, 0.12f, 0.3f, 0.9f);

        private float targetFill = 1f;
        private float whiteFill = 1f;
        private float whiteDrainDelayTimer;

        private void Awake()
        {
            if (playerHealth == null)
            {
                PlayerMotor2D player = FindFirstObjectByType<PlayerMotor2D>();
                if (player != null)
                {
                    playerHealth = player.GetComponent<HealthComponent>();
                }
            }
        }

        private void OnEnable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged += HandleHealthChanged;
                InitializeDisplay(playerHealth.CurrentHealth, playerHealth.MaxHealth);
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.OnHealthChanged -= HandleHealthChanged;
            }
        }

        private void Update()
        {
            if (whiteDelayedFillImage == null)
            {
                return;
            }

            if (whiteFill > targetFill)
            {
                if (whiteDrainDelayTimer > 0f)
                {
                    whiteDrainDelayTimer -= Time.deltaTime;
                }
                else
                {
                    whiteFill = Mathf.MoveTowards(whiteFill, targetFill, whiteDrainSpeed * Time.deltaTime);
                    whiteDelayedFillImage.fillAmount = whiteFill;
                }
            }
        }

        private void InitializeDisplay(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            targetFill = ratio;
            whiteFill = ratio;
            whiteDrainDelayTimer = 0f;

            if (redFillImage != null) redFillImage.fillAmount = targetFill;
            if (whiteDelayedFillImage != null) whiteDelayedFillImage.fillAmount = whiteFill;

            UpdateTextAndColors(current, max, ratio);
        }

        private void HandleHealthChanged(float current, float max)
        {
            float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
            bool tookDamage = ratio < targetFill;
            targetFill = ratio;

            if (redFillImage != null)
            {
                redFillImage.fillAmount = targetFill;
            }

            if (tookDamage)
            {
                whiteDrainDelayTimer = whiteDrainDelay;
            }
            else
            {
                whiteFill = targetFill;
                if (whiteDelayedFillImage != null)
                {
                    whiteDelayedFillImage.fillAmount = whiteFill;
                }
            }

            UpdateTextAndColors(current, max, ratio);
        }

        private void UpdateTextAndColors(float current, float max, float ratio)
        {
            if (healthNumberText != null)
            {
                healthNumberText.text = string.Format(numberFormat, current, max);
            }

            bool isLowHealth = ratio < lowHealthThreshold;

            if (redFillImage != null)
            {
                redFillImage.color = isLowHealth ? lowHealthPinkMainColor : normalRedColor;
            }

            if (whiteDelayedFillImage != null)
            {
                whiteDelayedFillImage.color = isLowHealth ? lowHealthPinkDelayedColor : normalWhiteColor;
            }

            if (backgroundImage != null)
            {
                backgroundImage.color = isLowHealth ? lowHealthPinkBackgroundColor : normalBackgroundColor;
            }
        }
    }
}
