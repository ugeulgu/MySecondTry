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

        [Header("Ledge Edge Balance Detection")]
        [Tooltip("캐릭터 중심에서 좌/우 낭떠러지를 감지할 수평 거리 (숫자가 작을수록 모서리에 더 바짝 나가야 발동, 추천: 0.08 ~ 0.16)")]
        [Min(0.02f)]
        [SerializeField] private float edgeDetectOffsetX = 0.12f;

        [Tooltip("모서리 맨 끝자락에서 블록이 어느 쪽에 있는지 판별하기 위한 보조 감지 거리")]
        [Min(0.1f)]
        [SerializeField] private float supportCheckOffsetX = 0.45f;

        [Tooltip("발 아래 허공 여부를 확인할 레이캐스트 길이 (이 길이 안에 바닥이 없으면 낭떠러지로 판정)")]
        [Min(0.1f)]
        [SerializeField] private float ledgeRayDistance = 0.4f;

        [Header("Debug Gizmos")]
        [SerializeField] private Color groundedColor = Color.green;
        [SerializeField] private Color airborneColor = Color.red;

        public bool IsGrounded { get; private set; }
        public LayerMask GroundLayer => groundLayer;
        public Collider2D CurrentGroundCollider { get; private set; }
        public bool IsStandingOnOneWayPlatform =>
            IsGrounded && CurrentGroundCollider != null && CurrentGroundCollider.usedByEffector
            && CurrentGroundCollider.GetComponent<PlatformEffector2D>() != null;
        public bool IsFrontFootOverLedge => LedgeDropDirection != 0;
        public int LedgeDropDirection { get; private set; }

        private Rigidbody2D rb;
        private Collider2D playerCollider;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            playerCollider = GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            Vector2 checkCenter = (Vector2)transform.position + boxOffset;

            // 아래로 얇은 BoxCastAll을 쏴서 세로 벽 겹침은 건너뛰고, '위를 향한 진짜 바닥(normal.y > 0.7)'이 하나라도 있으면 접지 인정!
            Vector2 castOrigin = checkCenter + new Vector2(0f, 0.08f);
            Vector2 castSize = new Vector2(Mathf.Max(0.05f, boxSize.x), 0.04f);
            float castDistance = Mathf.Max(0.06f, boxSize.y * 0.5f + 0.08f);
            RaycastHit2D[] hits = Physics2D.BoxCastAll(castOrigin, castSize, 0f, Vector2.down, castDistance, groundLayer);

            Collider2D foundFloor = null;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col == playerCollider)
                {
                    continue;
                }

                if (playerCollider != null && Physics2D.GetIgnoreCollision(playerCollider, col))
                {
                    continue;
                }

                if (hits[i].fraction > 0f && hits[i].normal.y > 0.7f)
                {
                    foundFloor = col;
                    break;
                }
            }

            CurrentGroundCollider = foundFloor;
            IsGrounded = foundFloor != null;

            // 공중이거나 수직으로 떨어지고/올라가는 중(벽 비비기 포함)이면 모서리 균형 판정 OFF
            if (!IsGrounded || (rb != null && Mathf.Abs(rb.linearVelocity.y) > 0.15f))
            {
                LedgeDropDirection = 0;
                return;
            }

            float rayStartY = checkCenter.y + 0.08f;
            Vector2 rightOrigin = new Vector2(transform.position.x + edgeDetectOffsetX, rayStartY);
            Vector2 leftOrigin = new Vector2(transform.position.x - edgeDetectOffsetX, rayStartY);

            bool rightHasGround = HasWalkableFloorBelow(rightOrigin);
            bool leftHasGround = HasWalkableFloorBelow(leftOrigin);

            if (!rightHasGround && leftHasGround)
            {
                LedgeDropDirection = 1;
            }
            else if (!leftHasGround && rightHasGround)
            {
                LedgeDropDirection = -1;
            }
            else if (!rightHasGround && !leftHasGround)
            {
                // 모서리 맨 끝자락: 넓은 보조 선으로 블록이 어느 쪽에 걸려있는지 확인
                bool supportLeft = HasWalkableFloorBelow(new Vector2(transform.position.x - supportCheckOffsetX, rayStartY));
                bool supportRight = HasWalkableFloorBelow(new Vector2(transform.position.x + supportCheckOffsetX, rayStartY));

                if (supportLeft && !supportRight)
                {
                    LedgeDropDirection = 1;
                }
                else if (supportRight && !supportLeft)
                {
                    LedgeDropDirection = -1;
                }
                else
                {
                    LedgeDropDirection = 0;
                }
            }
            else
            {
                LedgeDropDirection = 0;
            }
        }

        private bool HasWalkableFloorBelow(Vector2 origin)
        {
            RaycastHit2D hit = Physics2D.Raycast(origin, Vector2.down, ledgeRayDistance, groundLayer);
            return hit.collider != null && hit.fraction > 0f && hit.normal.y > 0.7f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = IsGrounded ? groundedColor : airborneColor;
            Vector3 checkCenter = transform.position + (Vector3)boxOffset;
            Gizmos.DrawWireCube(checkCenter, new Vector3(boxSize.x, boxSize.y, 0.01f));

            float rayStartY = checkCenter.y + 0.08f;
            Vector3 rightOrigin = new Vector3(transform.position.x + edgeDetectOffsetX, rayStartY, 0f);
            Vector3 leftOrigin = new Vector3(transform.position.x - edgeDetectOffsetX, rayStartY, 0f);

            Gizmos.color = LedgeDropDirection == 1 ? Color.yellow : Color.cyan;
            Gizmos.DrawLine(rightOrigin, rightOrigin + Vector3.down * ledgeRayDistance);
            Gizmos.color = LedgeDropDirection == -1 ? Color.yellow : Color.cyan;
            Gizmos.DrawLine(leftOrigin, leftOrigin + Vector3.down * ledgeRayDistance);
        }
    }
}
