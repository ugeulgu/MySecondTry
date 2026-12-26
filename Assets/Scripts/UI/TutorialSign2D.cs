using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MySecondTry.Core;
using MySecondTry.Player;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MySecondTry.UI
{
    [RequireComponent(typeof(Collider2D))]
    public class TutorialSign2D : MonoBehaviour, IInteractable
    {
        [Header("Interaction Mode")]
        [Tooltip("체크하면 다가가서 Z 키를 눌러야 텍스트박스가 열립니다 (다시 Z를 누르거나 멀어지면 닫힘). 해제 시 다가갈 때 자동 열림")]
        [SerializeField] private bool requireInteractKey = true;

        [Tooltip("다가갔을 때 표시할 [Z] 안내 아이콘 오브젝트 (선택 사항 - 비워둬도 정상 동작함)")]
        [SerializeField] private GameObject interactPromptObject;

        [Header("First-Sign Key Hint (Optional)")]
        [Tooltip("체크하면 표지판에 다가갔을 때(읽기 전) 작은 안내 문구(예: [Z] 상호작용)를 함께 띄웁니다 — 첫 표지판에만 켜두세요!")]
        [SerializeField] private bool showInteractKeyHint = false;

        [Tooltip("표지판에 다가갔을 때 작게 띄울 키 안내 문구")]
        [SerializeField] private string interactKeyHintText = "[Z] 상호작용";

        [Tooltip("작은 키 안내 문구의 글자 크기")]
        [Min(6f)]
        [SerializeField] private float interactHintFontSize = 16f;

        [Tooltip("표지판 중심 기준 작은 키 안내 문구가 뜰 위치 오프셋 (월드 좌표)")]
        [SerializeField] private Vector2 interactHintOffset = new Vector2(0f, 1.45f);

        [Tooltip("작은 키 안내 문구 색상")]
        [SerializeField] private Color interactHintColor = new Color(1f, 0.96f, 0.78f, 1f);

        [Header("Sign Content")]
        [Tooltip("플레이어가 다가왔을 때 텍스트박스 안에 표시할 안내 문구 (줄바꿈 및 <color=#FFD54F>강조</color> 지원)")]
        [TextArea(2, 6)]
        [SerializeField] private string signText = "A / D : 이동\nSpace : 점프";

        [Tooltip("표시할 TMP 폰트 에셋 (한글 도트 폰트 SDF를 넣으면 한글이 선명하게 표시됩니다)")]
        [SerializeField] private TMP_FontAsset customFont;

        [Tooltip("글자 크기")]
        [Min(4f)]
        [SerializeField] private float fontSize = 24f;

        [Tooltip("글자 기본 색상")]
        [SerializeField] private Color textColor = Color.white;

        [Tooltip("글자 정렬 방식")]
        [SerializeField] private TextAlignmentOptions textAlignment = TextAlignmentOptions.Center;

        [Header("Textbox Sprite & Layout")]
        [Tooltip("직접 찍은 텍스트박스 도트 스프라이트 (비워두면 깔끔한 임시 어두운 박스로 표시됨)")]
        [SerializeField] private Sprite textboxBackgroundSprite;

        [Tooltip("스프라이트 표시 방식 (Simple: 원본 비율 / Sliced: 9슬라이스 테두리 유지하며 크기 조절)")]
        [SerializeField] private Image.Type backgroundImageType = Image.Type.Simple;

        [Tooltip("도트 스프라이트가 들어갔을 때의 색상 틴트 (흰색 = 원본 도트 색 그대로)")]
        [SerializeField] private Color spriteTintColor = Color.white;

        [Tooltip("도트 스프라이트가 비어있을 때 사용할 임시 배경 박스 색상")]
        [SerializeField] private Color fallbackBoxColor = new Color(0.08f, 0.09f, 0.14f, 0.88f);

        [Tooltip("표지판 중심 기준 텍스트박스가 뜰 위치 오프셋 (월드 좌표)")]
        [SerializeField] private Vector2 popupOffset = new Vector2(0f, 1.85f);

        [Tooltip("텍스트박스 내부 UI 크기 (가로, 세로 픽셀)")]
        [SerializeField] private Vector2 boxSize = new Vector2(360f, 110f);

        [Tooltip("월드 공간 캔버스 크기 배율 (0.01이면 360px = 3.6유닛)")]
        [Min(0.001f)]
        [SerializeField] private float worldScale = 0.01f;

        [Tooltip("텍스트박스 테두리 안쪽 여백 (X=왼쪽, Y=아래, Z=오른쪽, W=위) — 글자가 테두리에 안 겹치게 조절")]
        [SerializeField] private Vector4 textPadding = new Vector4(24f, 16f, 24f, 16f);

        [Tooltip("텍스트박스 렌더링 순서 (캐릭터보다 앞에 보이도록 높게 설정)")]
        [SerializeField] private int sortingOrder = 50;

        [Header("Fade & Pop Animation")]
        [Tooltip("플레이어가 다가가거나 멀어질 때 투명도가 바뀌는 속도")]
        [Min(1f)]
        [SerializeField] private float fadeSpeed = 10f;

        [Tooltip("텍스트박스가 나타날 때 아래에서 위로 살짝 떠오르는 거리")]
        [Min(0f)]
        [SerializeField] private float popRiseDistance = 0.18f;

        [Header("Camera Zoom On Approach")]
        [Tooltip("체크하면 플레이어가 표지판 범위 안에 들어올 때 카메라가 부드럽게 줌인됩니다")]
        [SerializeField] private bool zoomCameraOnApproach = true;

        [Tooltip("줌인 배율 (0.78 = 기본 시야의 78%로 확대, 숫자가 작을수록 더 크게 확대됨)")]
        [Range(0.4f, 1.0f)]
        [SerializeField] private float cameraZoomFactor = 0.78f;

        [Tooltip("카메라 줌인/줌아웃이 전환되는 부드러움 속도")]
        [Min(0.5f)]
        [SerializeField] private float cameraZoomSmoothSpeed = 5f;

        [Header("UI References (Auto-Created via Context Menu)")]
        [Tooltip("월드 스페이스 팝업 캔버스")]
        [SerializeField] private Canvas popupCanvas;

        [Tooltip("페이드 인/아웃용 CanvasGroup")]
        [SerializeField] private CanvasGroup canvasGroup;

        [Tooltip("텍스트박스 배경 Image")]
        [SerializeField] private Image backgroundImage;

        [Tooltip("안내 문구를 표시하는 TMP_Text")]
        [SerializeField] private TMP_Text bodyText;

        private bool isPlayerInRange;
        private bool isReading;
        private float currentVisibility;
        private CameraFollow2D cachedCameraFollow;
        private PlayerInputReader fallbackInputReader;
        private bool managedByInteractor;
        private Canvas hintCanvas;
        private TMP_Text hintText;

        public bool CanInteract => requireInteractKey;
        public Transform InteractTransform => transform;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            EnsureUIHierarchy();
            ApplyVisualSettings();

            currentVisibility = 0f;
            isReading = false;
            ApplyVisibilityImmediate(0f);
            UpdatePromptVisual();
        }

        private void OnDisable()
        {
            UnsubscribeFallbackInput();
            if (isReading || isPlayerInRange)
            {
                isPlayerInRange = false;
                isReading = false;
                cachedCameraFollow?.ClearZoomOverride(this, cameraZoomSmoothSpeed);
            }
            UpdatePromptVisual();
        }

        private void Update()
        {
            bool shouldShow = requireInteractKey ? (isPlayerInRange && isReading) : isPlayerInRange;
            float target = shouldShow ? 1f : 0f;
            if (Mathf.Approximately(currentVisibility, target))
            {
                return;
            }

            currentVisibility = Mathf.MoveTowards(currentVisibility, target, fadeSpeed * Time.deltaTime);
            ApplyVisibilityImmediate(currentVisibility);
        }

        public void OnInteract(GameObject interactor)
        {
            if (!requireInteractKey)
            {
                return;
            }

            SetReadingState(!isReading);
        }

        public void SetInteractFocused(bool isFocused)
        {
            managedByInteractor = true;
            isPlayerInRange = isFocused;
            if (!isFocused && isReading)
            {
                SetReadingState(false);
            }
            else
            {
                UpdatePromptVisual();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            PlayerMotor2D player = other.GetComponentInParent<PlayerMotor2D>();
            if (player == null)
            {
                return;
            }

            isPlayerInRange = true;

            if (!requireInteractKey)
            {
                SetReadingState(true);
                return;
            }

            // PlayerInteractor2D가 아직 안 붙어있어도 Z 키가 바로 동작하도록 폴백 구독
            if (player.GetComponent<PlayerInteractor2D>() == null)
            {
                managedByInteractor = false;
                SubscribeFallbackInput(player.GetComponent<PlayerInputReader>());
            }

            UpdatePromptVisual();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other == null)
            {
                return;
            }

            if (other.GetComponentInParent<PlayerMotor2D>() != null)
            {
                isPlayerInRange = false;
                UnsubscribeFallbackInput();
                SetReadingState(false);
            }
        }

        private void SetReadingState(bool reading)
        {
            if (isReading == reading)
            {
                UpdatePromptVisual();
                return;
            }

            isReading = reading;
            if (isReading)
            {
                if (zoomCameraOnApproach)
                {
                    ResolveCameraFollow()?.SetZoomFactorOverride(this, cameraZoomFactor, cameraZoomSmoothSpeed);
                }
            }
            else
            {
                cachedCameraFollow?.ClearZoomOverride(this, cameraZoomSmoothSpeed);
            }

            UpdatePromptVisual();
        }

        private void UpdatePromptVisual()
        {
            bool showPrompt = requireInteractKey && isPlayerInRange && !isReading;

            if (interactPromptObject != null && interactPromptObject.activeSelf != showPrompt)
            {
                interactPromptObject.SetActive(showPrompt);
            }

            if (showInteractKeyHint)
            {
                EnsureHintVisual();
                if (hintCanvas != null && hintCanvas.gameObject.activeSelf != showPrompt)
                {
                    hintCanvas.gameObject.SetActive(showPrompt);
                }
            }
            else if (hintCanvas != null && hintCanvas.gameObject.activeSelf)
            {
                hintCanvas.gameObject.SetActive(false);
            }
        }

        private void EnsureHintVisual()
        {
            if (hintCanvas == null)
            {
                Transform existing = transform.Find("InteractHintCanvas");
                if (existing != null)
                {
                    hintCanvas = existing.GetComponent<Canvas>();
                    hintText = existing.GetComponentInChildren<TMP_Text>();
                }
            }

            if (hintCanvas == null)
            {
                GameObject canvasObj = new GameObject("InteractHintCanvas", typeof(RectTransform), typeof(Canvas));
                canvasObj.transform.SetParent(transform, false);
                hintCanvas = canvasObj.GetComponent<Canvas>();
                hintCanvas.renderMode = RenderMode.WorldSpace;

                GameObject textObj = new GameObject("HintText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textObj.transform.SetParent(canvasObj.transform, false);
                hintText = textObj.GetComponent<TextMeshProUGUI>();
                hintText.raycastTarget = false;
            }

            hintCanvas.sortingOrder = sortingOrder;

            RectTransform canvasRect = hintCanvas.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(260f, 44f);
            Vector3 parentScale = transform.lossyScale;
            float invX = Mathf.Abs(parentScale.x) > 0.0001f ? 1f / parentScale.x : 1f;
            float invY = Mathf.Abs(parentScale.y) > 0.0001f ? 1f / parentScale.y : 1f;
            canvasRect.localScale = new Vector3(worldScale * invX, worldScale * invY, 1f);
            canvasRect.localPosition = new Vector3(interactHintOffset.x * invX, interactHintOffset.y * invY, 0f);

            if (hintText != null)
            {
                RectTransform textRect = hintText.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = Vector2.zero;
                textRect.offsetMax = Vector2.zero;

                if (customFont != null)
                {
                    hintText.font = customFont;
                }

                hintText.text = interactKeyHintText;
                hintText.fontSize = interactHintFontSize;
                hintText.color = interactHintColor;
                hintText.alignment = TextAlignmentOptions.Center;
                hintText.textWrappingMode = TextWrappingModes.NoWrap;
            }
        }

        private void SubscribeFallbackInput(PlayerInputReader reader)
        {
            if (reader == null || fallbackInputReader == reader)
            {
                return;
            }

            UnsubscribeFallbackInput();
            fallbackInputReader = reader;
            fallbackInputReader.OnInteractPressed += HandleFallbackInteractPressed;
        }

        private void UnsubscribeFallbackInput()
        {
            if (fallbackInputReader != null)
            {
                fallbackInputReader.OnInteractPressed -= HandleFallbackInteractPressed;
                fallbackInputReader = null;
            }
        }

        private void HandleFallbackInteractPressed()
        {
            if (!managedByInteractor && isPlayerInRange)
            {
                OnInteract(fallbackInputReader != null ? fallbackInputReader.gameObject : null);
            }
        }

        private CameraFollow2D ResolveCameraFollow()
        {
            if (cachedCameraFollow != null)
            {
                return cachedCameraFollow;
            }

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                cachedCameraFollow = mainCam.GetComponent<CameraFollow2D>();
            }

            if (cachedCameraFollow == null)
            {
                cachedCameraFollow = FindFirstObjectByType<CameraFollow2D>();
            }

            return cachedCameraFollow;
        }

        private void ApplyVisibilityImmediate(float t)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = t;
            }

            if (popupCanvas != null)
            {
                bool shouldBeActive = t > 0.001f;
                if (popupCanvas.gameObject.activeSelf != shouldBeActive)
                {
                    popupCanvas.gameObject.SetActive(shouldBeActive);
                }

                Vector3 parentScale = transform.lossyScale;
                float invX = Mathf.Abs(parentScale.x) > 0.0001f ? 1f / parentScale.x : 1f;
                float invY = Mathf.Abs(parentScale.y) > 0.0001f ? 1f / parentScale.y : 1f;
                float easedY = Mathf.Lerp(-popRiseDistance, 0f, t);
                popupCanvas.transform.localPosition = new Vector3(popupOffset.x * invX, (popupOffset.y + easedY) * invY, 0f);
            }
        }

        public void SetSignText(string newText)
        {
            signText = newText;
            if (bodyText != null)
            {
                bodyText.text = signText;
            }
        }

        [ContextMenu("Auto-Build Textbox UI")]
        public void AutoBuildTextboxUI()
        {
            EnsureUIHierarchy();
            ApplyVisualSettings();

#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                if (popupCanvas != null)
                {
                    popupCanvas.gameObject.SetActive(true);
                    popupCanvas.transform.localPosition = new Vector3(popupOffset.x, popupOffset.y, 0f);
                }
                if (canvasGroup != null)
                {
                    canvasGroup.alpha = 1f;
                }
                EditorUtility.SetDirty(this);
            }
#endif
        }

        private void EnsureUIHierarchy()
        {
            if (popupCanvas == null)
            {
                Transform existing = transform.Find("PopupCanvas");
                if (existing != null)
                {
                    popupCanvas = existing.GetComponent<Canvas>();
                }
            }

            if (popupCanvas == null)
            {
                GameObject canvasObj = new GameObject("PopupCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
                canvasObj.transform.SetParent(transform, false);
                popupCanvas = canvasObj.GetComponent<Canvas>();
                canvasGroup = canvasObj.GetComponent<CanvasGroup>();
            }

            popupCanvas.renderMode = RenderMode.WorldSpace;
            popupCanvas.sortingOrder = sortingOrder;

            if (canvasGroup == null)
            {
                canvasGroup = popupCanvas.GetComponent<CanvasGroup>();
                if (canvasGroup == null)
                {
                    canvasGroup = popupCanvas.gameObject.AddComponent<CanvasGroup>();
                }
            }

            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            if (backgroundImage == null)
            {
                Transform existingBg = popupCanvas.transform.Find("TextboxBackground");
                if (existingBg != null)
                {
                    backgroundImage = existingBg.GetComponent<Image>();
                }
            }

            if (backgroundImage == null)
            {
                GameObject bgObj = new GameObject("TextboxBackground", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(popupCanvas.transform, false);
                backgroundImage = bgObj.GetComponent<Image>();
            }

            backgroundImage.raycastTarget = false;

            if (bodyText == null)
            {
                Transform existingText = backgroundImage.transform.Find("SignText");
                if (existingText != null)
                {
                    bodyText = existingText.GetComponent<TMP_Text>();
                }
            }

            if (bodyText == null)
            {
                GameObject textObj = new GameObject("SignText", typeof(RectTransform), typeof(TextMeshProUGUI));
                textObj.transform.SetParent(backgroundImage.transform, false);
                bodyText = textObj.GetComponent<TextMeshProUGUI>();
            }

            bodyText.raycastTarget = false;
        }

        private void ApplyVisualSettings()
        {
            if (popupCanvas == null)
            {
                return;
            }

            popupCanvas.sortingOrder = sortingOrder;

            RectTransform canvasRect = popupCanvas.GetComponent<RectTransform>();
            canvasRect.sizeDelta = boxSize;

            // 부모 오브젝트의 Scale이 비대칭(예: 가로로 늘림)이어도 텍스트박스가 찌그러지지 않게 자동 보정
            Vector3 parentScale = transform.lossyScale;
            float invX = Mathf.Abs(parentScale.x) > 0.0001f ? 1f / parentScale.x : 1f;
            float invY = Mathf.Abs(parentScale.y) > 0.0001f ? 1f / parentScale.y : 1f;
            canvasRect.localScale = new Vector3(worldScale * invX, worldScale * invY, 1f);
            canvasRect.localPosition = new Vector3(popupOffset.x * invX, popupOffset.y * invY, 0f);

            if (backgroundImage != null)
            {
                RectTransform bgRect = backgroundImage.rectTransform;
                bgRect.anchorMin = Vector2.zero;
                bgRect.anchorMax = Vector2.one;
                bgRect.offsetMin = Vector2.zero;
                bgRect.offsetMax = Vector2.zero;

                if (textboxBackgroundSprite != null)
                {
                    backgroundImage.sprite = textboxBackgroundSprite;
                    backgroundImage.type = backgroundImageType;
                    backgroundImage.color = spriteTintColor;
                }
                else
                {
                    backgroundImage.sprite = null;
                    backgroundImage.type = Image.Type.Simple;
                    backgroundImage.color = fallbackBoxColor;
                }
            }

            if (bodyText != null)
            {
                RectTransform textRect = bodyText.rectTransform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(textPadding.x, textPadding.y);
                textRect.offsetMax = new Vector2(-textPadding.z, -textPadding.w);

                if (customFont != null)
                {
                    bodyText.font = customFont;
                }

                bodyText.text = signText;
                bodyText.fontSize = fontSize;
                bodyText.color = textColor;
                bodyText.alignment = textAlignment;
                bodyText.textWrappingMode = TextWrappingModes.Normal;
            }
        }

        private void OnValidate()
        {
            if (popupCanvas != null)
            {
                ApplyVisualSettings();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                Gizmos.color = new Color(0.25f, 0.85f, 1f, 0.25f);
                Gizmos.DrawCube(col.bounds.center, col.bounds.size);
            }

            Gizmos.color = Color.cyan;
            Vector3 previewCenter = transform.position + new Vector3(popupOffset.x, popupOffset.y, 0f);
            Vector3 previewSize = new Vector3(boxSize.x * worldScale, boxSize.y * worldScale, 0.01f);
            Gizmos.DrawWireCube(previewCenter, previewSize);
        }
    }
}
