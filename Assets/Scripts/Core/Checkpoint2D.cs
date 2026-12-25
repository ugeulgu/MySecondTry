using UnityEngine;
using MySecondTry.Player;

namespace MySecondTry.Core
{
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint2D : MonoBehaviour
    {
        [Header("Checkpoint Settings")]
        [Tooltip("체크포인트 기준 플레이어가 부활할 위치 오프셋")]
        [SerializeField] private Vector2 respawnOffset = new Vector2(0f, 0.25f);

        [Tooltip("체크하면 체크포인트를 처음 밟을 때 플레이어 체력을 100% 회복해줍니다")]
        [SerializeField] private bool healPlayerOnActivate = true;

        [Header("Visual Feedback")]
        [Tooltip("활성화 상태를 색상으로 표시할 SpriteRenderer (비워두면 같은 오브젝트에서 자동 검색)")]
        [SerializeField] private SpriteRenderer targetRenderer;

        [Tooltip("활성화 전 체크포인트 색상")]
        [SerializeField] private Color inactiveColor = new Color(0.55f, 0.55f, 0.6f, 1f);

        [Tooltip("활성화 후 체크포인트 색상")]
        [SerializeField] private Color activeColor = new Color(1f, 0.85f, 0.25f, 1f);

        private bool isActivated;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            ApplyVisual();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            PlayerRespawn2D respawn = other.GetComponentInParent<PlayerRespawn2D>();
            if (respawn == null)
            {
                return;
            }

            Vector3 spawnPos = transform.position + (Vector3)respawnOffset;
            bool shouldHeal = healPlayerOnActivate && !isActivated;
            respawn.SetCheckpoint(spawnPos, shouldHeal);

            if (!isActivated)
            {
                isActivated = true;
                ApplyVisual();
                Debug.Log($"[Checkpoint2D] 체크포인트 활성화: {name}", this);
            }
        }

        private void ApplyVisual()
        {
            if (targetRenderer != null)
            {
                targetRenderer.color = isActivated ? activeColor : inactiveColor;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position + (Vector3)respawnOffset, 0.3f);
        }
    }
}
