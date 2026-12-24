using System;
using UnityEngine;

namespace MySecondTry.Combat
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class ArrowProjectile2D : MonoBehaviour
    {
        [Header("충돌 설정")]
        [Tooltip("화살이 부딪혀서 박힐 레이어 (예: Ground, Enemy)")]
        [SerializeField] private LayerMask hitLayers = ~0;

        [Tooltip("화살이 박힌 뒤에도 자동으로 회전하지 않도록 고정할지 여부")]
        [SerializeField] private bool rotateAlongVelocity = true;

        private Rigidbody2D rb;
        private Collider2D arrowCollider;
        private Collider2D ownerCollider;
        private bool hasStuck;
        private float damage;

        public float Damage => damage;

        public event Action<Collider2D, Vector2> OnArrowHit;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            arrowCollider = GetComponent<Collider2D>();
        }

        public void Launch(
            Vector2 direction,
            float speed,
            float gravityScale,
            float arrowDamage,
            float lifetime,
            Collider2D shooterCollider = null)
        {
            damage = arrowDamage;
            ownerCollider = shooterCollider;
            hasStuck = false;

            if (arrowCollider != null && ownerCollider != null)
            {
                Physics2D.IgnoreCollision(arrowCollider, ownerCollider, true);
            }

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = gravityScale;
            rb.linearVelocity = direction.normalized * speed;

            UpdateRotation(direction);
            Destroy(gameObject, lifetime);
        }

        private void FixedUpdate()
        {
            if (hasStuck || !rotateAlongVelocity)
            {
                return;
            }

            Vector2 velocity = rb.linearVelocity;
            if (velocity.sqrMagnitude > 0.01f)
            {
                UpdateRotation(velocity);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasStuck)
            {
                return;
            }

            if (other == ownerCollider)
            {
                return;
            }

            int otherLayerMask = 1 << other.gameObject.layer;
            if ((hitLayers.value & otherLayerMask) == 0)
            {
                return;
            }

            StickIntoTarget(other);
        }

        private void StickIntoTarget(Collider2D target)
        {
            hasStuck = true;
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;

            if (arrowCollider != null)
            {
                arrowCollider.enabled = false;
            }

            OnArrowHit?.Invoke(target, transform.position);
        }

        private void UpdateRotation(Vector2 velocity)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
