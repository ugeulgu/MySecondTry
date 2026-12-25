using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MySecondTry.Combat;
using MySecondTry.Player;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MySecondTry.UI
{
    public class PlayerHealthHUD : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("체력 변경을 알려줄 플레이어의 HealthComponent")]
        [SerializeField] private HealthComponent playerHealth;

        [Tooltip("앞쪽 붉은색 메인 체력 게이지 (Image Type = Filled, Horizontal 권장)")]
        [SerializeField] private Image redFillImage;

        [Tooltip("뒤쪽 흰색 지연 체력 게이지 (피해가 멈춘 뒤 2초 후 뒤따라 닳는 바)")]
        [SerializeField] private Image whiteDelayedFillImage;

        [Tooltip("게이지바 배경/테두리 이미지 (선택 사항 - 20% 미만일 때 함께 핑크빛을 띔)")]
        [SerializeField] private Image backgroundImage;

        [Tooltip("도트 숫자 미사용 시 대체 표시할 TextMeshPro (도트 숫자가 채워지면 자동으로 숨겨지며, 위치 기준으로도 사용됨)")]
        [SerializeField] private TMP_Text healthNumberText;

        [Header("Pixel Digit Sprites (0 ~ 9)")]
        [Tooltip("0부터 9까지 순서대로 10장의 도트 숫자 스프라이트 (컴포넌트 우클릭 -> Auto-Fill PixelDigits (0~9)로 1클릭 자동 채우기!)")]
        [SerializeField] private Sprite[] digitSprites;

        [Tooltip("도트 숫자가 표시될 부모 RectTransform (비워두면 기존 Health Number Text 위치에 자동 배치)")]
        [SerializeField] private RectTransform pixelDigitAnchor;

        [Tooltip("도트 숫자 한 글자의 UI 크기 (가로, 세로 픽셀)")]
        [SerializeField] private Vector2 digitSize = new Vector2(18f, 26f);

        [Tooltip("도트 숫자 사이의 간격(UI 픽셀)")]
        [SerializeField] private float digitSpacing = 2f;

        [Tooltip("도트 숫자 묶음의 미세 위치 오프셋(UI 픽셀)")]
        [SerializeField] private Vector2 digitOffset = Vector2.zero;

        [Tooltip("평소 도트 숫자 색상")]
        [SerializeField] private Color normalDigitColor = Color.white;

        [Tooltip("체력 20% 미만일 때 도트 숫자 색상")]
        [SerializeField] private Color lowHealthDigitColor = new Color(1f, 0.72f, 0.88f, 1f);

        [Header("Display & Delayed Bar Settings")]
        [Tooltip("TMP 텍스트 대체 표시 형식 ({0} = 현재 체력)")]
        [SerializeField] private string numberFormat = "{0:0}";

        [Tooltip("마지막 피해 이후 흰색 게이지가 닳기 시작할 때까지 기다리는 시간(초) (기본 2초)")]
        [Min(0f)]
        [SerializeField] private float whiteDrainDelay = 2.0f;

        [Tooltip("2초 대기 후 흰색 게이지가 붉은색 게이지를 따라 줄어드는 속도")]
        [Min(0.05f)]
        [SerializeField] private float whiteDrainSpeed = 0.65f;

        [Header("Low Health Warning Colors (< 20%)")]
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

        private readonly List<Image> digitPool = new List<Image>();
        private RectTransform digitContainer;

        private float targetFill = 1f;
        private float whiteFill = 1f;
        private float whiteDrainDelayTimer;

        private bool UsePixelDigits => digitSprites != null && digitSprites.Length >= 10;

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

            if (UsePixelDigits)
            {
                EnsureDigitContainer();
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
            bool isLowHealth = ratio < lowHealthThreshold;
            int displayValue = Mathf.Max(0, Mathf.CeilToInt(current));

            if (UsePixelDigits)
            {
                if (healthNumberText != null)
                {
                    healthNumberText.enabled = false;
                }

                RenderPixelDigits(displayValue, isLowHealth ? lowHealthDigitColor : normalDigitColor);
            }
            else if (healthNumberText != null)
            {
                healthNumberText.enabled = true;
                healthNumberText.text = string.Format(numberFormat, displayValue, max);
            }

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

        private void EnsureDigitContainer()
        {
            if (digitContainer != null)
            {
                return;
            }

            Transform parentTarget = pixelDigitAnchor != null
                ? pixelDigitAnchor
                : (healthNumberText != null ? healthNumberText.transform.parent : transform);

            GameObject containerObj = new GameObject("HealthPixelDigits", typeof(RectTransform));
            digitContainer = containerObj.GetComponent<RectTransform>();
            digitContainer.SetParent(parentTarget, false);

            if (pixelDigitAnchor != null)
            {
                digitContainer.anchorMin = new Vector2(0.5f, 0.5f);
                digitContainer.anchorMax = new Vector2(0.5f, 0.5f);
                digitContainer.anchoredPosition = digitOffset;
            }
            else if (healthNumberText != null)
            {
                RectTransform textRect = healthNumberText.rectTransform;
                digitContainer.anchorMin = textRect.anchorMin;
                digitContainer.anchorMax = textRect.anchorMax;
                digitContainer.pivot = textRect.pivot;
                digitContainer.anchoredPosition = textRect.anchoredPosition + digitOffset;
            }
            else
            {
                digitContainer.anchorMin = new Vector2(0.5f, 0.5f);
                digitContainer.anchorMax = new Vector2(0.5f, 0.5f);
                digitContainer.anchoredPosition = digitOffset;
            }
        }

        private void RenderPixelDigits(int value, Color tintColor)
        {
            EnsureDigitContainer();

            string text = value.ToString();
            int needed = text.Length;

            while (digitPool.Count < needed)
            {
                GameObject digitObj = new GameObject($"Digit_{digitPool.Count}", typeof(RectTransform), typeof(Image));
                RectTransform rect = digitObj.GetComponent<RectTransform>();
                rect.SetParent(digitContainer, false);
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.pivot = new Vector2(0.5f, 0.5f);

                Image img = digitObj.GetComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                digitPool.Add(img);
            }

            float step = digitSize.x + digitSpacing;
            float totalWidth = (needed - 1) * step;
            float startX = -totalWidth * 0.5f;

            for (int i = 0; i < digitPool.Count; i++)
            {
                Image img = digitPool[i];
                if (i >= needed)
                {
                    img.enabled = false;
                    continue;
                }

                int digit = text[i] - '0';
                Sprite sprite = (digit >= 0 && digit < digitSprites.Length) ? digitSprites[digit] : null;
                img.sprite = sprite;
                img.color = tintColor;
                img.enabled = sprite != null;

                RectTransform rect = img.rectTransform;
                rect.sizeDelta = digitSize;
                rect.anchoredPosition = new Vector2(startX + i * step, 0f);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Auto-Fill PixelDigits (0~9)")]
        private void AutoFillPixelDigits()
        {
            string[] guids = AssetDatabase.FindAssets("PixelDigits", new[] { "Assets/Art/Sprites" });
            if (guids.Length == 0)
            {
                Debug.LogWarning("[PlayerHealthHUD] Assets/Art/Sprites 폴더에서 PixelDigits 파일을 찾지 못했습니다.", this);
                return;
            }

            string path = AssetDatabase.GUIDToAssetPath(guids[0]);
            UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            Sprite[] ordered = new Sprite[10];
            int filledCount = 0;

            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is Sprite sprite)
                {
                    for (int digit = 0; digit <= 9; digit++)
                    {
                        if (sprite.name.EndsWith($"_{digit}") || sprite.name == digit.ToString())
                        {
                            ordered[digit] = sprite;
                            filledCount++;
                            break;
                        }
                    }
                }
            }

            if (filledCount < 10)
            {
                Debug.LogWarning($"[PlayerHealthHUD] PixelDigits에서 0~9 스프라이트를 {filledCount}개만 찾았습니다.", this);
                return;
            }

            digitSprites = ordered;
            EditorUtility.SetDirty(this);
            Debug.Log($"[PlayerHealthHUD] PixelDigits (0~9) 10장을 자동으로 채웠습니다! ({path})", this);
        }
#endif
    }
}
