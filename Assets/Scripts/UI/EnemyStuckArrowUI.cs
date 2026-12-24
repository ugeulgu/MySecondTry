using TMPro;
using UnityEngine;
using MySecondTry.Combat;

namespace MySecondTry.UI
{
    public class EnemyStuckArrowUI : MonoBehaviour
    {
        [Header("연결 설정")]
        [Tooltip("박힌 화살 수를 알려줄 적의 EmbeddedArrowTracker (비워두면 부모 오브젝트에서 자동 검색)")]
        [SerializeField] private EmbeddedArrowTracker arrowTracker;

        [Tooltip("박힌 화살 수를 표시할 TextMeshPro(TMP_Text) 컴포넌트")]
        [SerializeField] private TMP_Text countText;

        [Header("표시 설정")]
        [Tooltip("화면에 표시할 글자 형식 ({0} = 박힌 화살 수)")]
        [SerializeField] private string displayFormat = "{0}";

        [Tooltip("박힌 화살이 0발일 때 UI 텍스트를 자동으로 숨길지 여부")]
        [SerializeField] private bool hideWhenZero = true;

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

        private void UpdateDisplay(int stuckCount)
        {
            if (countText == null)
            {
                return;
            }

            bool shouldShow = !hideWhenZero || stuckCount > 0;
            countText.enabled = shouldShow;

            if (shouldShow)
            {
                countText.text = string.Format(displayFormat, stuckCount);
            }
        }
    }
}
