using System.Collections.Generic;
using TMPro;
using UnityEngine;
using MySecondTry.Combat;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MySecondTry.UI
{
    public class EnemyStuckArrowUI : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("박힌 화살 수를 알려줄 적의 EmbeddedArrowTracker (비워두면 부모에서 자동 검색)")]
        [SerializeField] private EmbeddedArrowTracker arrowTracker;

        [Tooltip("도트 숫자 스프라이트를 사용하지 않을 때 대신 표시할 TextMeshPro (선택 사항)")]
        [SerializeField] private TMP_Text countText;

        [Header("Pixel Digit Sprites (0 ~ 9)")]
        [Tooltip("0부터 9까지 순서대로 10장의 도트 숫자 스프라이트 (컴포넌트 우클릭 -> Auto-Fill PixelDigits (0~9)로 1클릭 자동 채우기 가능!)")]
        [SerializeField] private Sprite[] digitSprites;

        [Tooltip("적 중심 기준 도트 숫자가 뜰 위치 오프셋 (이 스크립트가 적 본체에 붙었을 때 사용)")]
        [SerializeField] private Vector2 worldOffset = new Vector2(0f, 1.35f);

        [Tooltip("두 자리 이상일 때 숫자 사이의 가로 간격")]
        [Min(0.05f)]
        [SerializeField] private float digitSpacing = 0.38f;

        [Tooltip("도트 숫자 스프라이트의 크기 배율")]
        [Min(0.1f)]
        [SerializeField] private float digitScale = 1.0f;

        [Tooltip("도트 숫자 색상 틴트 (흰색이면 원본 도트 색상 그대로 표시)")]
        [SerializeField] private Color digitColor = Color.white;

        [Tooltip("도트 숫자 렌더링 순서 (숫자가 클수록 앞에 보임)")]
        [SerializeField] private int digitSortingOrder = 20;

        [Header("Display Settings")]
        [Tooltip("TMP 텍스트 사용 시 표시 형식 ({0} = 박힌 화살 수)")]
        [SerializeField] private string displayFormat = "{0}";

        [Tooltip("박힌 화살이 0발일 때 숫자를 자동으로 숨길지 여부")]
        [SerializeField] private bool hideWhenZero = true;

        private readonly List<SpriteRenderer> digitPool = new List<SpriteRenderer>();
        private Transform digitContainer;
        private int lastCount;

        private bool UsePixelDigits => digitSprites != null && digitSprites.Length >= 10;

        private void Awake()
        {
            if (arrowTracker == null)
            {
                arrowTracker = GetComponentInParent<EmbeddedArrowTracker>();
            }

            if (countText == null)
            {
                countText = GetComponentInChildren<TMP_Text>();
            }

            if (UsePixelDigits)
            {
                digitContainer = new GameObject("PixelDigitContainer").transform;
                digitContainer.SetParent(arrowTracker != null ? arrowTracker.transform : transform, false);
                digitContainer.localPosition = new Vector3(worldOffset.x, worldOffset.y, 0f);
            }
        }

        private void OnEnable()
        {
            if (arrowTracker != null)
            {
                arrowTracker.OnStuckCountChanged += UpdateDisplay;
                UpdateDisplay(arrowTracker.StuckArrowCount);
            }
        }

        private void OnDisable()
        {
            if (arrowTracker != null)
            {
                arrowTracker.OnStuckCountChanged -= UpdateDisplay;
            }
        }

        private void LateUpdate()
        {
            if (digitContainer == null || digitContainer.parent == null)
            {
                return;
            }

            // 적이 좌우 반전되어도 숫자는 뒤집히지 않도록 자동 보정
            float parentSignX = digitContainer.parent.lossyScale.x < 0f ? -1f : 1f;
            Vector3 scale = digitContainer.localScale;
            if (Mathf.Sign(scale.x) != parentSignX)
            {
                scale.x = Mathf.Abs(scale.x) * parentSignX;
                digitContainer.localScale = scale;
            }
        }

        private void UpdateDisplay(int stuckCount)
        {
            lastCount = stuckCount;
            bool shouldShow = !hideWhenZero || stuckCount > 0;

            if (UsePixelDigits)
            {
                if (countText != null)
                {
                    countText.enabled = false;
                }

                RenderPixelDigits(stuckCount, shouldShow);
                return;
            }

            if (countText == null)
            {
                return;
            }

            countText.enabled = shouldShow;
            if (shouldShow)
            {
                countText.text = string.Format(displayFormat, stuckCount);
            }
        }

        private void RenderPixelDigits(int value, bool visible)
        {
            if (digitContainer == null)
            {
                return;
            }

            if (!visible)
            {
                for (int i = 0; i < digitPool.Count; i++)
                {
                    digitPool[i].enabled = false;
                }
                return;
            }

            string text = Mathf.Max(0, value).ToString();
            EnsureDigitPoolSize(text.Length);

            float totalWidth = (text.Length - 1) * digitSpacing;
            float startX = -totalWidth * 0.5f;

            for (int i = 0; i < digitPool.Count; i++)
            {
                if (i >= text.Length)
                {
                    digitPool[i].enabled = false;
                    continue;
                }

                int digit = text[i] - '0';
                Sprite sprite = (digit >= 0 && digit < digitSprites.Length) ? digitSprites[digit] : null;

                SpriteRenderer sr = digitPool[i];
                sr.sprite = sprite;
                sr.color = digitColor;
                sr.sortingOrder = digitSortingOrder;
                sr.transform.localPosition = new Vector3(startX + i * digitSpacing, 0f, 0f);
                sr.transform.localScale = new Vector3(digitScale, digitScale, 1f);
                sr.enabled = sprite != null;
            }
        }

        private void EnsureDigitPoolSize(int requiredCount)
        {
            while (digitPool.Count < requiredCount)
            {
                GameObject obj = new GameObject($"Digit_{digitPool.Count}");
                obj.transform.SetParent(digitContainer, false);
                SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
                sr.enabled = false;
                digitPool.Add(sr);
            }
        }

#if UNITY_EDITOR
        [ContextMenu("Auto-Fill PixelDigits (0~9)")]
        private void AutoFillPixelDigits()
        {
            const string path = "Assets/Art/Sprites/PixelDigits.ase";
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            Sprite[] ordered = new Sprite[10];
            int matchedCount = 0;

            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is Sprite s && s.name.StartsWith("Frame_"))
                {
                    if (int.TryParse(s.name.Substring("Frame_".Length), out int index) && index >= 0 && index < 10)
                    {
                        ordered[index] = s;
                        matchedCount++;
                    }
                }
            }

            if (matchedCount < 10)
            {
                Debug.LogWarning($"[EnemyStuckArrowUI] '{path}'에서 Frame_0 ~ Frame_9를 모두 찾지 못했습니다 (발견: {matchedCount}개).", this);
                return;
            }

            digitSprites = ordered;
            EditorUtility.SetDirty(this);
            Debug.Log("[EnemyStuckArrowUI] PixelDigits Frame_0 ~ Frame_9 순서대로 자동 연결 완료!", this);
        }
#endif
    }
}
