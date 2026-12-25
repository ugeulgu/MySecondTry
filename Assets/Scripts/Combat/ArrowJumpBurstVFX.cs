using UnityEngine;

namespace MySecondTry.Combat
{
    public class ArrowJumpBurstVFX : MonoBehaviour
    {
        private const int RingSegments = 24;

        private struct SparkParticle
        {
            public SpriteRenderer renderer;
            public Vector2 velocity;
            public float startScale;
        }

        private LineRenderer ringRenderer;
        private LineRenderer flashRenderer;
        private SparkParticle[] sparks;
        private Texture2D pixelTexture;
        private Sprite pixelSprite;
        private Material sharedLineMaterial;

        private float duration;
        private float elapsed;
        private float maxRadiusX;
        private float maxRadiusY;
        private Color ringColor;
        private Color flashColor;

        public static ArrowJumpBurstVFX Spawn(Vector2 position, BowCombatData data)
        {
            GameObject obj = new GameObject("ArrowJumpRecoilVFX");
            obj.transform.position = new Vector3(position.x, position.y, 0f);
            ArrowJumpBurstVFX vfx = obj.AddComponent<ArrowJumpBurstVFX>();
            vfx.Initialize(data);
            return vfx;
        }

        private void Initialize(BowCombatData data)
        {
            duration = data != null ? data.ArrowJumpVfxDuration : 0.24f;
            maxRadiusX = data != null ? data.ArrowJumpRingRadiusX : 1.15f;
            maxRadiusY = data != null ? data.ArrowJumpRingRadiusY : 0.26f;
            ringColor = data != null ? data.ArrowJumpRingColor : new Color(1f, 0.96f, 0.86f, 0.92f);
            flashColor = data != null ? data.ArrowJumpFlashColor : new Color(1f, 0.84f, 0.4f, 1f);
            int sparkCount = data != null ? data.ArrowJumpSparkCount : 6;

            Shader spriteShader = Shader.Find("Sprites/Default");
            if (spriteShader != null)
            {
                sharedLineMaterial = new Material(spriteShader);
            }

            CreateShockwaveRing();
            CreateDownwardFlash();
            CreatePixelSparks(sparkCount);

            UpdateVisuals(0f);
        }

        private void OnDestroy()
        {
            if (pixelSprite != null) Destroy(pixelSprite);
            if (pixelTexture != null) Destroy(pixelTexture);
            if (sharedLineMaterial != null) Destroy(sharedLineMaterial);
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
            UpdateVisuals(t);

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void UpdateVisuals(float t)
        {
            float easeOut = 1f - (1f - t) * (1f - t);

            // 1. 납작한 타원형 바람 충격파 링
            if (ringRenderer != null)
            {
                float rx = Mathf.Lerp(maxRadiusX * 0.22f, maxRadiusX, easeOut);
                float ry = Mathf.Lerp(maxRadiusY * 0.35f, maxRadiusY, easeOut);

                for (int i = 0; i < RingSegments; i++)
                {
                    float angle = (i / (float)RingSegments) * Mathf.PI * 2f;
                    float x = Mathf.Cos(angle) * rx;
                    float y = Mathf.Sin(angle) * ry;
                    ringRenderer.SetPosition(i, new Vector3(x, y, 0f));
                }

                float width = Mathf.Lerp(0.09f, 0.015f, t);
                ringRenderer.startWidth = width;
                ringRenderer.endWidth = width;

                Color c = new Color(ringColor.r, ringColor.g, ringColor.b, ringColor.a * (1f - t));
                ringRenderer.startColor = c;
                ringRenderer.endColor = c;
            }

            // 2. 아래 방향 화살 발사 V자 섬광 (초반 45% 동안 강렬하게 번쩍!)
            if (flashRenderer != null)
            {
                float flashT = Mathf.Clamp01(t / 0.45f);
                if (flashT >= 1f)
                {
                    flashRenderer.enabled = false;
                }
                else
                {
                    float spreadX = Mathf.Lerp(0.18f, 0.42f, flashT);
                    float lengthY = Mathf.Lerp(0.18f, 0.65f, flashT);
                    flashRenderer.SetPosition(0, new Vector3(-spreadX, -0.05f, 0f));
                    flashRenderer.SetPosition(1, new Vector3(0f, -lengthY, 0f));
                    flashRenderer.SetPosition(2, new Vector3(spreadX, -0.05f, 0f));

                    float fWidth = Mathf.Lerp(0.09f, 0.02f, flashT);
                    flashRenderer.startWidth = fWidth;
                    flashRenderer.endWidth = fWidth;

                    Color fc = new Color(flashColor.r, flashColor.g, flashColor.b, flashColor.a * (1f - flashT));
                    flashRenderer.startColor = fc;
                    flashRenderer.endColor = fc;
                }
            }

            // 3. 좌우로 톡 튀는 도트 바람/깃털 티끌
            if (sparks != null)
            {
                float dt = Time.deltaTime;
                for (int i = 0; i < sparks.Length; i++)
                {
                    SparkParticle sp = sparks[i];
                    if (sp.renderer == null) continue;

                    sp.renderer.transform.localPosition += (Vector3)(sp.velocity * dt);
                    sp.velocity = Vector2.Lerp(sp.velocity, Vector2.zero, 6f * dt);
                    sparks[i] = sp;

                    float scale = Mathf.Lerp(sp.startScale, 0.02f, t);
                    sp.renderer.transform.localScale = new Vector3(scale, scale, 1f);
                    sp.renderer.color = new Color(ringColor.r, ringColor.g, ringColor.b, ringColor.a * (1f - t));
                }
            }
        }

        private void CreateShockwaveRing()
        {
            GameObject ringObj = new GameObject("RecoilRing");
            ringObj.transform.SetParent(transform, false);

            ringRenderer = ringObj.AddComponent<LineRenderer>();
            ringRenderer.useWorldSpace = false;
            ringRenderer.loop = true;
            ringRenderer.positionCount = RingSegments;
            ringRenderer.sortingOrder = 18;
            if (sharedLineMaterial != null) ringRenderer.sharedMaterial = sharedLineMaterial;
        }

        private void CreateDownwardFlash()
        {
            GameObject flashObj = new GameObject("DownwardFlash");
            flashObj.transform.SetParent(transform, false);

            flashRenderer = flashObj.AddComponent<LineRenderer>();
            flashRenderer.useWorldSpace = false;
            flashRenderer.loop = false;
            flashRenderer.positionCount = 3;
            flashRenderer.sortingOrder = 19;
            flashRenderer.numCapVertices = 2;
            if (sharedLineMaterial != null) flashRenderer.sharedMaterial = sharedLineMaterial;
        }

        private void CreatePixelSparks(int count)
        {
            if (count <= 0)
            {
                return;
            }

            pixelTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            pixelTexture.filterMode = FilterMode.Point;
            pixelTexture.SetPixel(0, 0, Color.white);
            pixelTexture.Apply();

            pixelSprite = Sprite.Create(pixelTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

            sparks = new SparkParticle[count];
            for (int i = 0; i < count; i++)
            {
                GameObject sparkObj = new GameObject($"Spark_{i}");
                sparkObj.transform.SetParent(transform, false);

                float side = (i % 2 == 0) ? -1f : 1f;
                float spreadX = side * Random.Range(2.4f, 4.8f);
                float spreadY = Random.Range(-1.8f, 0.4f);

                SpriteRenderer sr = sparkObj.AddComponent<SpriteRenderer>();
                sr.sprite = pixelSprite;
                sr.sortingOrder = 19;

                float startScale = Random.Range(0.07f, 0.12f);
                sparkObj.transform.localPosition = new Vector3(side * Random.Range(0.05f, 0.2f), 0f, 0f);
                sparkObj.transform.localScale = new Vector3(startScale, startScale, 1f);

                sparks[i] = new SparkParticle
                {
                    renderer = sr,
                    velocity = new Vector2(spreadX, spreadY),
                    startScale = startScale
                };
            }
        }
    }
}
