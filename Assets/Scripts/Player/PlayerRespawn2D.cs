using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using MySecondTry.Combat;

namespace MySecondTry.Player
{
    public class PlayerRespawn2D : MonoBehaviour
    {
        [Header("References (Auto-Found if Empty)")]
        [Tooltip("사망/회복을 연동할 HealthComponent")]
        [SerializeField] private HealthComponent healthComponent;

        [Tooltip("안전 발판 여부를 확인할 PlayerGroundCheck")]
        [SerializeField] private PlayerGroundCheck groundCheck;

        [Tooltip("속도를 초기화할 Rigidbody2D")]
        [SerializeField] private Rigidbody2D rb;

        [Tooltip("사망/복귀 중 입력을 막을 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("사망/복귀 시 진행 중 액션을 중단할 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("사망/복귀 시 활 차지를 취소할 PlayerBowAttack")]
        [SerializeField] private PlayerBowAttack bowAttack;

        [Tooltip("부활 시 화살을 풀충전할 ArrowInventory")]
        [SerializeField] private ArrowInventory arrowInventory;

        [Tooltip("사망 중 숨길 캐릭터 SpriteRenderer")]
        [SerializeField] private SpriteRenderer playerSpriteRenderer;

        [Header("Death & Checkpoint Respawn")]
        [Tooltip("체력 0 사망 후 체크포인트로 부활하기까지 걸리는 시간(초)")]
        [Min(0.1f)]
        [SerializeField] private float deathRespawnDelay = 0.85f;

        [Tooltip("부활 직후 플레이어에게 주어지는 짧은 무적 시간(초)")]
        [Min(0f)]
        [SerializeField] private float postRespawnInvulnerability = 0.8f;

        [Tooltip("체크포인트 부활 시 맵에 흩어져 있던 플레이어 화살을 모두 정리하고 풀충전할지 여부")]
        [SerializeField] private bool refillArrowsOnDeathRespawn = true;

        [Header("Safe Ledge Recovery (Pit Fall)")]
        [Tooltip("낙사 후 직전 안전 발판으로 복귀하는 데 걸리는 짧은 암전 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float pitRecoveryDelay = 0.35f;

        [Tooltip("안전 발판 위치를 기록하는 주기(초) (너무 자주 기록하지 않아 모서리 직전 발판을 안전하게 기억)")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float safePosRecordInterval = 0.12f;

        [Tooltip("안전 발판 복귀 시 바닥에 끼지 않도록 위로 살짝 띄우는 오프셋")]
        [Min(0f)]
        [SerializeField] private float safeRespawnUpOffset = 0.15f;

        [Header("Screen Fade Visual")]
        [Tooltip("체크하면 사망/낙사 복귀 시 화면이 자연스럽게 어두워졌다 밝아집니다")]
        [SerializeField] private bool useScreenFade = true;

        [Tooltip("화면 암전 색상 (기본 검정)")]
        [SerializeField] private Color fadeColor = Color.black;

        private Vector3 checkpointPosition;
        private Vector3 lastSafeGroundPosition;
        private float safeRecordTimer;
        private bool isTransitioning;

        private GameObject fadeCanvasObj;
        private Image fadeImage;

        public Vector3 CurrentCheckpointPosition => checkpointPosition;
        public Vector3 LastSafeGroundPosition => lastSafeGroundPosition;
        public bool IsTransitioning => isTransitioning;

        private void Awake()
        {
            if (healthComponent == null) healthComponent = GetComponent<HealthComponent>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (bowAttack == null) bowAttack = GetComponent<PlayerBowAttack>();
            if (arrowInventory == null) arrowInventory = GetComponent<ArrowInventory>();
            if (playerSpriteRenderer == null) playerSpriteRenderer = GetComponent<SpriteRenderer>();

            checkpointPosition = transform.position;
            lastSafeGroundPosition = transform.position;
        }

        private void OnEnable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDied += HandlePlayerDied;
            }
        }

        private void OnDisable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDied -= HandlePlayerDied;
            }
        }

        private void OnDestroy()
        {
            if (fadeCanvasObj != null)
            {
                Destroy(fadeCanvasObj);
            }
        }

        private void Update()
        {
            if (isTransitioning || (healthComponent != null && healthComponent.IsDead))
            {
                return;
            }

            RecordSafeGroundPosition();
        }

        public void SetCheckpoint(Vector3 worldPosition, bool healToFull = false)
        {
            checkpointPosition = worldPosition;
            lastSafeGroundPosition = worldPosition;

            if (healToFull && healthComponent != null && !healthComponent.IsDead)
            {
                healthComponent.RestoreFullHealth();
            }
        }

        public void HandlePitFall(float fallDamage, bool instantKill = false)
        {
            if (isTransitioning)
            {
                return;
            }

            if (healthComponent != null)
            {
                if (instantKill)
                {
                    healthComponent.KillInstant();
                    return;
                }

                if (fallDamage > 0f)
                {
                    healthComponent.TakeUnblockableDamage(fallDamage, Vector2.up);
                }

                // 낙사 데미지로 체력이 0이 되었다면 HandlePlayerDied가 이미 체크포인트 부활을 시작함
                if (healthComponent.IsDead)
                {
                    return;
                }
            }

            StartCoroutine(SafeLedgeRecoveryRoutine());
        }

        private void HandlePlayerDied()
        {
            if (isTransitioning)
            {
                return;
            }

            StartCoroutine(DeathRespawnRoutine());
        }

        private void RecordSafeGroundPosition()
        {
            if (groundCheck == null || !groundCheck.IsGrounded)
            {
                safeRecordTimer = 0f;
                return;
            }

            if (dashController != null && dashController.IsPerformingAction)
            {
                return;
            }

            safeRecordTimer -= Time.deltaTime;
            if (safeRecordTimer <= 0f)
            {
                safeRecordTimer = safePosRecordInterval;
                lastSafeGroundPosition = transform.position;
            }
        }

        private IEnumerator SafeLedgeRecoveryRoutine()
        {
            isTransitioning = true;
            SuspendPlayerControl(hideSprite: false);

            float halfDuration = pitRecoveryDelay * 0.5f;
            if (useScreenFade)
            {
                yield return FadeScreen(0f, 1f, halfDuration);
            }
            else
            {
                yield return new WaitForSeconds(halfDuration);
            }

            TeleportTo(lastSafeGroundPosition + new Vector3(0f, safeRespawnUpOffset, 0f));

            if (healthComponent != null && postRespawnInvulnerability > 0f)
            {
                healthComponent.GrantTemporaryInvulnerability(postRespawnInvulnerability);
            }

            ResumePlayerControl();

            if (useScreenFade)
            {
                yield return FadeScreen(1f, 0f, halfDuration);
            }

            isTransitioning = false;
        }

        private IEnumerator DeathRespawnRoutine()
        {
            isTransitioning = true;
            SuspendPlayerControl(hideSprite: true);

            float fadeOutTime = deathRespawnDelay * 0.55f;
            float holdTime = deathRespawnDelay * 0.25f;
            float fadeInTime = deathRespawnDelay * 0.35f;

            if (useScreenFade)
            {
                yield return FadeScreen(0f, 1f, fadeOutTime);
                yield return new WaitForSeconds(holdTime);
            }
            else
            {
                yield return new WaitForSeconds(deathRespawnDelay);
            }

            if (refillArrowsOnDeathRespawn)
            {
                CleanupStrayArrows();
                arrowInventory?.RefillAll();
            }

            TeleportTo(checkpointPosition + new Vector3(0f, safeRespawnUpOffset, 0f));
            lastSafeGroundPosition = checkpointPosition;
            healthComponent?.RestoreFullHealth();

            if (healthComponent != null && postRespawnInvulnerability > 0f)
            {
                healthComponent.GrantTemporaryInvulnerability(postRespawnInvulnerability);
            }

            ResumePlayerControl();

            if (useScreenFade)
            {
                yield return FadeScreen(1f, 0f, fadeInTime);
            }

            isTransitioning = false;
        }

        private void SuspendPlayerControl(bool hideSprite)
        {
            bowAttack?.CancelCharge();
            if (dashController != null && dashController.IsPerformingAction)
            {
                dashController.CancelActiveAction(applyEndVelocityMultiplier: false);
            }

            if (inputReader != null)
            {
                inputReader.enabled = false;
            }

            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.simulated = false;
            }

            if (hideSprite && playerSpriteRenderer != null)
            {
                playerSpriteRenderer.enabled = false;
            }
        }

        private void ResumePlayerControl()
        {
            if (playerSpriteRenderer != null)
            {
                playerSpriteRenderer.enabled = true;
            }

            if (rb != null)
            {
                rb.simulated = true;
                rb.linearVelocity = Vector2.zero;
            }

            if (inputReader != null)
            {
                inputReader.enabled = true;
            }
        }

        private void TeleportTo(Vector3 targetPos)
        {
            transform.position = targetPos;
            if (rb != null)
            {
                rb.position = targetPos;
                rb.linearVelocity = Vector2.zero;
            }
        }

        private void CleanupStrayArrows()
        {
            ArrowProjectile2D[] arrows = FindObjectsByType<ArrowProjectile2D>(FindObjectsSortMode.None);
            for (int i = 0; i < arrows.Length; i++)
            {
                if (arrows[i] != null)
                {
                    Destroy(arrows[i].gameObject);
                }
            }
        }

        private void EnsureFadeOverlay()
        {
            if (fadeImage != null)
            {
                return;
            }

            fadeCanvasObj = new GameObject("RespawnFadeCanvas");
            Canvas canvas = fadeCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            GameObject imgObj = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
            imgObj.transform.SetParent(fadeCanvasObj.transform, false);

            RectTransform rect = imgObj.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            fadeImage = imgObj.GetComponent<Image>();
            fadeImage.raycastTarget = false;
            fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
        }

        private IEnumerator FadeScreen(float fromAlpha, float toAlpha, float duration)
        {
            EnsureFadeOverlay();
            fadeCanvasObj.SetActive(true);

            float elapsed = 0f;
            float safeDuration = Mathf.Max(0.01f, duration);

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / safeDuration));
                fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, a);
                yield return null;
            }

            fadeImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, toAlpha);
            if (Mathf.Approximately(toAlpha, 0f))
            {
                fadeCanvasObj.SetActive(false);
            }
        }
    }
}
