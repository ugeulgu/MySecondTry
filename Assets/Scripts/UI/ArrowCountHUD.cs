using TMPro;
using UnityEngine;
using MySecondTry.Combat;

namespace MySecondTry.UI
{
    public class ArrowCountHUD : MonoBehaviour
    {
        [Header("연결 설정")]
        [Tooltip("남은 화살 개수를 알려줄 플레이어의 ArrowInventory 컴포넌트")]
        [SerializeField] private ArrowInventory arrowInventory;

        [Tooltip("화살 개수를 글자로 표시할 TextMeshPro(TMP_Text) 컴포넌트")]
        [SerializeField] private TMP_Text arrowCountText;

        [Header("표시 형식")]
        [Tooltip("화면에 표시할 글자 형식 ({0} = 현재 화살 수, {1} = 최대 화살 수)")]
        [SerializeField] private string displayFormat = "Arrows: {0} / {1}";

        [Tooltip("화살이 1발 이상일 때 글자 색상")]
        [SerializeField] private Color normalColor = Color.white;

        [Tooltip("화살이 0발일 때 글자 색상")]
        [SerializeField] private Color emptyColor = new Color(1f, 0.35f, 0.35f, 1f);

        private void Awake()
        {
            if (arrowInventory == null)
            {
                arrowInventory = FindFirstObjectByType<ArrowInventory>();
            }
        }

        private void OnEnable()
        {
            if (arrowInventory != null)
            {
                arrowInventory.OnArrowCountChanged += UpdateDisplay;
                UpdateDisplay(arrowInventory.CurrentArrows, arrowInventory.MaxArrows);
            }
        }

        private void OnDisable()
        {
            if (arrowInventory != null)
            {
                arrowInventory.OnArrowCountChanged -= UpdateDisplay;
            }
        }

        private void UpdateDisplay(int current, int max)
        {
            if (arrowCountText == null)
            {
                return;
            }

            arrowCountText.text = string.Format(displayFormat, current, max);
            arrowCountText.color = current > 0 ? normalColor : emptyColor;
        }
    }
}
