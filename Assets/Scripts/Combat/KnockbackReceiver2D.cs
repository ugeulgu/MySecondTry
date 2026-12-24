using UnityEngine;

namespace MySecondTry.Combat
{
    public class KnockbackReceiver2D : MonoBehaviour
    {
        [Header("질량 & 밀림 설정 (작용·반작용)")]
        [Tooltip("이 적의 질량 (플레이어 기본 질량 1.0 기준: 0.5면 가벼워 많이 밀리고, 4.0이면 무거워 적게 밀리며 플레이어가 크게 튕김)")]
        [Min(0.05f)]
        [SerializeField] private float mass = 1.0f;

        [Tooltip("체크하면 절대 밀리지 않는 거대/고정 적이 되어, 부딪힌 플레이어가 100% 반동을 받습니다")]
        [SerializeField] private bool isImmovable = false;

        [Tooltip("밀려난 뒤 멈추는 감속도 (높을수록 짧고 묵직하게 멈춤)")]
        [Min(0.1f)]
        [SerializeField] private float knockbackDrag = 22f;

        private Rigidbody2D rb;
        private Vector2 manualKnockbackVelocity;

        public float Mass => mass;
        public bool IsImmovable => isImmovable;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
        }

        public void ApplyKnockback(Vector2 knockbackVelocity)
        {
            if (isImmovable)
            {
                return;
            }

            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            {
                rb.linearVelocity = knockbackVelocity;
            }
            else
            {
                manualKnockbackVelocity = new Vector2(knockbackVelocity.x, 0f);
            }
        }

        private void FixedUpdate()
        {
            if (isImmovable)
            {
                return;
            }

            if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
            {
                Vector2 v = rb.linearVelocity;
                v.x = Mathf.MoveTowards(v.x, 0f, knockbackDrag * Time.fixedDeltaTime);
                rb.linearVelocity = v;
                return;
            }

            if (manualKnockbackVelocity.sqrMagnitude > 0.0001f)
            {
                transform.position += (Vector3)(manualKnockbackVelocity * Time.fixedDeltaTime);
                manualKnockbackVelocity = Vector2.MoveTowards(
                    manualKnockbackVelocity,
                    Vector2.zero,
                    knockbackDrag * Time.fixedDeltaTime
                );
            }
        }
    }
}
