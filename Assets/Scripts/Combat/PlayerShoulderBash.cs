using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Player;

namespace MySecondTry.Combat
{
    public class PlayerShoulderBash : MonoBehaviour
    {
        [Header("연결 컴포넌트 (비워두면 자동 검색)")]
        [Tooltip("스텝 대시 시작/종료 이벤트를 구독할 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Header("몸통박치기 판정 설정")]
        [Tooltip("캐릭터 중심 기준 몸통박치기 판정 박스 오프셋 (X는 대시 방향에 따라 자동 반전)")]
        [SerializeField] private Vector2 bashBoxOffset = new Vector2(0.45f, 0f);

        [Tooltip("몸통박치기 판정 박스 크기")]
        [SerializeField] private Vector2 bashBoxSize = new Vector2(1.1f, 1.4f);

        [Tooltip("몸통박치기로 화살을 털어낼 적의 레이어 (예: Enemy, 테스트 시 Everything 가능)")]
        [SerializeField] private LayerMask enemyLayers = ~0;

        [Header("디버그 기즈모")]
        [Tooltip("Scene 뷰에서 몸통박치기 판정 박스를 표시할 색상")]
        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.9f, 1f, 0.8f);

        private readonly HashSet<EmbeddedArrowTracker> bashedThisDash = new HashSet<EmbeddedArrowTracker>();
        private bool isBashing;
        private int bashDirection = 1;

        private void Awake()
        {
            if (dashController == null)
            {
                dashController = GetComponent<PlayerDash2D>();
            }
        }

        private void OnEnable()
        {
            if (dashController != null)
            {
                dashController.OnStepDashStarted += HandleStepDashStarted;
                dashController.OnStepDashEnded += HandleStepDashEnded;
            }
        }

        private void OnDisable()
        {
            if (dashController != null)
            {
                dashController.OnStepDashStarted -= HandleStepDashStarted;
                dashController.OnStepDashEnded -= HandleStepDashEnded;
            }

            isBashing = false;
            bashedThisDash.Clear();
        }

        private void FixedUpdate()
        {
            if (!isBashing)
            {
                return;
            }

            Vector2 center = GetBoxCenter(bashDirection);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, bashBoxSize, 0f, enemyLayers);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                EmbeddedArrowTracker tracker = col.GetComponentInParent<EmbeddedArrowTracker>();
                if (tracker == null || bashedThisDash.Contains(tracker))
                {
                    continue;
                }

                bashedThisDash.Add(tracker);
                tracker.DislodgeAllArrows(new Vector2(bashDirection, 0.35f));
            }
        }

        private void HandleStepDashStarted(int direction)
        {
            isBashing = true;
            bashDirection = direction >= 0 ? 1 : -1;
            bashedThisDash.Clear();
        }

        private void HandleStepDashEnded()
        {
            isBashing = false;
            bashedThisDash.Clear();
        }

        private Vector2 GetBoxCenter(int direction)
        {
            return (Vector2)transform.position + new Vector2(bashBoxOffset.x * direction, bashBoxOffset.y);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = gizmoColor;
            int dir = Application.isPlaying ? bashDirection : 1;
            Vector2 center = GetBoxCenter(dir);
            Gizmos.DrawWireCube(new Vector3(center.x, center.y, 0f), new Vector3(bashBoxSize.x, bashBoxSize.y, 0.01f));
        }
    }
}
