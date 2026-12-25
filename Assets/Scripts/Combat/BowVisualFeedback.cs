using UnityEngine;
using MySecondTry.Player;

namespace MySecondTry.Combat
{
    public class BowVisualFeedback : MonoBehaviour
    {
        [Header("데이터 연결")]
        [Tooltip("풀차지 플래시와 떨림 수치를 읽어올 BowCombatData 에셋")]
        [SerializeField] private BowCombatData combatData;

        [Header("Bow Object References")]
        [Tooltip("마우스 방향으로 회전할 활의 중심축(Pivot) 오브젝트")]
        [SerializeField] private Transform bowPivot;

        [Tooltip("흰색 플래시와 떨림을 적용할 활 스프라이트 렌더러")]
        [SerializeField] private SpriteRenderer bowSpriteRenderer;

        [Tooltip("시위에 걸려있는 화살 모양 오브젝트 (화살이 0발이거나 시위를 거는 동안 자동으로 숨겨짐)")]
        [SerializeField] private GameObject nockedArrowVisual;

        [Tooltip("풀차지 유지 중 재생할 붉은 파티클 시스템 (선택 사항 - 비워둬도 정상 동작함)")]
        [SerializeField] private ParticleSystem fullChargeParticles;

        [Tooltip("우클릭 근접 2타 활 휘두르기 연출을 연동할 PlayerMeleeAttack (비워두면 자동 검색)")]
        [SerializeField] private PlayerMeleeAttack meleeAttack;

        [Tooltip("슬라이딩(구르기) 중 활을 숨길 때 참조할 PlayerDash2D (비워두면 자동 검색)")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("체크하면 Shift 슬라이딩(구르기) 중에는 활 오브젝트를 잠깐 숨깁니다")]
        [SerializeField] private bool hideBowWhileRolling = true;

        [Tooltip("체크하면 근접 패링 공격 중(캐릭터 도트에 활이 직접 그려짐)에는 별도 활 오브젝트를 숨깁니다")]
        [SerializeField] private bool hideBowWhileMeleeAttacking = true;

        [Header("Bow 3-Stage Sprites")]
        [Tooltip("평소(비조준) 상태의 활 스프라이트 (Bow.ase)")]
        [SerializeField] private Sprite idleBowSprite;

        [Tooltip("일반 조준(좌클릭 유지) 상태의 활 스프라이트 (ChargedBow.ase)")]
        [SerializeField] private Sprite aimingBowSprite;

        [Tooltip("풀차지 도달 상태의 활 스프라이트 (FullyChargedBow.ase)")]
        [SerializeField] private Sprite fullChargeBowSprite;

        [Header("Nocked Arrow Pull-Back & Fire Recoil")]
        [Tooltip("일반 조준 중 시위 화살이 뒤로 당겨지는 거리")]
        [Min(0f)]
        [SerializeField] private float aimArrowPullBack = 0.12f;

        [Tooltip("풀차지 중 시위 화살이 뒤로 끝까지 당겨지는 거리")]
        [Min(0f)]
        [SerializeField] private float fullChargeArrowPullBack = 0.24f;

        [Tooltip("시위 화살이 당겨지고 돌아오는 부드러움 속도")]
        [Min(1f)]
        [SerializeField] private float arrowPullSmoothSpeed = 20f;

        [Tooltip("화살 발사 순간 활이 뒤로 툭 튕기는 반동 거리")]
        [Min(0f)]
        [SerializeField] private float fireRecoilDistance = 0.15f;

        [Tooltip("발사 반동 후 활이 원래 위치로 돌아오는 속도")]
        [Min(1f)]
        [SerializeField] private float fireRecoilReturnSpeed = 16f;

        [Header("Melee 2-Hit Bow Swing")]
        [Tooltip("우클릭 근접 1타/2타 시 활을 휘두르는 연출 지속 시간(초)")]
        [Min(0.05f)]
        [SerializeField] private float meleeSwingDuration = 0.16f;

        [Tooltip("근접 1타 휘두르기 시작 각도 (위쪽)")]
        [SerializeField] private float hit1StartAngle = 75f;

        [Tooltip("근접 1타 휘두르기 끝 각도 (아래쪽)")]
        [SerializeField] private float hit1EndAngle = -70f;

        [Tooltip("근접 2타 올려치기 시작 각도 (아래쪽)")]
        [SerializeField] private float hit2StartAngle = -75f;

        [Tooltip("근접 2타 올려치기 끝 각도 (위쪽)")]
        [SerializeField] private float hit2EndAngle = 70f;

        [Header("Relaxed Bow Posture")]
        [Tooltip("체크하면 조준(좌클릭) 중일 때만 마우스를 따라 회전하고, 평소에는 활을 자연스럽게 아래로 내려 듭니다")]
        [SerializeField] private bool aimFollowOnlyWhileCharging = true;

        [Tooltip("조준하지 않고 서거나 달릴 때 활을 내려 들고 있는 각도 (도, 음수면 아래쪽)")]
        [Range(-90f, 45f)]
        [SerializeField] private float relaxedBowAngle = -28f;

        [Tooltip("비조준 각도와 마우스 조준 각도 사이를 회전하는 부드러움 속도")]
        [Min(1f)]
        [SerializeField] private float aimRotateSmoothSpeed = 24f;

        private Color originalBowColor = Color.white;
        private Vector3 originalBowLocalPos;
        private Vector3 originalArrowLocalPos;
        private float flashTimer;
        private bool isHoldingFullCharge;
        private float targetLocalAngle;
        private bool hasTargetAngle;
        private float currentArrowPull;
        private float targetArrowPull;
        private float currentRecoilOffset;

        private float meleeSwingTimer;
        private float meleeSwingStartAngle;
        private float meleeSwingEndAngle;

        private void Awake()
        {
            if (meleeAttack == null)
            {
                meleeAttack = GetComponent<PlayerMeleeAttack>();
            }

            if (dashController == null)
            {
                dashController = GetComponent<PlayerDash2D>();
            }

            if (bowSpriteRenderer != null)
            {
                originalBowColor = bowSpriteRenderer.color;
                originalBowLocalPos = bowSpriteRenderer.transform.localPosition;

                if (idleBowSprite == null)
                {
                    idleBowSprite = bowSpriteRenderer.sprite;
                }
            }

            if (nockedArrowVisual != null)
            {
                originalArrowLocalPos = nockedArrowVisual.transform.localPosition;
            }
        }

        private void OnEnable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnMeleeSwingStarted += HandleMeleeSwingStarted;
            }
        }

        private void OnDisable()
        {
            if (meleeAttack != null)
            {
                meleeAttack.OnMeleeSwingStarted -= HandleMeleeSwingStarted;
            }
        }

        private void Update()
        {
            if (bowPivot != null)
            {
                bool hideForRoll = hideBowWhileRolling && dashController != null && dashController.IsRolling;
                bool hideForMelee = hideBowWhileMeleeAttacking && meleeAttack != null && meleeAttack.IsAttacking;
                bool shouldShowBow = !hideForRoll && !hideForMelee;
                if (bowPivot.gameObject.activeSelf != shouldShowBow)
                {
                    bowPivot.gameObject.SetActive(shouldShowBow);
                }
            }

            UpdateBowRotation();
            UpdateArrowPull();
            UpdateRecoilAndShake();
            UpdateFlash();
        }

        public void SetAimDirection(Vector2 aimDirection, bool isAiming = true, bool isFullCharged = false)
        {
            UpdateBowStageSprite(isAiming, isFullCharged);

            if (isFullCharged)
            {
                targetArrowPull = fullChargeArrowPullBack;
            }
            else if (isAiming)
            {
                targetArrowPull = aimArrowPullBack;
            }
            else
            {
                targetArrowPull = 0f;
            }

            if (bowPivot == null)
            {
                return;
            }

            if (aimFollowOnlyWhileCharging && !isAiming)
            {
                targetLocalAngle = relaxedBowAngle;
                hasTargetAngle = true;
                return;
            }

            if (aimDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            float worldAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
            bool parentFlipped = bowPivot.parent != null && bowPivot.parent.lossyScale.x < 0f;

            targetLocalAngle = parentFlipped ? 180f - worldAngle : worldAngle;
            hasTargetAngle = true;
        }

        public void TriggerFireRecoil()
        {
            currentRecoilOffset = fireRecoilDistance;
            currentArrowPull = 0f;
            targetArrowPull = 0f;
        }

        private void UpdateBowStageSprite(bool isAiming, bool isFullCharged)
        {
            if (bowSpriteRenderer == null)
            {
                return;
            }

            Sprite targetSprite = idleBowSprite;
            if (isFullCharged && fullChargeBowSprite != null)
            {
                targetSprite = fullChargeBowSprite;
            }
            else if (isAiming && aimingBowSprite != null)
            {
                targetSprite = aimingBowSprite;
            }

            if (targetSprite != null && bowSpriteRenderer.sprite != targetSprite)
            {
                bowSpriteRenderer.sprite = targetSprite;
            }
        }

        private void HandleMeleeSwingStarted(int comboStep)
        {
            meleeSwingTimer = meleeSwingDuration;
            if (comboStep == 0)
            {
                meleeSwingStartAngle = hit1StartAngle;
                meleeSwingEndAngle = hit1EndAngle;
            }
            else
            {
                meleeSwingStartAngle = hit2StartAngle;
                meleeSwingEndAngle = hit2EndAngle;
            }
        }

        private void UpdateBowRotation()
        {
            if (bowPivot == null)
            {
                return;
            }

            if (meleeSwingTimer > 0f)
            {
                meleeSwingTimer -= Time.deltaTime;
                float progress = 1f - Mathf.Clamp01(meleeSwingTimer / Mathf.Max(0.01f, meleeSwingDuration));
                float angle = Mathf.Lerp(meleeSwingStartAngle, meleeSwingEndAngle, progress);
                bowPivot.localRotation = Quaternion.Euler(0f, 0f, angle);
                return;
            }

            if (!hasTargetAngle)
            {
                return;
            }

            Quaternion targetRot = Quaternion.Euler(0f, 0f, targetLocalAngle);
            bowPivot.localRotation = Quaternion.Lerp(
                bowPivot.localRotation,
                targetRot,
                1f - Mathf.Exp(-aimRotateSmoothSpeed * Time.deltaTime)
            );
        }

        private void UpdateArrowPull()
        {
            if (nockedArrowVisual == null)
            {
                return;
            }

            currentArrowPull = Mathf.Lerp(
                currentArrowPull,
                targetArrowPull,
                1f - Mathf.Exp(-arrowPullSmoothSpeed * Time.deltaTime)
            );

            nockedArrowVisual.transform.localPosition = originalArrowLocalPos + new Vector3(-currentArrowPull, 0f, 0f);
        }

        private void UpdateRecoilAndShake()
        {
            if (bowSpriteRenderer == null)
            {
                return;
            }

            if (currentRecoilOffset > 0.0001f)
            {
                currentRecoilOffset = Mathf.MoveTowards(currentRecoilOffset, 0f, fireRecoilReturnSpeed * Time.deltaTime);
            }

            Vector3 shakeOffset = Vector3.zero;
            if (isHoldingFullCharge && combatData != null)
            {
                float amp = combatData.ShakeAmplitude;
                float freq = combatData.ShakeFrequency;
                float offsetX = (Mathf.PerlinNoise(Time.time * freq, 0.37f) - 0.5f) * 2f * amp;
                float offsetY = (Mathf.PerlinNoise(0.73f, Time.time * freq) - 0.5f) * 2f * amp;
                shakeOffset = new Vector3(offsetX, offsetY, 0f);
            }

            bowSpriteRenderer.transform.localPosition = originalBowLocalPos
                + new Vector3(-currentRecoilOffset, 0f, 0f)
                + shakeOffset;
        }

        public void SetNockedArrowVisible(bool visible)
        {
            if (nockedArrowVisual != null && nockedArrowVisual.activeSelf != visible)
            {
                nockedArrowVisual.SetActive(visible);
            }
        }

        public void TriggerFullChargeReached()
        {
            isHoldingFullCharge = true;
            flashTimer = combatData != null ? combatData.FlashDuration : 0.12f;

            if (bowSpriteRenderer != null && combatData != null)
            {
                bowSpriteRenderer.color = combatData.FlashColor;
            }

            if (fullChargeParticles != null && !fullChargeParticles.isEmitting)
            {
                fullChargeParticles.Play(true);
            }
        }

        public void StopChargeFeedback()
        {
            isHoldingFullCharge = false;
            flashTimer = 0f;

            if (bowSpriteRenderer != null)
            {
                bowSpriteRenderer.color = originalBowColor;
                bowSpriteRenderer.transform.localPosition = originalBowLocalPos;
            }

            if (fullChargeParticles != null && fullChargeParticles.isEmitting)
            {
                fullChargeParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private void UpdateFlash()
        {
            if (flashTimer <= 0f || bowSpriteRenderer == null)
            {
                return;
            }

            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                bowSpriteRenderer.color = originalBowColor;
            }
        }
    }
}
