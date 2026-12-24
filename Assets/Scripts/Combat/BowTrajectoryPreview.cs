using System.Collections.Generic;
using UnityEngine;

namespace MySecondTry.Combat
{
    public class BowTrajectoryPreview : MonoBehaviour
    {
        [Header("데이터 및 시각 설정")]
        [Tooltip("점선 개수, 간격, 색상 등을 읽어올 BowCombatData 에셋")]
        [SerializeField] private BowCombatData combatData;

        [Tooltip("점선으로 쓸 커스텀 스프라이트 (비워두면 자동으로 흰색 동그라미 점을 생성해 사용함)")]
        [SerializeField] private Sprite customDotSprite;

        [Tooltip("점선 스프라이트의 정렬 순서 (숫자가 클수록 앞에 보임)")]
        [SerializeField] private int sortingOrder = 15;

        private readonly List<SpriteRenderer> dotPool = new List<SpriteRenderer>();
        private Transform dotContainer;
        private Sprite runtimeDotSprite;
        private Texture2D runtimeDotTexture;

        private void Awake()
        {
            dotContainer = new GameObject("BowTrajectoryDots").transform;
            if (customDotSprite == null)
            {
                CreateFallbackDotSprite();
            }
        }

        private void OnDestroy()
        {
            if (dotContainer != null)
            {
                Destroy(dotContainer.gameObject);
            }

            if (runtimeDotSprite != null)
            {
                Destroy(runtimeDotSprite);
            }

            if (runtimeDotTexture != null)
            {
                Destroy(runtimeDotTexture);
            }
        }

        public void ShowParabolic(Vector2 startPosition, Vector2 aimDirection, Transform ignoredRoot = null)
        {
            if (combatData == null)
            {
                return;
            }

            int pointCount = combatData.TrajectoryPointCount;
            EnsurePoolSize(pointCount);

            Vector2 initialVelocity = aimDirection.normalized * combatData.NormalArrowSpeed;
            Vector2 gravity = Physics2D.gravity * combatData.NormalArrowGravityScale;
            float timeStep = combatData.TrajectoryTimeStep;
            LayerMask collisionMask = combatData.TrajectoryCollisionLayers;
            float dotSize = combatData.TrajectoryDotSize;
            Color color = combatData.NormalTrajectoryColor;

            Vector2 previousPoint = startPosition;
            bool blocked = false;

            for (int i = 0; i < dotPool.Count; i++)
            {
                if (i >= pointCount || blocked)
                {
                    dotPool[i].enabled = false;
                    continue;
                }

                float t = (i + 1) * timeStep;
                Vector2 currentPoint = startPosition + initialVelocity * t + 0.5f * gravity * (t * t);

                Vector2 segment = currentPoint - previousPoint;
                float segmentDistance = segment.magnitude;
                if (segmentDistance > 0.001f && TryFindFirstValidHit(previousPoint, segment / segmentDistance, segmentDistance, collisionMask, ignoredRoot, out RaycastHit2D hit))
                {
                    PlaceDot(dotPool[i], hit.point, dotSize, color);
                    blocked = true;
                }
                else
                {
                    PlaceDot(dotPool[i], currentPoint, dotSize, color);
                }

                previousPoint = currentPoint;
            }
        }

        public void ShowStraightHitscan(Vector2 startPosition, Vector2 aimDirection, Transform ignoredRoot = null)
        {
            if (combatData == null)
            {
                return;
            }

            int pointCount = combatData.TrajectoryPointCount;
            EnsurePoolSize(pointCount);

            Vector2 dir = aimDirection.normalized;
            float maxDistance = combatData.HitscanMaxDistance;

            if (TryFindFirstValidHit(startPosition, dir, maxDistance, combatData.HitscanHitLayers, ignoredRoot, out RaycastHit2D hit))
            {
                maxDistance = hit.distance;
            }

            float dotSize = combatData.TrajectoryDotSize;
            Color color = combatData.FullChargeTrajectoryColor;
            float stepDistance = pointCount > 0 ? maxDistance / pointCount : 1f;

            for (int i = 0; i < dotPool.Count; i++)
            {
                if (i >= pointCount)
                {
                    dotPool[i].enabled = false;
                    continue;
                }

                float dist = (i + 1) * stepDistance;
                Vector2 point = startPosition + dir * dist;
                PlaceDot(dotPool[i], point, dotSize, color);
            }
        }

        public void Hide()
        {
            for (int i = 0; i < dotPool.Count; i++)
            {
                if (dotPool[i] != null)
                {
                    dotPool[i].enabled = false;
                }
            }
        }

        private void PlaceDot(SpriteRenderer dot, Vector2 worldPos, float size, Color color)
        {
            dot.enabled = true;
            dot.color = color;
            dot.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            dot.transform.localScale = new Vector3(size, size, 1f);
        }

        private void EnsurePoolSize(int requiredCount)
        {
            Sprite spriteToUse = customDotSprite != null ? customDotSprite : runtimeDotSprite;

            while (dotPool.Count < requiredCount)
            {
                GameObject dotObj = new GameObject($"TrajectoryDot_{dotPool.Count}");
                dotObj.transform.SetParent(dotContainer, false);

                SpriteRenderer sr = dotObj.AddComponent<SpriteRenderer>();
                sr.sprite = spriteToUse;
                sr.sortingOrder = sortingOrder;
                sr.enabled = false;

                dotPool.Add(sr);
            }
        }

        private static bool TryFindFirstValidHit(
            Vector2 origin,
            Vector2 direction,
            float distance,
            LayerMask mask,
            Transform ignoredRoot,
            out RaycastHit2D validHit)
        {
            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, distance, mask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger)
                {
                    continue;
                }

                if (ignoredRoot != null && col.transform.IsChildOf(ignoredRoot))
                {
                    continue;
                }

                validHit = hits[i];
                return true;
            }

            validHit = default;
            return false;
        }

        private void CreateFallbackDotSprite()
        {
            const int size = 16;
            runtimeDotTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float radius = size * 0.45f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = dist <= radius ? 1f : 0f;
                    runtimeDotTexture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            runtimeDotTexture.Apply();
            runtimeDotSprite = Sprite.Create(
                runtimeDotTexture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                size
            );
        }
    }
}
