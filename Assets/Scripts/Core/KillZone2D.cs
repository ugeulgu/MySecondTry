using UnityEngine;
using MySecondTry.Player;

namespace MySecondTry.Core
{
    [RequireComponent(typeof(Collider2D))]
    public class KillZone2D : MonoBehaviour
    {
        [Header("Pit Fall / Kill Zone Settings")]
        [Tooltip("낙사 구역에 떨어졌을 때 입는 데미지 (생존하면 직전 안전 발판으로 복귀, 체력 0이면 체크포인트로 부활)")]
        [Min(0f)]
        [SerializeField] private float fallDamage = 20f;

        [Tooltip("체크하면 체력과 무관하게 즉시 사망하여 마지막 체크포인트로 부활합니다")]
        [SerializeField] private bool instantKill = false;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            PlayerRespawn2D respawn = other.GetComponentInParent<PlayerRespawn2D>();
            if (respawn != null)
            {
                respawn.HandlePitFall(fallDamage, instantKill);
            }
        }

        private void OnDrawGizmos()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col == null)
            {
                return;
            }

            Gizmos.color = instantKill
                ? new Color(1f, 0.1f, 0.1f, 0.3f)
                : new Color(1f, 0.55f, 0.1f, 0.3f);
            Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        }
    }
}
