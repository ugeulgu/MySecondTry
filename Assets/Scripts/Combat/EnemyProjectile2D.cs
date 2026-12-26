using UnityEngine;
using MySecondTry.Core;

namespace MySecondTry.Combat
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Collider2D))]
    public class EnemyProjectile2D : MonoBehaviour, IParryableProjectile
    {
        [Header("Projectile Settings")]
        [Tooltip("투사체 기본 비행 속도")]
        [Min(0.5f)]
        [SerializeField] private float speed = 9f;

        [Tooltip("플레이어에게 적중 시 입히는 데미지")]
        [Min(0f)]
        [SerializeField] private float damage = 12f;

        [Tooltip("투사체가 벽에 안 부딪혔을 때 자동으로 사라지는 수명(초)")]
        [Min(0.5f)]
        [SerializeField] private float maxLifetime = 6f;

        [Tooltip("투사체가 부딪혀 사라질 벽/바닥 레이어")]
        [SerializeField] private LayerMask solidWallLayers = ~0;

        [Tooltip("플레이어가 속한 레이어 (적 발사 상태에서 충돌 판정)")]
        [SerializeField] private LayerMask playerLayers = ~0;

        [Tooltip("패링으로 반사된 뒤 적중할 적 레이어")]
        [SerializeField] private LayerMask enemyLayers = ~0;

        [Header("Parry Reflection Settings")]
        [Tooltip("패링으로 반사되었을 때 속도 배율 (예: 1.6 = 1.6배 빠르게 되돌아감)")]
        [Min(0.5f)]
        [SerializeField] private float parriedSpeedMultiplier = 1.6f;

        [Tooltip("패링으로 반사된 투사체가 적에게 입히는 데미지 배율")]
        [Min(0.5f)]
        [SerializeField] private float parriedDamageMultiplier = 2.0f;

        [Tooltip("패링 전 기본 투사체 색상")]
        [SerializeField] private Color enemyColor = new Color(1f, 0.28f, 0.28f, 1f);

        [Tooltip("패링 성공 후 아군 반사 투사체 색상")]
        [SerializeField] private Color parriedColor = new Color(1f, 0.88f, 0.25f, 1f);

        private Rigidbody2D rb;
        private SpriteRenderer spriteRenderer;
        private Transform ownerTransform;
        private Vector2 travelDirection = Vector2.left;
        private float currentSpeed;
        private float currentDamage;
        private float lifetimeTimer;
        private bool isParried;
        private bool hasImpacted;

        public bool CanBeParried => !isParried && !hasImpacted;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        public void Initialize(Vector2 direction, float overrideSpeed = -1f, float overrideDamage = -1f, Transform owner = null)
        {
            travelDirection = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.left;
            currentSpeed = overrideSpeed > 0f ? overrideSpeed : speed;
            currentDamage = overrideDamage >= 0f ? overrideDamage : damage;
            ownerTransform = owner;
            lifetimeTimer = maxLifetime;
            isParried = false;
            hasImpacted = false;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = enemyColor;
            }

            ApplyVelocityAndRotation();
        }

        private void Update()
        {
            if (hasImpacted)
            {
                return;
            }

            lifetimeTimer -= Time.deltaTime;
            if (lifetimeTimer <= 0f)
            {
                Destroy(gameObject);
            }
        }

        public void OnParried(Transform parrier, Vector2 reflectDirection, ParryReflectMode mode)
        {
            if (!CanBeParried)
            {
                return;
            }

            if (mode == ParryReflectMode.Destroy)
            {
                hasImpacted = true;
                Destroy(gameObject);
                return;
            }

            isParried = true;
            ownerTransform = parrier;
            lifetimeTimer = maxLifetime;
            currentSpeed *= parriedSpeedMultiplier;
            currentDamage *= parriedDamageMultiplier;

            if (mode == ParryReflectMode.ReflectBack)
            {
                travelDirection = -travelDirection;
            }
            else
            {
                travelDirection = reflectDirection.sqrMagnitude > 0.0001f
                    ? reflectDirection.normalized
                    : -travelDirection;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = parriedColor;
            }

            ApplyVelocityAndRotation();
        }

        private void ApplyVelocityAndRotation()
        {
            if (rb != null)
            {
                rb.linearVelocity = travelDirection * currentSpeed;
            }

            float angle = Mathf.Atan2(travelDirection.y, travelDirection.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (hasImpacted || other == null || other.isTrigger)
            {
                return;
            }

            if (ownerTransform != null && other.transform.IsChildOf(ownerTransform))
            {
                return;
            }

            if (other.GetComponentInParent<EnemyProjectile2D>() != null)
            {
                return;
            }

            int otherLayerMask = 1 << other.gameObject.layer;

            if (!isParried)
            {
                // 적 투사체: 플레이어에게 적중 (슬라이딩 중이면 깔끔하게 관통!)
                if ((playerLayers.value & otherLayerMask) != 0)
                {
                    Player.PlayerDash2D playerDash = other.GetComponentInParent<Player.PlayerDash2D>();
                    if (playerDash != null && playerDash.IsRolling)
                    {
                        return;
                    }

                    IDamageable damageable = other.GetComponentInParent<IDamageable>();
                    if (damageable != null && other.GetComponentInParent<Player.PlayerMotor2D>() != null)
                    {
                        hasImpacted = true;
                        damageable.TakeDamage(currentDamage, travelDirection);
                        Destroy(gameObject);
                        return;
                    }
                }
            }
            else
            {
                // 패링된 아군 투사체: 적에게 역으로 적중
                if ((enemyLayers.value & otherLayerMask) != 0)
                {
                    IDamageable damageable = other.GetComponentInParent<IDamageable>();
                    if (damageable != null && other.GetComponentInParent<Player.PlayerMotor2D>() == null)
                    {
                        hasImpacted = true;
                        damageable.TakeDamage(currentDamage, travelDirection);
                        Destroy(gameObject);
                        return;
                    }
                }
            }

            // 벽/바닥 충돌 시 소멸
            if ((solidWallLayers.value & otherLayerMask) != 0)
            {
                bool isPlayer = other.GetComponentInParent<Player.PlayerMotor2D>() != null;
                bool isEnemy = other.GetComponentInParent<IDamageable>() != null;
                if (!isPlayer && !isEnemy)
                {
                    hasImpacted = true;
                    Destroy(gameObject);
                }
            }
        }
    }
}
