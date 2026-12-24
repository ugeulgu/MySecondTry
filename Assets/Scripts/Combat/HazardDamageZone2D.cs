using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Core;

namespace MySecondTry.Combat
{
    public class HazardDamageZone2D : MonoBehaviour
    {
        [Header("피해 테스트 설정")]
        [Tooltip("이 오브젝트에 닿았을 때 줄 피해량 (예: 10 = 작은 피해, 35 = 큰 피해로 화면 흔들림 차이 테스트 가능)")]
        [Min(0f)]
        [SerializeField] private float damageAmount = 15f;

        [Tooltip("피해를 줄 대상의 레이어 (기본: Everything)")]
        [SerializeField] private LayerMask targetLayers = ~0;

        private readonly HashSet<Collider2D> targetsInside = new HashSet<Collider2D>();

        private void OnDisable()
        {
            targetsInside.Clear();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsValidTargetLayer(other))
            {
                targetsInside.Add(other);
                TryDamage(other);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            targetsInside.Remove(other);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (IsValidTargetLayer(collision.collider))
            {
                targetsInside.Add(collision.collider);
                TryDamage(collision.collider);
            }
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            targetsInside.Remove(collision.collider);
        }

        private void Update()
        {
            if (targetsInside.Count == 0)
            {
                return;
            }

            targetsInside.RemoveWhere(col => col == null || !col.gameObject.activeInHierarchy);
            foreach (Collider2D col in targetsInside)
            {
                TryDamage(col);
            }
        }

        private bool IsValidTargetLayer(Collider2D target)
        {
            if (target == null)
            {
                return false;
            }

            int mask = 1 << target.gameObject.layer;
            return (targetLayers.value & mask) != 0;
        }

        private void TryDamage(Collider2D target)
        {
            if (target == null)
            {
                return;
            }

            IDamageable damageable = target.GetComponentInParent<IDamageable>();
            if (damageable == null)
            {
                return;
            }

            Vector2 hitDir = ((Vector2)target.transform.position - (Vector2)transform.position).normalized;
            damageable.TakeDamage(damageAmount, hitDir);
        }
    }
}
