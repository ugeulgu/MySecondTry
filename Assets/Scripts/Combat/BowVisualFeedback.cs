using UnityEngine;

namespace MySecondTry.Combat
{
    public class BowVisualFeedback : MonoBehaviour
    {
        [Header("데이터 연결")]
        [Tooltip("풀차지 플래시와 떨림 수치를 읽어올 BowCombatData 에셋")]
        [SerializeField] private BowCombatData combatData;

        [Header("활 오브젝트 연결")]
        [Tooltip("마우스 방향으로 회전할 활의 중심축(Pivot) 오브젝트")]
        [SerializeField] private Transform bowPivot;

        [Tooltip("흰색 플래시와 떨림을 적용할 활 스프라이트 렌더러")]
        [SerializeField] private SpriteRenderer bowSpriteRenderer;

        [Tooltip("시위에 걸려있는 화살 모양 오브젝트 (화살이 0발이거나 시위를 거는 동안 자동으로 숨겨짐)")]
        [SerializeField] private GameObject nockedArrowVisual;

        [Tooltip("풀차지 유지 중 재생할 붉은 파티클 시스템 (선택 사항 - 비워둬도 정상 동작함)")]
        [SerializeField] private ParticleSystem fullChargeParticles;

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
        private float flashTimer;
        private bool isHoldingFullCharge;
        private float targetLocalAngle;
        private bool hasTargetAngle;

        private void Awake()
        {
            if (bowSpriteRenderer != null)
            {
                originalBowColor = bowSpriteRenderer.color;
                originalBowLocalPos = bowSpriteRenderer.transform.localPosition;
            }
        }

        private void Update()
        {
            UpdateBowRotation();
            UpdateFlash();
            UpdateShake();
        }

        public void SetAimDirection(Vector2 aimDirection, bool isAiming = true)
        {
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

        private void UpdateBowRotation()
        {
            if (bowPivot == null || !hasTargetAngle)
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

        private void UpdateShake()
        {
            if (bowSpriteRenderer == null)
            {
                return;
            }

            if (!isHoldingFullCharge || combatData == null)
            {
                return;
            }

            float amp = combatData.ShakeAmplitude;
            float freq = combatData.ShakeFrequency;
            float offsetX = (Mathf.PerlinNoise(Time.time * freq, 0.37f) - 0.5f) * 2f * amp;
            float offsetY = (Mathf.PerlinNoise(0.73f, Time.time * freq) - 0.5f) * 2f * amp;

            bowSpriteRenderer.transform.localPosition = originalBowLocalPos + new Vector3(offsetX, offsetY, 0f);
        }
    }
}
