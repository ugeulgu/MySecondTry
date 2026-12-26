using UnityEngine;
using MySecondTry.Combat;
using MySecondTry.Player;

namespace MySecondTry.Core
{
    public enum CameraFollowMode
    {
        SmoothFollowOnly,
        ActionLookAhead
    }

    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("추적 대상 & 모드 (추후 옵션 메뉴 연동 가능)")]
        [Tooltip("카메라가 따라다닐 플레이어 오브젝트")]
        [SerializeField] private Transform target;

        [Tooltip("카메라 모드 선택: SmoothFollowOnly(부드러운 추적만) / ActionLookAhead(부드러운 추적 + 활 전방/조준 시야)")]
        [SerializeField] private CameraFollowMode followMode = CameraFollowMode.ActionLookAhead;

        [Header("부드러운 추적 설정")]
        [Tooltip("플레이어 기준 카메라 기본 위치 오프셋 (Y를 약간 높이면 캐릭터가 화면 아래쪽에 놓여 위쪽 시야가 넓어짐)")]
        [SerializeField] private Vector2 baseOffset = new Vector2(0f, 1.0f);

        [Tooltip("카메라가 플레이어를 따라오는 부드러움 (낮을수록 즉각 반응, 높을수록 부드럽게 따라옴)")]
        [Range(0.02f, 0.6f)]
        [SerializeField] private float followSmoothTime = 0.16f;

        [Header("활 액션 특화 전방 시야 (ActionLookAhead 모드 전용)")]
        [Tooltip("캐릭터가 바라보는 방향으로 카메라가 미리 앞서가는 거리")]
        [Min(0f)]
        [SerializeField] private float facingLookAheadDistance = 1.6f;

        [Tooltip("마우스 커서 방향으로 카메라가 살짝 더 기울어지는 최대 거리 (원거리 저격 시야 확보)")]
        [Min(0f)]
        [SerializeField] private float mouseLookAheadDistance = 2.2f;

        [Tooltip("체크하면 좌클릭으로 활을 조준할 때만 마우스 쪽 시야가 넓어집니다")]
        [SerializeField] private bool mouseLookAheadOnlyWhileAiming = true;

        [Tooltip("빠르게 낙하할 때 카메라가 아래쪽을 추가로 비춰주는 거리")]
        [Min(0f)]
        [SerializeField] private float fallLookAheadOffset = 1.5f;

        [Tooltip("이 속도보다 빠르게 떨어질 때 낙하 시야 보정이 켜집니다")]
        [Min(1f)]
        [SerializeField] private float fallSpeedThreshold = 8f;

        [Tooltip("전방 시야가 전환되는 부드러움 속도")]
        [Min(0.5f)]
        [SerializeField] private float lookAheadSmoothSpeed = 6f;

        [Header("큰 맵 외곽 제한 (기본 ON)")]
        [Tooltip("체크하면 카메라가 지정한 맵 경계(Min/Max Bounds) 바깥을 비추지 않도록 제한합니다")]
        [SerializeField] private bool useCameraBounds = true;

        [Tooltip("맵의 왼쪽 아래 경계 좌표 (Scene 뷰 노란 사각형으로 확인 가능)")]
        [SerializeField] private Vector2 minBounds = new Vector2(-50f, -20f);

        [Tooltip("맵의 오른쪽 위 경계 좌표 (Scene 뷰 노란 사각형으로 확인 가능)")]
        [SerializeField] private Vector2 maxBounds = new Vector2(50f, 30f);

        [Header("타격감 화면 흔들림 (기본 ON)")]
        [Tooltip("체크하면 풀차지 발사, 몸통박치기 충돌 시 화면이 짧게 흔들립니다")]
        [SerializeField] private bool enableScreenShake = true;

        [Tooltip("풀차지 히트스캔 발사 시 화면 흔들림 강도")]
        [Min(0f)]
        [SerializeField] private float fullChargeShakeIntensity = 0.22f;

        [Tooltip("풀차지 히트스캔 발사 시 화면 흔들림 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float fullChargeShakeDuration = 0.14f;

        [Tooltip("몸통박치기 충돌 시 기본 화면 흔들림 강도 (적이 무거울수록 더 강하게 흔들림)")]
        [Min(0f)]
        [SerializeField] private float bashBaseShakeIntensity = 0.28f;

        [Tooltip("몸통박치기 충돌 시 화면 흔들림 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float bashShakeDuration = 0.14f;

        [Tooltip("플레이어가 피해를 입었을 때 최소 화면 흔들림 강도")]
        [Min(0f)]
        [SerializeField] private float minDamageShakeIntensity = 0.12f;

        [Tooltip("플레이어가 큰 피해를 입었을 때 최대 화면 흔들림 강도")]
        [Min(0f)]
        [SerializeField] private float maxDamageShakeIntensity = 0.5f;

        [Tooltip("이 피해량 이상을 입으면 최대 화면 흔들림 강도에 도달합니다 (예: 35 피해 = 최대 흔들림)")]
        [Min(1f)]
        [SerializeField] private float maxDamageShakeReference = 35f;

        [Tooltip("피격 시 화면 흔들림 지속 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float damageShakeDuration = 0.2f;

        [Tooltip("투사체 패링 성공 시 화면 흔들림 강도")]
        [Min(0f)]
        [SerializeField] private float parryShakeIntensity = 0.24f;

        [Tooltip("투사체 패링 성공 시 화면 흔들림 지속 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float parryShakeDuration = 0.12f;

        private Camera cam;
        private PlayerFacing playerFacing;
        private PlayerInputReader inputReader;
        private PlayerBowAttack bowAttack;
        private PlayerShoulderBash shoulderBash;
        private PlayerMeleeAttack meleeAttack;
        private HealthComponent playerHealth;
        private Rigidbody2D targetRb;

        private Vector3 smoothVelocity;
        private Vector2 currentLookAhead;
        private float fixedCameraZ;

        private float shakeTimer;
        private float shakeDuration;
        private float shakeIntensity;

        private float defaultOrthographicSize;
        private object activeZoomSource;
        private float targetZoomSize;
        private float activeZoomSmoothSpeed = 5f;

        public CameraFollowMode FollowMode => followMode;
        public float DefaultOrthographicSize => defaultOrthographicSize;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            fixedCameraZ = transform.position.z;
            if (cam != null && cam.orthographic)
            {
                defaultOrthographicSize = cam.orthographicSize;
                targetZoomSize = defaultOrthographicSize;
            }

            if (target == null)
            {
                PlayerMotor2D player = FindFirstObjectByType<PlayerMotor2D>();
                if (player != null)
                {
                    target = player.transform;
                }
            }

            CacheTargetComponents();
        }

        private void OnEnable()
        {
            SubscribeCombatEvents();
        }

        private void OnDisable()
        {
            UnsubscribeCombatEvents();
        }

        public void SetFollowMode(CameraFollowMode newMode)
        {
            followMode = newMode;
            if (followMode == CameraFollowMode.SmoothFollowOnly)
            {
                currentLookAhead = Vector2.zero;
            }
        }

        public void TriggerShake(float intensity, float duration)
        {
            if (!enableScreenShake || intensity <= 0f || duration <= 0f)
            {
                return;
            }

            if (intensity >= shakeIntensity || shakeTimer <= 0f)
            {
                shakeIntensity = intensity;
                shakeDuration = duration;
                shakeTimer = duration;
            }
        }

        public void SetZoomFactorOverride(object source, float zoomFactor, float smoothSpeed = 5f)
        {
            if (cam == null || !cam.orthographic || source == null)
            {
                return;
            }

            activeZoomSource = source;
            targetZoomSize = Mathf.Max(0.5f, defaultOrthographicSize * Mathf.Clamp(zoomFactor, 0.25f, 2f));
            activeZoomSmoothSpeed = Mathf.Max(0.5f, smoothSpeed);
        }

        public void ClearZoomOverride(object source, float smoothSpeed = 5f)
        {
            if (activeZoomSource != source)
            {
                return;
            }

            activeZoomSource = null;
            targetZoomSize = defaultOrthographicSize;
            activeZoomSmoothSpeed = Mathf.Max(0.5f, smoothSpeed);
        }

        private void LateUpdate()
        {
            UpdateCameraZoom();

            if (target == null)
            {
                return;
            }

            Vector2 desiredLookAhead = followMode == CameraFollowMode.ActionLookAhead
                ? ComputeActionLookAhead()
                : Vector2.zero;

            currentLookAhead = Vector2.Lerp(
                currentLookAhead,
                desiredLookAhead,
                1f - Mathf.Exp(-lookAheadSmoothSpeed * Time.deltaTime)
            );

            Vector3 desiredPos = new Vector3(
                target.position.x + baseOffset.x + currentLookAhead.x,
                target.position.y + baseOffset.y + currentLookAhead.y,
                fixedCameraZ
            );

            if (useCameraBounds)
            {
                desiredPos = ClampToBounds(desiredPos);
            }

            Vector3 currentPosWithoutShake = new Vector3(transform.position.x, transform.position.y, fixedCameraZ);
            Vector3 smoothedPos = Vector3.SmoothDamp(
                currentPosWithoutShake,
                desiredPos,
                ref smoothVelocity,
                followSmoothTime
            );

            if (useCameraBounds)
            {
                smoothedPos = ClampToBounds(smoothedPos);
            }

            Vector2 shakeOffset = ComputeShakeOffset();
            transform.position = new Vector3(
                smoothedPos.x + shakeOffset.x,
                smoothedPos.y + shakeOffset.y,
                fixedCameraZ
            );
        }

        private Vector2 ComputeActionLookAhead()
        {
            Vector2 lookAhead = Vector2.zero;

            if (playerFacing != null)
            {
                lookAhead.x += playerFacing.FacingDirection * facingLookAheadDistance;
            }

            bool allowMouseLook = !mouseLookAheadOnlyWhileAiming
                || (bowAttack != null && bowAttack.IsCharging);

            if (allowMouseLook && inputReader != null && cam != null && mouseLookAheadDistance > 0f)
            {
                Vector3 screenPos = new Vector3(
                    inputReader.AimScreenPosition.x,
                    inputReader.AimScreenPosition.y,
                    -cam.transform.position.z
                );
                Vector3 worldMouse = cam.ScreenToWorldPoint(screenPos);
                Vector2 toMouse = (Vector2)worldMouse - (Vector2)target.position;
                Vector2 clampedMouseOffset = Vector2.ClampMagnitude(toMouse * 0.35f, mouseLookAheadDistance);
                lookAhead += clampedMouseOffset;
            }

            if (targetRb != null && targetRb.linearVelocity.y < -fallSpeedThreshold)
            {
                lookAhead.y -= fallLookAheadOffset;
            }

            return lookAhead;
        }

        private Vector3 ClampToBounds(Vector3 pos)
        {
            if (cam == null || !cam.orthographic)
            {
                pos.x = Mathf.Clamp(pos.x, minBounds.x, maxBounds.x);
                pos.y = Mathf.Clamp(pos.y, minBounds.y, maxBounds.y);
                return pos;
            }

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;

            float minX = minBounds.x + halfWidth;
            float maxX = maxBounds.x - halfWidth;
            float minY = minBounds.y + halfHeight;
            float maxY = maxBounds.y - halfHeight;

            pos.x = minX <= maxX ? Mathf.Clamp(pos.x, minX, maxX) : (minBounds.x + maxBounds.x) * 0.5f;
            pos.y = minY <= maxY ? Mathf.Clamp(pos.y, minY, maxY) : (minBounds.y + maxBounds.y) * 0.5f;
            return pos;
        }

        private void UpdateCameraZoom()
        {
            if (cam == null || !cam.orthographic || defaultOrthographicSize <= 0f)
            {
                return;
            }

            if (Mathf.Abs(cam.orthographicSize - targetZoomSize) <= 0.001f)
            {
                cam.orthographicSize = targetZoomSize;
                return;
            }

            cam.orthographicSize = Mathf.Lerp(
                cam.orthographicSize,
                targetZoomSize,
                1f - Mathf.Exp(-activeZoomSmoothSpeed * Time.deltaTime)
            );
        }

        private Vector2 ComputeShakeOffset()
        {
            if (!enableScreenShake || shakeTimer <= 0f)
            {
                return Vector2.zero;
            }

            shakeTimer -= Time.deltaTime;
            float damper = shakeDuration > 0f ? Mathf.Clamp01(shakeTimer / shakeDuration) : 0f;
            float currentStrength = shakeIntensity * damper;
            return Random.insideUnitCircle * currentStrength;
        }

        private void CacheTargetComponents()
        {
            if (target == null)
            {
                return;
            }

            playerFacing = target.GetComponent<PlayerFacing>();
            inputReader = target.GetComponent<PlayerInputReader>();
            bowAttack = target.GetComponent<PlayerBowAttack>();
            shoulderBash = target.GetComponent<PlayerShoulderBash>();
            meleeAttack = target.GetComponent<PlayerMeleeAttack>();
            playerHealth = target.GetComponent<HealthComponent>();
            targetRb = target.GetComponent<Rigidbody2D>();
        }

        private void SubscribeCombatEvents()
        {
            if (bowAttack != null)
            {
                bowAttack.OnArrowFired += HandleArrowFired;
            }

            if (shoulderBash != null)
            {
                shoulderBash.OnBashImpact += HandleBashImpact;
            }

            if (meleeAttack != null)
            {
                meleeAttack.OnParrySucceeded += HandleParrySucceeded;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDamaged += HandlePlayerDamaged;
            }
        }

        private void UnsubscribeCombatEvents()
        {
            if (bowAttack != null)
            {
                bowAttack.OnArrowFired -= HandleArrowFired;
            }

            if (shoulderBash != null)
            {
                shoulderBash.OnBashImpact -= HandleBashImpact;
            }

            if (meleeAttack != null)
            {
                meleeAttack.OnParrySucceeded -= HandleParrySucceeded;
            }

            if (playerHealth != null)
            {
                playerHealth.OnDamaged -= HandlePlayerDamaged;
            }
        }

        private void HandleArrowFired(bool isFullCharged)
        {
            if (isFullCharged)
            {
                TriggerShake(fullChargeShakeIntensity, fullChargeShakeDuration);
            }
        }

        private void HandleBashImpact(float playerRecoilRatio)
        {
            float scaledIntensity = bashBaseShakeIntensity * Mathf.Lerp(0.45f, 1.35f, playerRecoilRatio);
            TriggerShake(scaledIntensity, bashShakeDuration);
        }

        private void HandlePlayerDamaged(float damageAmount, Vector2 hitDirection)
        {
            float t = Mathf.Clamp01(damageAmount / Mathf.Max(1f, maxDamageShakeReference));
            float intensity = Mathf.Lerp(minDamageShakeIntensity, maxDamageShakeIntensity, t);
            TriggerShake(intensity, damageShakeDuration);
        }

        private void HandleParrySucceeded()
        {
            TriggerShake(parryShakeIntensity, parryShakeDuration);
        }

        private void OnDrawGizmosSelected()
        {
            if (!useCameraBounds)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Vector3 center = new Vector3((minBounds.x + maxBounds.x) * 0.5f, (minBounds.y + maxBounds.y) * 0.5f, 0f);
            Vector3 size = new Vector3(Mathf.Abs(maxBounds.x - minBounds.x), Mathf.Abs(maxBounds.y - minBounds.y), 0.01f);
            Gizmos.DrawWireCube(center, size);
        }
    }
}
