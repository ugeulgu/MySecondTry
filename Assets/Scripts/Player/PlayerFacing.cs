using UnityEngine;

namespace MySecondTry.Player
{
    public class PlayerFacing : MonoBehaviour
    {
        [Header("Facing Settings")]
        [Tooltip("좌우 반전을 적용할 비주얼 루트 (비워두면 현재 오브젝트에 적용)")]
        [SerializeField] private Transform visualRoot;

        [Tooltip("방향 전환을 적용할 최소 수평 입력 크기")]
        [Range(0.01f, 0.5f)]
        [SerializeField] private float inputThreshold = 0.05f;

        public int FacingDirection { get; private set; } = 1;
        public bool IsFacingLocked { get; private set; }

        private void Awake()
        {
            if (visualRoot == null)
            {
                visualRoot = transform;
            }
        }

        public void SetFacingLocked(bool locked)
        {
            IsFacingLocked = locked;
        }

        public void UpdateFacingFromInput(float horizontalInput)
        {
            if (IsFacingLocked)
            {
                return;
            }

            if (horizontalInput > inputThreshold)
            {
                SetFacing(1);
            }
            else if (horizontalInput < -inputThreshold)
            {
                SetFacing(-1);
            }
        }

        public void SetFacing(int direction)
        {
            if (IsFacingLocked || direction == 0)
            {
                return;
            }

            int normalized = direction > 0 ? 1 : -1;
            if (FacingDirection == normalized)
            {
                return;
            }

            FacingDirection = normalized;
            ApplyScale();
        }

        private void ApplyScale()
        {
            if (visualRoot == null)
            {
                return;
            }

            Vector3 scale = visualRoot.localScale;
            scale.x = Mathf.Abs(scale.x) * FacingDirection;
            visualRoot.localScale = scale;
        }
    }
}
