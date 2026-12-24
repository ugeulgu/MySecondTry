using UnityEngine;

namespace MySecondTry.Player
{
    public class PlayerGroundCheck : MonoBehaviour
    {
        [Header("Ground Check Box")]
        [Tooltip("캐릭터 기준 접지 체크 박스 오프셋")]
        [SerializeField] private Vector2 boxOffset = new Vector2(0f, -0.52f);

        [Tooltip("접지 체크 박스 크기")]
        [SerializeField] private Vector2 boxSize = new Vector2(0.75f, 0.12f);

        [Tooltip("지면으로 인식할 레이어 마스크")]
        [SerializeField] private LayerMask groundLayer;

        [Header("Debug Gizmos")]
        [SerializeField] private Color groundedColor = Color.green;
        [SerializeField] private Color airborneColor = Color.red;

        public bool IsGrounded { get; private set; }

        private void FixedUpdate()
        {
            Vector2 checkCenter = (Vector2)transform.position + boxOffset;
            IsGrounded = Physics2D.OverlapBox(checkCenter, boxSize, 0f, groundLayer) != null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsGrounded ? groundedColor : airborneColor;
            Vector3 checkCenter = transform.position + (Vector3)boxOffset;
            Gizmos.DrawWireCube(checkCenter, new Vector3(boxSize.x, boxSize.y, 0.01f));
        }
    }
}
