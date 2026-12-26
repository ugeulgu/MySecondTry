using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Core;

namespace MySecondTry.Player
{
    public class PlayerInteractor2D : MonoBehaviour
    {
        [Header("References (Auto-Found if Empty)")]
        [Tooltip("상호작용(Z) 입력을 받을 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Header("Interaction Detection")]
        [Tooltip("플레이어 주변에서 상호작용 대상을 찾을 반경 (표지판/아이템 트리거와 겹칠 때 가장 가까운 대상을 자동 선택)")]
        [Min(0.2f)]
        [SerializeField] private float interactRadius = 1.6f;

        [Tooltip("상호작용 대상을 감지할 레이어")]
        [SerializeField] private LayerMask interactableLayers = ~0;

        [Header("Focus Indicator (White Circle)")]
        [Tooltip("체크하면 상호작용 가능한 가장 가까운 오브젝트 위에 흰색 동그라미 표시기를 띄웁니다")]
        [SerializeField] private bool showFocusIndicator = true;

        [Tooltip("직접 만든 [Z] 아이콘 스프라이트 (비워두면 깔끔한 흰색 도트 동그라미를 자동 생성합니다)")]
        [SerializeField] private Sprite customIndicatorSprite;

        [Tooltip("대상 오브젝트 중심 기준 동그라미가 뜰 위치 오프셋")]
        [SerializeField] private Vector2 indicatorOffset = new Vector2(0f, 1.05f);

        [Tooltip("자동 생성 흰색 동그라미 크기")]
        [Min(0.05f)]
        [SerializeField] private float indicatorSize = 0.28f;

        [Tooltip("동그라미 색상 (기본 흰색)")]
        [SerializeField] private Color indicatorColor = Color.white;

        [Tooltip("동그라미가 위아래로 살짝 둥둥 뜨는 진폭 (0이면 고정)")]
        [Min(0f)]
        [SerializeField] private float bobAmplitude = 0.06f;

        [Tooltip("둥둥 뜨는 속도")]
        [Min(0f)]
        [SerializeField] private float bobSpeed = 4.5f;

        [Tooltip("동그라미 렌더링 순서 (오브젝트보다 앞에 보이도록 높게 설정)")]
        [SerializeField] private int indicatorSortingOrder = 45;

        private readonly List<IInteractable> candidates = new List<IInteractable>();
        private IInteractable currentFocused;

        private GameObject indicatorObject;
        private SpriteRenderer indicatorRenderer;
        private Sprite runtimeCircleSprite;
        private Texture2D runtimeCircleTexture;

        public IInteractable CurrentFocused => currentFocused;

        private void Awake()
        {
            if (inputReader == null)
            {
                inputReader = GetComponent<PlayerInputReader>();
            }

            CreateIndicatorVisual();
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnInteractPressed += HandleInteractPressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnInteractPressed -= HandleInteractPressed;
            }

            ClearFocus();
        }

        private void OnDestroy()
        {
            if (indicatorObject != null)
            {
                Destroy(indicatorObject);
            }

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
            UpdateNearestInteractable();
            UpdateIndicatorVisual();
        }

        private void HandleInteractPressed()
        {
            if (IsAlive(currentFocused) && currentFocused.CanInteract)
            {
                currentFocused.OnInteract(gameObject);
            }
        }

        private void UpdateNearestInteractable()
        {
            candidates.Clear();
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, interactRadius, interactableLayers);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IInteractable interactable = col.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract && !candidates.Contains(interactable))
                {
                    candidates.Add(interactable);
                }
            }

            IInteractable nearest = null;
            float bestDistSq = float.MaxValue;
            Vector2 playerPos = transform.position;

            for (int i = 0; i < candidates.Count; i++)
            {
                IInteractable item = candidates[i];
                Transform t = item.InteractTransform;
                if (t == null)
                {
                    continue;
                }

                float distSq = ((Vector2)t.position - playerPos).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    nearest = item;
                }
            }

            if (!IsAlive(currentFocused))
            {
                currentFocused = null;
            }

            if (nearest != currentFocused)
            {
                if (IsAlive(currentFocused))
                {
                    currentFocused.SetInteractFocused(false);
                }
                currentFocused = nearest;
                if (IsAlive(currentFocused))
                {
                    currentFocused.SetInteractFocused(true);
                }
            }
        }

        private void ClearFocus()
        {
            if (IsAlive(currentFocused))
            {
                currentFocused.SetInteractFocused(false);
            }
            currentFocused = null;

            if (indicatorObject != null)
            {
                indicatorObject.SetActive(false);
            }
        }

        private void UpdateIndicatorVisual()
        {
            if (indicatorObject == null)
            {
                return;
            }

            bool shouldShow = showFocusIndicator
                && IsAlive(currentFocused)
                && currentFocused.CanInteract
                && currentFocused.InteractTransform != null;

            if (indicatorObject.activeSelf != shouldShow)
            {
                indicatorObject.SetActive(shouldShow);
            }

            if (!shouldShow)
            {
                return;
            }

            float bobY = bobAmplitude > 0f ? Mathf.Sin(Time.time * bobSpeed) * bobAmplitude : 0f;
            Vector3 targetPos = currentFocused.InteractTransform.position;
            indicatorObject.transform.position = new Vector3(
                targetPos.x + indicatorOffset.x,
                targetPos.y + indicatorOffset.y + bobY,
                0f
            );

            if (indicatorRenderer != null)
            {
                indicatorRenderer.color = indicatorColor;
                indicatorRenderer.sortingOrder = indicatorSortingOrder;
            }
        }

        private void CreateIndicatorVisual()
        {
            indicatorObject = new GameObject("InteractFocusIndicator");
            indicatorRenderer = indicatorObject.AddComponent<SpriteRenderer>();
            indicatorRenderer.sortingOrder = indicatorSortingOrder;
            indicatorRenderer.color = indicatorColor;

            if (customIndicatorSprite != null)
            {
                indicatorRenderer.sprite = customIndicatorSprite;
            }
            else
            {
                EnsureRuntimeCircleSprite();
                indicatorRenderer.sprite = runtimeCircleSprite;
                indicatorObject.transform.localScale = new Vector3(indicatorSize, indicatorSize, 1f);
            }

            indicatorObject.SetActive(false);
        }

        private void EnsureRuntimeCircleSprite()
        {
            if (runtimeCircleSprite != null)
            {
                return;
            }

            const int size = 16;
            runtimeCircleTexture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            runtimeCircleTexture.filterMode = FilterMode.Point;

            float center = (size - 1) * 0.5f;
            float rOuter = size * 0.46f;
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
                        runtimeCircleTexture.SetPixel(x, y, new Color(0.08f, 0.08f, 0.1f, 1f));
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

        private static bool IsAlive(IInteractable interactable)
        {
            if (interactable == null)
            {
                return false;
            }

            if (interactable is UnityEngine.Object unityObj)
            {
                return unityObj != null;
            }

            return true;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.55f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, interactRadius);
        }
    }
}
