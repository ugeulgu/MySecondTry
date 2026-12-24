using UnityEngine;

namespace MySecondTry.Combat
{
    public class HitscanBeamEffect : MonoBehaviour
    {
        private LineRenderer lineRenderer;
        private Color baseColor;
        private float fadeDuration;
        private float elapsedTime;

        public static HitscanBeamEffect Spawn(
            Vector2 startPoint,
            Vector2 endPoint,
            Color color,
            float width,
            float duration,
            Material optionalMaterial = null,
            int sortingOrder = 20)
        {
            GameObject beamObject = new GameObject("HitscanLaserBeam");
            HitscanBeamEffect effect = beamObject.AddComponent<HitscanBeamEffect>();
            effect.Initialize(startPoint, endPoint, color, width, duration, optionalMaterial, sortingOrder);
            return effect;
        }

        private void Initialize(
            Vector2 startPoint,
            Vector2 endPoint,
            Color color,
            float width,
            float duration,
            Material optionalMaterial,
            int sortingOrder)
        {
            baseColor = color;
            fadeDuration = Mathf.Max(0.01f, duration);
            elapsedTime = 0f;

            lineRenderer = gameObject.AddComponent<LineRenderer>();
            lineRenderer.positionCount = 2;
            lineRenderer.SetPosition(0, new Vector3(startPoint.x, startPoint.y, 0f));
            lineRenderer.SetPosition(1, new Vector3(endPoint.x, endPoint.y, 0f));
            lineRenderer.startWidth = width;
            lineRenderer.endWidth = width;
            lineRenderer.useWorldSpace = true;
            lineRenderer.sortingOrder = sortingOrder;
            lineRenderer.numCapVertices = 4;

            if (optionalMaterial != null)
            {
                lineRenderer.sharedMaterial = optionalMaterial;
            }
            else
            {
                Shader defaultShader = Shader.Find("Sprites/Default");
                if (defaultShader != null)
                {
                    lineRenderer.material = new Material(defaultShader);
                }
            }

            ApplyAlpha(baseColor.a);
        }

        private void Update()
        {
            if (lineRenderer == null)
            {
                Destroy(gameObject);
                return;
            }

            elapsedTime += Time.deltaTime;
            float normalized = Mathf.Clamp01(elapsedTime / fadeDuration);
            float currentAlpha = Mathf.Lerp(baseColor.a, 0f, normalized);
            ApplyAlpha(currentAlpha);

            if (normalized >= 1f)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyAlpha(float alpha)
        {
            Color c = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            lineRenderer.startColor = c;
            lineRenderer.endColor = c;
        }
    }
}
