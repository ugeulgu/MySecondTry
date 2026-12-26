using System;
using UnityEngine;
using MySecondTry.Core;
using MySecondTry.Player;
using MySecondTry.Puzzle;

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
        private ArrowInventory ownerInventory;
        private Transform ownerTransform;
        private BowCombatData combatData;
        private ArrowRecallController recallController;
        private PuzzleZone2D puzzleZone;

        private bool hasStuck;
        private bool isFullChargeShot;
        private float damage;
        private float flightTimer;

        public float Damage => damage;
        public BowCombatData CombatData => combatData;

        public event Action<Collider2D, Vector2> OnArrowHit;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            arrowCollider = GetComponent<Collider2D>();
            recallController = GetComponent<ArrowRecallController>();
            if (recallController == null)
            {
                recallController = gameObject.AddComponent<ArrowRecallController>();
            }
        }

        public void Launch(
            Vector2 direction,
            float speed,
            float gravityScale,
            float arrowDamage,
            float lifetime,
            Collider2D shooterCollider = null,
            ArrowInventory inventory = null,
            Transform shooterTransform = null,
            BowCombatData data = null,
            PuzzleZone2D zone = null,
            bool isFullCharge = false)
        {
            damage = arrowDamage;
            ownerCollider = shooterCollider;
            ownerInventory = inventory;
            ownerTransform = shooterTransform;
            combatData = data;
            puzzleZone = zone;
            isFullChargeShot = isFullCharge;
            hasStuck = false;
            flightTimer = 0f;

            puzzleZone?.RegisterArrow(this);

            if (arrowCollider != null && ownerCollider != null)
            {
                Physics2D.IgnoreCollision(arrowCollider, ownerCollider, true);
            }

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = gravityScale;
            rb.linearVelocity = direction.normalized * speed;

            UpdateRotation(direction);
        }

        public void StickAtPoint(
            Vector2 position,
            Vector2 direction,
            Collider2D target,
            float arrowDamage,
            ArrowInventory inventory,
            Transform shooterTransform,
            BowCombatData data,
            PuzzleZone2D zone = null,
            bool isFullCharge = false)
        {
            transform.position = new Vector3(position.x, position.y, 0f);
            damage = arrowDamage;
            ownerInventory = inventory;
            ownerTransform = shooterTransform;
            combatData = data;
            puzzleZone = zone;
            isFullChargeShot = isFullCharge;
            UpdateRotation(direction);

            puzzleZone?.RegisterArrow(this);

            if (target != null)
            {
                StickIntoTarget(target, direction.normalized);
            }
            else
            {
                hasStuck = true;
                FreezePhysics();

                if (puzzleZone == null || puzzleZone.IsCleared)
                {
                    float delay = ResolveGroundRecallDelay();
                    recallController.BeginStuckInEnvironment(ownerInventory, ownerTransform, combatData, delay, true);
                }
            }
        }

        public void ForceRecallFromPuzzle()
        {
            hasStuck = true;
            puzzleZone = null;
            FreezePhysics();
            recallController.BeginImmediateRecall(ownerInventory, ownerTransform, combatData);
        }

        public void DislodgeFromEnemy(Vector2 popVelocity, float recallDelay)
        {
            if (IsAutoRecallUnlocked())
            {
                recallController.BeginDislodgedFromEnemy(ownerInventory, ownerTransform, combatData, popVelocity, recallDelay);
                return;
            }

            // 자동회수 미해금 상태: 적에게서 뽑힌 화살이 바닥에 떨어져 직접 주워야 함
            if (arrowCollider != null && ownerTransform != null)
            {
                Collider2D ownerCol = ownerTransform.GetComponent<Collider2D>();
                if (ownerCol != null)
                {
                    Physics2D.IgnoreCollision(arrowCollider, ownerCol, true);
                }
            }

            recallController.BeginBouncedOffWall(ownerInventory, ownerTransform, combatData, popVelocity, float.PositiveInfinity, 0.22f);
        }

        private bool IsAutoRecallUnlocked()
        {
            if (ownerTransform == null)
            {
                return true;
            }

            PlayerAbilityUnlocks unlocks = ownerTransform.GetComponent<PlayerAbilityUnlocks>();
            return unlocks == null || unlocks.IsAutoRecallUnlocked;
        }

        private float ResolveGroundRecallDelay()
        {
            if (!IsAutoRecallUnlocked())
            {
                return float.PositiveInfinity;
            }

            return combatData != null ? combatData.GroundRecallDelay : 4.0f;
        }

        private void FixedUpdate()
        {
            if (hasStuck)
            {
                // 플레이어가 퍼즐 존 밖으로 나가면 자동회수 해금 여부와 무관하게 퍼즐 존에 남아있던 화살을 즉시 회수!
                if (puzzleZone != null && !puzzleZone.IsCleared && !recallController.IsActive
                    && ownerTransform != null && !puzzleZone.IsPointInsideBounds(ownerTransform.position))
                {
                    ForceRecallFromPuzzle();
                }

                return;
            }

            if (puzzleZone != null && !puzzleZone.IsCleared)
            {
                if (!puzzleZone.IsPointInsideBounds(transform.position))
                {
                    Vector2 clamped = puzzleZone.ClampPointToBounds(transform.position);
                    transform.position = new Vector3(clamped.x, clamped.y, 0f);
                    hasStuck = true;
                    FreezePhysics();
                    return;
                }
            }
            else
            {
                flightTimer += Time.fixedDeltaTime;
                float maxFlight = combatData != null ? combatData.MaxUnstuckFlightTime : 4.0f;
                if (flightTimer >= maxFlight)
                {
                    hasStuck = true;
                    FreezePhysics();
                    recallController.BeginImmediateRecall(ownerInventory, ownerTransform, combatData);
                    return;
                }
            }

            if (!rotateAlongVelocity)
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

            if (other == ownerCollider || other.isTrigger || other.GetComponentInParent<ArrowProjectile2D>() != null)
            {
                return;
            }

            int otherLayerMask = 1 << other.gameObject.layer;
            if ((hitLayers.value & otherLayerMask) == 0)
            {
                return;
            }

            Vector2 impactDir = rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity.normalized : (Vector2)transform.right;
            StickIntoTarget(other, impactDir);
        }

        private void StickIntoTarget(Collider2D target, Vector2 hitDirection)
        {
            hasStuck = true;

            WallSurface wallSurface = target.GetComponentInParent<WallSurface>();
            if (wallSurface != null && !wallSurface.AllowsArrowStick)
            {
                float delay = ResolveGroundRecallDelay();
                Vector2 bounceDir = new Vector2(-Mathf.Sign(hitDirection.x != 0f ? hitDirection.x : 1f) * 0.7f, 0.75f).normalized;
                float bounceSpeed = combatData != null
                    ? UnityEngine.Random.Range(combatData.DislodgedPopForceMin, combatData.DislodgedPopForceMax)
                    : 5.5f;

                if (arrowCollider != null && ownerTransform != null)
                {
                    Collider2D ownerCol = ownerTransform.GetComponent<Collider2D>();
                    if (ownerCol != null)
                    {
                        Physics2D.IgnoreCollision(arrowCollider, ownerCol, true);
                    }
                }

                recallController.BeginBouncedOffWall(ownerInventory, ownerTransform, combatData, bounceDir * bounceSpeed, delay);
                OnArrowHit?.Invoke(target, transform.position);
                return;
            }

            FreezePhysics();

            // 고속 비행으로 벽/스위치 안쪽에 너무 깊게 파고든 경우 표면 쪽으로 살짝 빼서 깃털이 잘 보이고 뽑기 쉽게 보정
            if (target != null && hitDirection.sqrMagnitude > 0.001f)
            {
                Vector2 dir = hitDirection.normalized;
                Vector2 closest = target.ClosestPoint(transform.position - (Vector3)(dir * 0.6f));
                if (Vector2.Distance(closest, transform.position) > 0.08f)
                {
                    transform.position = new Vector3(closest.x - dir.x * 0.08f, closest.y - dir.y * 0.08f, transform.position.z);
                }
            }

            IDamageable damageable = target.GetComponentInParent<IDamageable>();
            damageable?.TakeDamage(damage, hitDirection);

            ArrowTargetSwitch targetSwitch = target.GetComponentInParent<ArrowTargetSwitch>();
            targetSwitch?.HandleArrowHit(this, isFullChargeShot);

            EmbeddedArrowTracker tracker = target.GetComponentInParent<EmbeddedArrowTracker>();
            if (tracker != null)
            {
                tracker.RegisterEmbeddedArrow(this);
            }
            else if (puzzleZone == null || puzzleZone.IsCleared)
            {
                float delay = ResolveGroundRecallDelay();
                recallController.BeginStuckInEnvironment(ownerInventory, ownerTransform, combatData, delay, true);
            }

            OnArrowHit?.Invoke(target, transform.position);
        }

        private void FreezePhysics()
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            rb.gravityScale = 0f;
            rb.bodyType = RigidbodyType2D.Kinematic;

            if (arrowCollider != null)
            {
                arrowCollider.enabled = false;
            }
        }

        private void UpdateRotation(Vector2 velocity)
        {
            float angle = Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
