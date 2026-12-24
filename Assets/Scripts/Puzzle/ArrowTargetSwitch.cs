using System;
using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Combat;

namespace MySecondTry.Puzzle
{
    public enum SwitchMode
    {
        WhileArrowStuck,
        OneShot,
        Toggle
    }

    public class ArrowTargetSwitch : MonoBehaviour
    {
        [Header("스위치 동작 방식")]
        [Tooltip("WhileArrowStuck: 화살이 박혀있는 동안만 ON / OneShot: 한 번 맞으면 영구 ON / Toggle: 맞을 때마다 ON↔OFF")]
        [SerializeField] private SwitchMode switchMode = SwitchMode.WhileArrowStuck;

        [Tooltip("체크하면 일반 화살에는 반응하지 않고, 풀차지 히트스캔으로 맞혔을 때만 작동합니다")]
        [SerializeField] private bool requireFullCharge = false;

        [Header("시각 피드백 (색상 전환)")]
        [Tooltip("ON/OFF 색상을 바꿀 스프라이트 렌더러 (비워두면 같은 오브젝트에서 자동 검색)")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("버튼이 꺼져있을 때(OFF)의 색상")]
        [SerializeField] private Color offColor = new Color(0.85f, 0.25f, 0.25f, 1f);

        [Tooltip("버튼이 켜졌을 때(ON)의 색상")]
        [SerializeField] private Color onColor = new Color(0.25f, 0.95f, 0.45f, 1f);

        private readonly HashSet<ArrowRecallController> attachedArrows = new HashSet<ArrowRecallController>();
        private bool isActivated;

        public bool IsActivated => isActivated;
        public event Action<bool> OnStateChanged;

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            ApplyVisual();
        }

        public void HandleArrowHit(ArrowProjectile2D arrow, bool isFullCharge)
        {
            if (requireFullCharge && !isFullCharge)
            {
                return;
            }

            switch (switchMode)
            {
                case SwitchMode.OneShot:
                    SetActivated(true);
                    break;

                case SwitchMode.Toggle:
                    SetActivated(!isActivated);
                    break;

                case SwitchMode.WhileArrowStuck:
                    RegisterAttachedArrow(arrow);
                    SetActivated(true);
                    break;
            }
        }

        public void ResetSwitch()
        {
            foreach (ArrowRecallController recall in attachedArrows)
            {
                if (recall != null)
                {
                    recall.OnArrowDetached -= HandleAttachedArrowDetached;
                }
            }

            attachedArrows.Clear();
            SetActivated(false);
        }

        private void RegisterAttachedArrow(ArrowProjectile2D arrow)
        {
            if (arrow == null)
            {
                return;
            }

            ArrowRecallController recall = arrow.GetComponent<ArrowRecallController>();
            if (recall == null || attachedArrows.Contains(recall))
            {
                return;
            }

            attachedArrows.Add(recall);
            recall.OnArrowDetached += HandleAttachedArrowDetached;
        }

        private void HandleAttachedArrowDetached()
        {
            attachedArrows.RemoveWhere(r => r == null || r.IsActive);

            if (switchMode == SwitchMode.WhileArrowStuck && attachedArrows.Count == 0)
            {
                SetActivated(false);
            }
        }

        private void SetActivated(bool active)
        {
            if (isActivated == active)
            {
                return;
            }

            isActivated = active;
            ApplyVisual();
            OnStateChanged?.Invoke(isActivated);
        }

        private void ApplyVisual()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = isActivated ? onColor : offColor;
            }
        }
    }
}
