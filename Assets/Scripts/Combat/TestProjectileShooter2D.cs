using UnityEngine;

namespace MySecondTry.Combat
{
    public class TestProjectileShooter2D : MonoBehaviour
    {
        [Header("Test Shooter Settings")]
        [Tooltip("발사할 투사체 프리팹 (비워두면 기본 원형 테스트 투사체를 런타임에서 자동 생성합니다)")]
        [SerializeField] private EnemyProjectile2D projectilePrefab;

        [Tooltip("투사체 발사 간격(초)")]
        [Min(0.2f)]
        [SerializeField] private float fireInterval = 2.0f;

        [Tooltip("투사체 비행 속도")]
        [Min(1f)]
        [SerializeField] private float projectileSpeed = 8.5f;

        [Tooltip("투사체 기본 데미지")]
        [Min(0f)]
        [SerializeField] private float projectileDamage = 10f;

        [Tooltip("체크하면 씬의 플레이어를 향해 자동으로 조준해 발사합니다 (해제 시 고정 방향 발사)")]
        [SerializeField] private bool aimAtPlayer = true;

        [Tooltip("플레이어 자동 조준이 꺼져 있을 때의 고정 발사 방향")]
        [SerializeField] private Vector2 fixedFireDirection = Vector2.left;

        [Tooltip("발사 위치 오프셋")]
        [SerializeField] private Vector2 muzzleOffset = Vector2.zero;

        [Header("Auto-Generated Visual (When Prefab is Empty)")]
        [Tooltip("프리팹이 비어 있을 때 자동 생성할 테스트 투사체 크기")]
        [Min(0.1f)]
        [SerializeField] private float defaultProjectileRadius = 0.22f;

        [Tooltip("자동 생성 투사체의 Sorting Order")]
        [SerializeField] private int projectileSortingOrder = 15;

        private float fireTimer;
        private Transform playerTransform;
        private Sprite runtimeCircleSprite;
        private Texture2D runtimeCircleTexture;

        private void Awake()
        {
            fireTimer = fireInterval * 0.5f;
        }

        private void OnDestroy()
        {
            if (runtimeCircleSprite != null)
            {
                Destroy(runtimeCircleSprite);
            }

            if (runtimeCircleTexture != null)
            {
                Destroy(runtimeCircleTexture);
            }
        }

        private void Update()
        {
            fireTimer -= Time.deltaTime;
            if (fireTimer > 0f)
            {
                return;
            }

            fireTimer = fireInterval;
            FireProjectile();
        }

        private void FireProjectile()
        {
            Vector3 spawnPos = transform.position + (Vector3)muzzleOffset;
            Vector2 dir = ResolveFireDirection(spawnPos);

            EnemyProjectile2D proj;
            if (projectilePrefab != null)
            {
                proj = Instantiate(projectilePrefab, spawnPos, Quaternion.identity);
            }
            else
            {
                proj = CreateDefaultRuntimeProjectile(spawnPos);
            }

            proj.Initialize(dir, projectileSpeed, projectileDamage, transform);
        }

        private Vector2 ResolveFireDirection(Vector3 spawnPos)
        {
            if (aimAtPlayer)
            {
                if (playerTransform == null)
                {
                    Player.PlayerMotor2D player = FindFirstObjectByType<Player.PlayerMotor2D>();
                    if (player != null)
                    {
                        playerTransform = player.transform;
                    }
                }

                if (playerTransform != null)
                {
                    Vector2 toPlayer = (Vector2)(playerTransform.position - spawnPos);
                    if (toPlayer.sqrMagnitude > 0.001f)
                    {
                        return toPlayer.normalized;
                    }
                }
            }

            return fixedFireDirection.sqrMagnitude > 0.001f ? fixedFireDirection.normalized : Vector2.left;
        }

        private EnemyProjectile2D CreateDefaultRuntimeProjectile(Vector3 spawnPos)
        {
            EnsureCircleSprite();

            GameObject obj = new GameObject("TestEnemyProjectile");
            obj.transform.position = spawnPos;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = runtimeCircleSprite;
            sr.sortingOrder = projectileSortingOrder;

            float diameter = defaultProjectileRadius * 2f;
            obj.transform.localScale = new Vector3(diameter, diameter, 1f);

            CircleCollider2D col = obj.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
            col.isTrigger = true;

            Rigidbody2D rb = obj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            return obj.AddComponent<EnemyProjectile2D>();
        }

        private void EnsureCircleSprite()
        {
            if (runtimeCircleSprite != null)
            {
                return;
            }

            const int size = 16;
            runtimeCircleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            runtimeCircleTexture.filterMode = FilterMode.Point;

            float center = (size - 1) * 0.5f;
            float rOuter = size * 0.48f;
            float rInner = size * 0.34f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    if (dist <= rInner)
                    {
                        runtimeCircleTexture.SetPixel(x, y, Color.white);
                    }
                    else if (dist <= rOuter)
                    {
                        runtimeCircleTexture.SetPixel(x, y, new Color(0.15f, 0.15f, 0.15f, 1f));
                    }
                    else
                    {
                        runtimeCircleTexture.SetPixel(x, y, Color.clear);
                    }
                }
            }

            runtimeCircleTexture.Apply();
            runtimeCircleSprite = Sprite.Create(
                runtimeCircleTexture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size
            );
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = transform.position + (Vector3)muzzleOffset;
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(origin, 0.25f);
            Vector2 dir = fixedFireDirection.sqrMagnitude > 0.001f ? fixedFireDirection.normalized : Vector2.left;
            Gizmos.DrawLine(origin, origin + (Vector3)(dir * 1.5f));
        }
    }
}
