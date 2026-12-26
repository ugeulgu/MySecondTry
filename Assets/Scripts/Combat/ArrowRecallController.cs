using System;
using UnityEngine;
using MySecondTry.Player;

namespace MySecondTry.Combat
{
    public class ArrowRecallController : MonoBehaviour
    {
        private enum RecallState
        {
            Idle,
            WaitingToRecall,
            Recalling
        }

        private RecallState state = RecallState.Idle;
        private ArrowInventory targetInventory;
        private Transform playerTransform;
        private BowCombatData combatData;

        private Rigidbody2D rb;
        private Collider2D arrowCollider;

        private float waitTimer;
        private float manualPickupLockTimer;
        private bool allowManualPickup;
        private float currentRecallSpeed;

        private GameObject glowObject;
        private Sprite runtimeGlowSprite;
        private Texture2D runtimeGlowTexture;
        private TrailRenderer trailRenderer;
        private bool hasNotifiedDetached;

        public bool IsActive => state != RecallState.Idle;
        public event Action OnArrowDetached;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            arrowCollider = GetComponent<Collider2D>();
        }

        private void OnDestroy()
        {
            if (runtimeGlowSprite != null)
            {
                Destroy(runtimeGlowSprite);
            }

            if (runtimeGlowTexture != null)
            {
                Destroy(runtimeGlowTexture);
            }
        }

        public void BeginStuckInEnvironment(
            ArrowInventory inventory,
            Transform player,
            BowCombatData data,
            float delaySeconds,
            bool canManuallyPickup)
        {
            targetInventory = inventory;
            playerTransform = player;
            combatData = data;
            waitTimer = Mathf.Max(0f, delaySeconds);
            allowManualPickup = canManuallyPickup;
            state = RecallState.WaitingToRecall;
        }

        public void BeginDislodgedFromEnemy(
            ArrowInventory inventory,
            Transform player,
            BowCombatData data,
            Vector2 popVelocity,
            float delaySeconds)
        {
            targetInventory = inventory;
            playerTransform = player;
            combatData = data;
            waitTimer = Mathf.Max(0f, delaySeconds);
            allowManualPickup = false;
            state = RecallState.WaitingToRecall;

            transform.SetParent(null, true);

            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = data != null ? data.DislodgedGravityScale : 2.2f;
                rb.linearVelocity = popVelocity;
                rb.angularVelocity = UnityEngine.Random.Range(-360f, 360f);
            }

            if (arrowCollider != null)
            {
                arrowCollider.enabled = false;
            }
        }

        public void BeginBouncedOffWall(
            ArrowInventory inventory,
            Transform player,
            BowCombatData data,
            Vector2 bounceVelocity,
            float delaySeconds,
            float pickupLockSeconds = 0.2f)
        {
            targetInventory = inventory;
            playerTransform = player;
            combatData = data;
            waitTimer = Mathf.Max(0f, delaySeconds);
            manualPickupLockTimer = Mathf.Max(0f, pickupLockSeconds);
            allowManualPickup = true;
            state = RecallState.WaitingToRecall;

            transform.SetParent(null, true);

            if (arrowCollider != null)
            {
                arrowCollider.enabled = true;
                arrowCollider.isTrigger = false;
            }

            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = data != null ? data.DislodgedGravityScale : 2.2f;
                rb.linearVelocity = bounceVelocity;
                rb.angularVelocity = UnityEngine.Random.Range(-540f, 540f);
            }
        }

        public void BeginImmediateRecall(ArrowInventory inventory, Transform player, BowCombatData data)
        {
            targetInventory = inventory;
            playerTransform = player;
            combatData = data;
            allowManualPickup = false;
            StartRecalling();
        }

        private void Update()
        {
            if (state == RecallState.Idle)
            {
                return;
            }

            if (playerTransform == null)
            {
                Destroy(gameObject);
                return;
            }

            if (state == RecallState.WaitingToRecall)
            {
                if (manualPickupLockTimer > 0f)
                {
                    manualPickupLockTimer -= Time.deltaTime;
                }

                if (allowManualPickup && manualPickupLockTimer <= 0f)
                {
                    float pickupRadius = combatData != null ? combatData.ManualPickupRadius : 1.0f;
                    Collider2D playerCol = playerTransform.GetComponent<Collider2D>();
                    float dist = playerCol != null
                        ? Vector2.Distance(transform.position, playerCol.ClosestPoint(transform.position))
                        : Vector2.Distance(transform.position, playerTransform.position);

                    if (dist <= pickupRadius)
                    {
                        CompleteRecall();
                        return;
                    }
                }

                if (float.IsPositiveInfinity(waitTimer))
                {
                    PlayerAbilityUnlocks unlocks = playerTransform.GetComponent<PlayerAbilityUnlocks>();
                    if (unlocks != null && unlocks.IsAutoRecallUnlocked)
                    {
                        waitTimer = combatData != null ? combatData.GroundRecallDelay : 4.0f;
                    }
                }
                else
                {
                    waitTimer -= Time.deltaTime;
                    if (waitTimer <= 0f)
                    {
                        StartRecalling();
                    }
                }

                return;
            }

            if (state == RecallState.Recalling)
            {
                UpdateRecallingMovement();
            }
        }

        private void StartRecalling()
        {
            NotifyDetachedOnce();
            state = RecallState.Recalling;
            transform.SetParent(null, true);

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.angularVelocity = 0f;
                rb.gravityScale = 0f;
                rb.bodyType = RigidbodyType2D.Kinematic;
            }

            if (arrowCollider != null)
            {
                arrowCollider.enabled = false;
            }

            currentRecallSpeed = combatData != null ? combatData.RecallStartSpeed : 12f;

            AttachGlowVisual();
            AttachGradientTrail();
        }

        private void UpdateRecallingMovement()
        {
            float acceleration = combatData != null ? combatData.RecallAcceleration : 45f;
            currentRecallSpeed += acceleration * Time.deltaTime;

            Vector3 targetPos = playerTransform.position;
            Vector3 toPlayer = targetPos - transform.position;
            float distance = toPlayer.magnitude;
            float step = currentRecallSpeed * Time.deltaTime;

            if (distance <= Mathf.Max(0.35f, step))
            {
                CompleteRecall();
                return;
            }

            Vector3 dir = toPlayer / distance;
            transform.position += dir * step;

            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void CompleteRecall()
        {
            NotifyDetachedOnce();
            targetInventory?.AddArrows(1);
            state = RecallState.Idle;

            // Keep trail visible briefly until it fades out if it was recalling
            if (trailRenderer != null)
            {
                trailRenderer.transform.SetParent(null, true);
                trailRenderer.emitting = false;
                Destroy(trailRenderer.gameObject, trailRenderer.time + 0.05f);
            }

            Destroy(gameObject);
        }

        private void NotifyDetachedOnce()
        {
            if (hasNotifiedDetached)
            {
                return;
            }

            hasNotifiedDetached = true;
            OnArrowDetached?.Invoke();
        }

        private void AttachGlowVisual()
        {
            if (glowObject != null)
            {
                glowObject.SetActive(true);
                return;
            }

            CreateSoftGlowSprite();

            glowObject = new GameObject("RecallGlow");
            glowObject.transform.SetParent(transform, false);
            glowObject.transform.localPosition = Vector3.zero;

            float glowSize = combatData != null ? combatData.RecallGlowSize : 1.1f;
            glowObject.transform.localScale = new Vector3(glowSize, glowSize, 1f);

            SpriteRenderer sr = glowObject.AddComponent<SpriteRenderer>();
            sr.sprite = runtimeGlowSprite;
            sr.color = combatData != null ? combatData.RecallGlowColor : new Color(1f, 0.95f, 0.7f, 0.45f);
            sr.sortingOrder = 5;
        }

        private void AttachGradientTrail()
        {
            GameObject trailObj = new GameObject("RecallTrail");
            trailObj.transform.SetParent(transform, false);
            trailObj.transform.localPosition = Vector3.zero;

            trailRenderer = trailObj.AddComponent<TrailRenderer>();
            trailRenderer.time = combatData != null ? combatData.RecallTrailTime : 0.5f;
            trailRenderer.startWidth = combatData != null ? combatData.RecallTrailWidth : 0.14f;
            trailRenderer.endWidth = 0.01f;
            trailRenderer.minVertexDistance = 0.05f;
            trailRenderer.sortingOrder = 4;

            Shader defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                trailRenderer.material = new Material(defaultShader);
            }

            Color startColor = combatData != null ? combatData.RecallTrailStartColor : new Color(1f, 0.92f, 0.55f, 0.9f);
            Color endColor = combatData != null ? combatData.RecallTrailEndColor : new Color(1f, 0.6f, 0.2f, 0f);

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(startColor, 0f),
                    new GradientColorKey(endColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(startColor.a, 0f),
                    new GradientAlphaKey(endColor.a, 1f)
                }
            );
            trailRenderer.colorGradient = gradient;
        }

        private void CreateSoftGlowSprite()
        {
            const int size = 32;
            runtimeGlowTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float maxRadius = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float normalized = Mathf.Clamp01(1f - (dist / maxRadius));
                    float alpha = normalized * normalized;
                    runtimeGlowTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            runtimeGlowTexture.Apply();
            runtimeGlowSprite = Sprite.Create(
                runtimeGlowTexture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size
            );
        }
    }
}
