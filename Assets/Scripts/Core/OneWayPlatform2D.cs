using UnityEngine;

namespace MySecondTry.Core
{
    [RequireComponent(typeof(Collider2D))]
    [RequireComponent(typeof(PlatformEffector2D))]
    public class OneWayPlatform2D : MonoBehaviour
    {
        [Header("One-Way Platform Settings")]
        [Tooltip("위에서 착지할 수 있는 표면 각도 (기본 170도: 아래에서는 관통, 위에서는 착지)")]
        [Range(90f, 180f)]
        [SerializeField] private float surfaceArc = 170f;

        [Tooltip("체크하면 플레이어가 S + Space로 아래로 통과해 내려갈 수 있습니다")]
        [SerializeField] private bool allowDropThrough = true;

        public bool AllowDropThrough => allowDropThrough;

        private void Awake()
        {
            ConfigureComponents();
        }

        private void Reset()
        {
            ConfigureComponents();
        }

        private void OnValidate()
        {
            ConfigureComponents();
        }

        private void ConfigureComponents()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.usedByEffector = true;
            }

            PlatformEffector2D effector = GetComponent<PlatformEffector2D>();
            if (effector != null)
            {
                effector.useOneWay = true;
                effector.surfaceArc = surfaceArc;
                effector.useSideBounce = false;
                effector.useSideFriction = false;
            }
        }
    }
}
