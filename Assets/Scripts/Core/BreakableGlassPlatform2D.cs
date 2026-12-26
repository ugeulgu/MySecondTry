using System.Collections;
using UnityEngine;

namespace MySecondTry.Core
{
    [RequireComponent(typeof(Collider2D))]
    public class BreakableGlassPlatform2D : MonoBehaviour
    {
        [Header("Glass Shatter Settings")]
        [Tooltip("유리가 깨질 때 생성되는 파편 조각 개수")]
        [Range(4, 30)]
        [SerializeField] private int shardCount = 12;

        [Tooltip("파편이 생성된 뒤 완전히 사라지기까지의 수명(초) (기본 2초)")]
        [Min(0.2f)]
        [SerializeField] private float shardLifetime = 2.0f;

        [Tooltip("사라지기 직전 부드럽게 투명해지는 페이드아웃 시간(초)")]
        [Min(0f)]
        [SerializeField] private float shardFadeDuration = 0.45f;

        [Tooltip("파편에 적용되는 중력 배율")]
        [Min(0.1f)]
        [SerializeField] private float shardGravityScale = 2.6f;

        [Tooltip("파편이 충격 방향으로 튀어나가는 최소/최대 속도")]
        [SerializeField] private Vector2 shardSpeedRange = new Vector2(4.2f, 9.0f);

        [Tooltip("파편이 깨지는 순간 위로 살짝 솟구치는 힘")]
        [Min(0f)]
        [SerializeField] private float shardUpwardBoost = 2.6f;

        [Tooltip("파편 회전 속도 최대치(도/초)")]
        [Min(0f)]
        [SerializeField] private float shardMaxSpinSpeed = 540f;

        [Tooltip("파편이 튕기며 얹힐 바닥 레이어 (기본: Ground — 플레이어·몬스터·파편끼리는 자동 무시됨)")]
        [SerializeField] private LayerMask shardFloorLayers = 1 << 6;

        [Tooltip("파편이 바닥에 떨어졌을 때 통통 튀는 탄성 (0 = 안 튐, 0.35 = 유리처럼 살짝 튐)")]
        [Range(0f, 0.9f)]
        [SerializeField] private float shardBounciness = 0.35f;

        [Header("Shard Visuals")]
        [Tooltip("직접 그린 유리 파편 스프라이트 (비워두면 깔끔한 도트 유리 조각을 자동 생성합니다)")]
        [SerializeField] private Sprite customShardSprite;

        [Tooltip("파편 조각의 최소/최대 크기")]
        [SerializeField] private Vector2 shardSizeRange = new Vector2(0.14f, 0.34f);

        [Tooltip("체크하면 이 유리 플랫폼의 SpriteRenderer 색상을 파편 색상으로 자동 사용합니다")]
        [SerializeField] private bool usePlatformRendererColor = true;

        [Tooltip("직접 지정할 파편 색상 (Use Platform Renderer Color 해제 시 사용)")]
        [SerializeField] private Color customShardColor = new Color(0.75f, 0.94f, 1f, 0.85f);

        [Tooltip("파편의 Sorting Order (캐릭터 앞/뒤 조절)")]
        [SerializeField] private int shardSortingOrder = 25;

        [Header("Blocked Recoil Feedback (Without ShoulderBash)")]
        [Tooltip("어깨뽕 없이 스텝대시로 부딪혔을 때 유리가 살짝 떨리는 시간(초)")]
        [Min(0f)]
        [SerializeField] private float blockedShakeDuration = 0.14f;

        [Tooltip("어깨뽕 없이 부딪혔을 때 유리가 떨리는 진폭")]
        [Min(0f)]
        [SerializeField] private float blockedShakeAmplitude = 0.06f;

        private Collider2D[] platformColliders;
        private SpriteRenderer[] platformRenderers;
        private Vector3 originalPosition;
        private Coroutine shakeCoroutine;
        private bool isBroken;

        public bool IsBroken => isBroken;

        private void Awake()
        {
            platformColliders = GetComponentsInChildren<Collider2D>();
            platformRenderers = GetComponentsInChildren<SpriteRenderer>();
            originalPosition = transform.position;
        }

        public void PlayBlockedFeedback()
        {
            if (isBroken || blockedShakeDuration <= 0f)
            {
                return;
            }

            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
                transform.position = originalPosition;
            }

            shakeCoroutine = StartCoroutine(BlockedShakeRoutine());
        }

        public void Shatter(Vector2 impactDirection)
        {
            if (isBroken)
            {
                return;
            }

            isBroken = true;

            if (shakeCoroutine != null)
            {
                StopCoroutine(shakeCoroutine);
                transform.position = originalPosition;
                shakeCoroutine = null;
            }

            Bounds spawnBounds = GetCombinedBounds();
            Color shardTint = ResolveShardColor();

            // 유리 본체 콜라이더와 스프라이트 즉시 비활성화
            for (int i = 0; i < platformColliders.Length; i++)
            {
                if (platformColliders[i] != null)
                {
                    platformColliders[i].enabled = false;
                }
            }

            for (int i = 0; i < platformRenderers.Length; i++)
            {
                if (platformRenderers[i] != null)
                {
                    platformRenderers[i].enabled = false;
                }
            }

            SpawnShards(spawnBounds, impactDirection, shardTint);
            Destroy(gameObject, 0.05f);
        }

        private void SpawnShards(Bounds bounds, Vector2 impactDirection, Color shardColor)
        {
            Vector2 baseDir = impactDirection.sqrMagnitude > 0.001f ? impactDirection.normalized : Vector2.right;
            float minSpeed = Mathf.Min(shardSpeedRange.x, shardSpeedRange.y);
            float maxSpeed = Mathf.Max(shardSpeedRange.x, shardSpeedRange.y);
            float minSize = Mathf.Min(shardSizeRange.x, shardSizeRange.y);
            float maxSize = Mathf.Max(shardSizeRange.x, shardSizeRange.y);

            for (int i = 0; i < shardCount; i++)
            {
                float rx = Random.Range(bounds.min.x, bounds.max.x);
                float ry = Random.Range(bounds.min.y, bounds.max.y);

                GameObject shardObj = new GameObject($"GlassShard_{i}");
                shardObj.transform.position = new Vector3(rx, ry, 0f);
                shardObj.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

                float sizeX = Random.Range(minSize, maxSize);
                float sizeY = Random.Range(minSize * 0.65f, maxSize * 1.15f);
                shardObj.transform.localScale = new Vector3(sizeX, sizeY, 1f);

                SpriteRenderer sr = shardObj.AddComponent<SpriteRenderer>();
                sr.color = shardColor;
                sr.sortingOrder = shardSortingOrder;

                Texture2D generatedTex = null;
                Sprite generatedSprite = null;
                if (customShardSprite != null)
                {
                    sr.sprite = customShardSprite;
                }
                else
                {
                    CreateRuntimeShardSprite(out generatedTex, out generatedSprite);
                    sr.sprite = generatedSprite;
                }

                // 오직 바닥(Ground)에만 통통 튀며 얹히고, 플레이어·몬스터·파편끼리는 절대 부딪히지 않음!
                BoxCollider2D shardCol = shardObj.AddComponent<BoxCollider2D>();
                shardCol.size = new Vector2(0.85f, 0.85f);
                shardCol.layerOverridePriority = 100;
                int floorMask = ResolveFloorLayerMask();
                shardCol.includeLayers = floorMask;
                shardCol.excludeLayers = ~floorMask;

                PhysicsMaterial2D shardMat = new PhysicsMaterial2D("GlassShardMat")
                {
                    bounciness = shardBounciness,
                    friction = 0.55f
                };
                shardCol.sharedMaterial = shardMat;

                Rigidbody2D shardRb = shardObj.AddComponent<Rigidbody2D>();
                shardRb.gravityScale = shardGravityScale;
                shardRb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;

                Vector2 scatterDir = new Vector2(
                    baseDir.x * Random.Range(0.45f, 1.15f) + Random.Range(-0.45f, 0.45f),
                    Random.Range(-0.25f, 0.85f)
                ).normalized;

                float speed = Random.Range(minSpeed, maxSpeed);
                shardRb.linearVelocity = scatterDir * speed + new Vector2(0f, shardUpwardBoost * Random.Range(0.5f, 1.2f));
                shardRb.angularVelocity = Random.Range(-shardMaxSpinSpeed, shardMaxSpinSpeed);

                GlassShardPiece2D piece = shardObj.AddComponent<GlassShardPiece2D>();
                piece.Initialize(sr, shardLifetime, shardFadeDuration, generatedTex, generatedSprite, shardMat);
            }
        }

        private int ResolveFloorLayerMask()
        {
            if (shardFloorLayers.value != 0)
            {
                return shardFloorLayers.value;
            }

            int groundIdx = LayerMask.NameToLayer("Ground");
            return groundIdx >= 0 ? (1 << groundIdx) : (1 << gameObject.layer);
        }

        private Bounds GetCombinedBounds()
        {
            if (platformColliders != null && platformColliders.Length > 0 && platformColliders[0] != null)
            {
                Bounds b = platformColliders[0].bounds;
                for (int i = 1; i < platformColliders.Length; i++)
                {
                    if (platformColliders[i] != null)
                    {
                        b.Encapsulate(platformColliders[i].bounds);
                    }
                }
                return b;
            }

            return new Bounds(transform.position, Vector3.one);
        }

        private Color ResolveShardColor()
        {
            if (usePlatformRendererColor && platformRenderers != null && platformRenderers.Length > 0 && platformRenderers[0] != null)
            {
                return platformRenderers[0].color;
            }

            return customShardColor;
        }

        private static void CreateRuntimeShardSprite(out Texture2D tex, out Sprite sprite)
        {
            const int size = 8;
            tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;

            Color bright = new Color(1f, 1f, 1f, 1f);
            Color mid = new Color(0.86f, 0.96f, 1f, 0.92f);
            Color rim = new Color(0.55f, 0.82f, 0.95f, 0.95f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // 날카로운 삼각형/다이아몬드 유리 파편 모양
                    if (x + y < 2 || x + y > 12 || (x == 0 && y > 5) || (y == 0 && x > 5))
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                    else if (x == 1 || y == size - 2)
                    {
                        tex.SetPixel(x, y, bright);
                    }
                    else if (x == size - 1 || y == 0 || x == 0 || y == size - 1)
                    {
                        tex.SetPixel(x, y, rim);
                    }
                    else
                    {
                        tex.SetPixel(x, y, mid);
                    }
                }
            }

            tex.Apply();
            sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private IEnumerator BlockedShakeRoutine()
        {
            float elapsed = 0f;
            while (elapsed < blockedShakeDuration)
            {
                elapsed += Time.deltaTime;
                Vector2 offset = Random.insideUnitCircle * blockedShakeAmplitude;
                transform.position = originalPosition + new Vector3(offset.x, offset.y, 0f);
                yield return null;
            }

            transform.position = originalPosition;
            shakeCoroutine = null;
        }
    }

    public class GlassShardPiece2D : MonoBehaviour
    {
        private SpriteRenderer sr;
        private float lifetime;
        private float fadeDuration;
        private float elapsed;
        private Color startColor;
        private Texture2D ownedTexture;
        private Sprite ownedSprite;
        private PhysicsMaterial2D ownedMaterial;

        public void Initialize(SpriteRenderer renderer, float totalLifetime, float fadeOutDuration, Texture2D tex, Sprite spr, PhysicsMaterial2D mat)
        {
            sr = renderer;
            lifetime = Mathf.Max(0.1f, totalLifetime);
            fadeDuration = Mathf.Clamp(fadeOutDuration, 0f, lifetime);
            startColor = sr != null ? sr.color : Color.white;
            ownedTexture = tex;
            ownedSprite = spr;
            ownedMaterial = mat;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (sr != null && fadeDuration > 0f)
            {
                float fadeStart = lifetime - fadeDuration;
                if (elapsed >= fadeStart)
                {
                    float t = Mathf.Clamp01((elapsed - fadeStart) / fadeDuration);
                    Color c = startColor;
                    c.a = Mathf.Lerp(startColor.a, 0f, t);
                    sr.color = c;
                }
            }
        }

        private void OnDestroy()
        {
            if (ownedSprite != null)
            {
                Destroy(ownedSprite);
            }

            if (ownedTexture != null)
            {
                Destroy(ownedTexture);
            }

            if (ownedMaterial != null)
            {
                Destroy(ownedMaterial);
            }
        }
    }
}
