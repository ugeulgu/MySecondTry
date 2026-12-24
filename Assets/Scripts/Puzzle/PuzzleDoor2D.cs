using System;
using UnityEngine;

namespace MySecondTry.Puzzle
{
    public class PuzzleDoor2D : MonoBehaviour
    {
        [Header("연동할 화살 버튼 목록")]
        [Tooltip("이 문을 열기 위해 켜져야 하는 화살 버튼들 (1개~10개까지 자유롭게 추가 가능)")]
        [SerializeField] private ArrowTargetSwitch[] requiredSwitches;

        [Header("셀레스트 스타일 슬라이드 연출")]
        [Tooltip("문이 열릴 때 이동할 방향과 거리 (예: Y=3.5면 위로, X=3.5면 오른쪽으로 슬라이드)")]
        [SerializeField] private Vector2 openOffset = new Vector2(0f, 3.5f);

        [Tooltip("모든 버튼이 켜진 직후 문이 떨리며 열리기 전 대기하는 시간(초)")]
        [Min(0f)]
        [SerializeField] private float openAnticipationDelay = 0.16f;

        [Tooltip("문이 열리기 직전 떨리는 강도 (0이면 떨림 없음)")]
        [Min(0f)]
        [SerializeField] private float anticipationShakeAmount = 0.06f;

        [Tooltip("문이 끝까지 슬라이드되는 데 걸리는 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float slideDuration = 0.65f;

        [Tooltip("슬라이드 속도 곡선 (기본: 부드럽게 시작하고 부드럽게 멈춤)")]
        [SerializeField] private AnimationCurve slideCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Tooltip("체크하면 문이 한 번 열린 뒤 버튼이 꺼져도 문이 다시 닫히지 않습니다")]
        [SerializeField] private bool stayOpenOnceUnlocked = true;

        private Vector3 closedPosition;
        private Vector3 openPosition;
        private bool isUnlocked;
        private bool targetOpen;
        private float anticipationTimer;
        private float slideProgress;

        public bool IsOpen => isUnlocked || slideProgress >= 0.99f;
        public event Action OnDoorOpened;

        private void Awake()
        {
            closedPosition = transform.position;
            openPosition = closedPosition + new Vector3(openOffset.x, openOffset.y, 0f);
        }

        private void OnEnable()
        {
            if (requiredSwitches == null)
            {
                return;
            }

            for (int i = 0; i < requiredSwitches.Length; i++)
            {
                if (requiredSwitches[i] != null)
                {
                    requiredSwitches[i].OnStateChanged += HandleSwitchStateChanged;
                }
            }
        }

        private void OnDisable()
        {
            if (requiredSwitches == null)
            {
                return;
            }

            for (int i = 0; i < requiredSwitches.Length; i++)
            {
                if (requiredSwitches[i] != null)
                {
                    requiredSwitches[i].OnStateChanged -= HandleSwitchStateChanged;
                }
            }
        }

        private void Update()
        {
            if (anticipationTimer > 0f)
            {
                anticipationTimer -= Time.deltaTime;
                Vector2 jitter = UnityEngine.Random.insideUnitCircle * anticipationShakeAmount;
                transform.position = Vector3.Lerp(closedPosition, openPosition, slideProgress)
                    + new Vector3(jitter.x, jitter.y, 0f);
                return;
            }

            float targetProgress = targetOpen ? 1f : 0f;
            if (Mathf.Approximately(slideProgress, targetProgress))
            {
                return;
            }

            float step = Time.deltaTime / Mathf.Max(0.05f, slideDuration);
            slideProgress = Mathf.MoveTowards(slideProgress, targetProgress, step);

            float eased = slideCurve != null ? slideCurve.Evaluate(slideProgress) : slideProgress;
            transform.position = Vector3.LerpUnclamped(closedPosition, openPosition, eased);
        }

        private void HandleSwitchStateChanged(bool _)
        {
            if (isUnlocked && stayOpenOnceUnlocked)
            {
                return;
            }

            bool allActive = AreAllSwitchesActive();
            if (allActive && !targetOpen)
            {
                targetOpen = true;
                anticipationTimer = openAnticipationDelay;

                if (!isUnlocked)
                {
                    isUnlocked = true;
                    OnDoorOpened?.Invoke();
                }
            }
            else if (!allActive && !stayOpenOnceUnlocked)
            {
                targetOpen = false;
                anticipationTimer = 0f;
            }
        }

        private bool AreAllSwitchesActive()
        {
            if (requiredSwitches == null || requiredSwitches.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < requiredSwitches.Length; i++)
            {
                if (requiredSwitches[i] == null || !requiredSwitches[i].IsActivated)
                {
                    return false;
                }
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 startPos = Application.isPlaying ? closedPosition : transform.position;
            Vector3 endPos = startPos + new Vector3(openOffset.x, openOffset.y, 0f);

            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(startPos, endPos);

            BoxCollider2D box = GetComponent<BoxCollider2D>();
            Vector3 boxSize = box != null
                ? new Vector3(box.size.x * transform.lossyScale.x, box.size.y * transform.lossyScale.y, 0.01f)
                : transform.lossyScale;

            Gizmos.DrawWireCube(endPos, boxSize);
        }
    }
}
