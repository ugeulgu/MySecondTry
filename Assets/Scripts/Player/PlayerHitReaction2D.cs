using System.Collections;
using UnityEngine;
using MySecondTry.Combat;

namespace MySecondTry.Player
{
    public class PlayerHitReaction2D : MonoBehaviour
    {
        [Header("References (Auto-Found if Empty)")]
        [Tooltip("피격 이벤트를 받을 HealthComponent")]
        [SerializeField] private HealthComponent healthComponent;

        [Tooltip("피격 넉백과 조작 잠금(히트스턴)을 적용할 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("피격 방향이 수직(0)일 때 뒤쪽 기준을 잡을 PlayerFacing")]
        [SerializeField] private PlayerFacing facing;

        [Tooltip("피격 시 진행 중인 활 차지를 취소할 PlayerBowAttack")]
        [SerializeField] private PlayerBowAttack bowAttack;

        [Tooltip("피격 시 진행 중인 스텝 대시를 취소할 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("무적 시간 동안 깜빡일 캐릭터 SpriteRenderer")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Knockback & Hitstun")]
        [Tooltip("피격 시 뒤로 밀려나는 수평 넉백 속도")]
        [Min(0f)]
        [SerializeField] private float knockbackHorizontalSpeed = 7.5f;

        [Tooltip("피격 시 살짝 위로 튀어 오르는 수직 넉백 속도")]
        [Min(0f)]
        [SerializeField] private float knockbackVerticalSpeed = 5.5f;

        [Tooltip("피격 직후 이동 조작이 잠기는 히트스턴 시간(초)")]
        [Range(0f, 0.6f)]
        [SerializeField] private float hitstunControlLockDuration = 0.18f;

        [Header("Hitstop")]
        [Tooltip("피격 순간 화면이 짧게 멈추는 히트스톱 시간(초) (0이면 사용 안 함)")]
        [Range(0f, 0.2f)]
        [SerializeField] private float hitstopDuration = 0.06f;

        [Header("Invulnerability Blink")]
        [Tooltip("체크하면 피격 후 무적 시간 동안 캐릭터가 반투명하게 깜빡입니다")]
        [SerializeField] private bool enableInvulnBlink = true;

        [Tooltip("무적 깜빡임 주기(초)")]
        [Range(0.02f, 0.25f)]
        [SerializeField] private float blinkInterval = 0.07f;

        [Tooltip("깜빡일 때 캐릭터의 투명도 (0 = 완전 투명, 1 = 불투명)")]
        [Range(0.1f, 0.9f)]
        [SerializeField] private float blinkAlpha = 0.35f;

        private Coroutine hitstopCoroutine;
        private bool isPostHitBlinking;
        private float blinkTimer;
        private bool blinkDimState;

        private void Awake()
        {
            if (healthComponent == null) healthComponent = GetComponent<HealthComponent>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (bowAttack == null) bowAttack = GetComponent<PlayerBowAttack>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDamaged += HandleDamaged;
            }
        }

        private void OnDisable()
        {
            if (healthComponent != null)
            {
                healthComponent.OnDamaged -= HandleDamaged;
            }

            if (hitstopCoroutine != null)
            {
                StopCoroutine(hitstopCoroutine);
                hitstopCoroutine = null;
                Time.timeScale = 1f;
            }

            StopInvulnBlink();
        }

        private void Update()
        {
            if (!isPostHitBlinking)
            {
                return;
            }

            if (healthComponent == null || !healthComponent.IsInvulnerable || healthComponent.IsDead)
            {
                StopInvulnBlink();
                return;
            }

            // 슬라이딩 중엔 깜빡임 일시 중지 (무적 슬라이딩 연출 유지)
            if (dashController != null && dashController.IsRolling)
            {
                SetSpriteAlpha(1f);
                return;
            }

            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0f)
            {
                blinkTimer = blinkInterval;
                blinkDimState = !blinkDimState;
                SetSpriteAlpha(blinkDimState ? blinkAlpha : 1f);
            }
        }

        private void HandleDamaged(float damageAmount, Vector2 hitDirection)
        {
            if (healthComponent != null && healthComponent.IsDead)
            {
                return;
            }

            // 진행 중인 활 차지 / 스텝대시 중단
            bowAttack?.CancelCharge();
            if (dashController != null && dashController.IsStepDashing)
            {
                dashController.CancelActiveAction(applyEndVelocityMultiplier: false);
            }

            // 넉백 방향 계산 (피격 방향이 명확하면 그 방향으로 밀림, 수직 피격이면 바라보는 반대 방향으로 밀림)
            float pushDirX;
            if (Mathf.Abs(hitDirection.x) > 0.05f)
            {
                pushDirX = Mathf.Sign(hitDirection.x);
            }
            else
            {
                int currentFacing = facing != null ? facing.FacingDirection : 1;
                pushDirX = -currentFacing;
            }

            Vector2 knockbackVelocity = new Vector2(
                pushDirX * knockbackHorizontalSpeed,
                knockbackVerticalSpeed
            );

            motor?.ApplyExternalImpulse(knockbackVelocity, hitstunControlLockDuration);

            if (enableInvulnBlink)
            {
                isPostHitBlinking = true;
                blinkTimer = blinkInterval;
                blinkDimState = true;
                SetSpriteAlpha(blinkAlpha);
            }

            if (hitstopDuration > 0f)
            {
                if (hitstopCoroutine != null)
                {
                    StopCoroutine(hitstopCoroutine);
                }
                hitstopCoroutine = StartCoroutine(HitstopRoutine(hitstopDuration));
            }
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            hitstopCoroutine = null;
        }

        private void StopInvulnBlink()
        {
            isPostHitBlinking = false;
            blinkDimState = false;
            SetSpriteAlpha(1f);
        }

        private void SetSpriteAlpha(float alpha)
        {
            if (spriteRenderer == null)
            {
                return;
            }

            Color c = spriteRenderer.color;
            if (!Mathf.Approximately(c.a, alpha))
            {
                c.a = alpha;
                spriteRenderer.color = c;
            }
        }
    }
}
