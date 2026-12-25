using System;
using UnityEngine;
using MySecondTry.Core;

namespace MySecondTry.Combat
{
    public class HealthComponent : MonoBehaviour, IDamageable
    {
        [Header("체력 설정")]
        [Tooltip("최대 체력")]
        [Min(1f)]
        [SerializeField] private float maxHealth = 100f;

        [Tooltip("체크하면 체력이 0이 되어도 죽지 않는 테스트용 허수아비가 됩니다")]
        [SerializeField] private bool isImmortalDummy = true;

        [Tooltip("피격을 당한 직후 연속으로 맞지 않도록 주어지는 무적 시간(초)")]
        [Min(0f)]
        [SerializeField] private float postHitInvulnerabilityDuration = 0.5f;

        [Header("피격 깜빡임 연출")]
        [Tooltip("피격 시 흰색으로 깜빡일 스프라이트 렌더러 (비워두면 같은 오브젝트에서 자동 검색)")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Tooltip("피격 시 색상이 바뀌는 시간(초)")]
        [Min(0.01f)]
        [SerializeField] private float hitFlashDuration = 0.1f;

        [Tooltip("피격 시 잠깐 바뀔 색상")]
        [SerializeField] private Color hitFlashColor = Color.white;

        private float currentHealth;
        private Color originalColor = Color.white;
        private float flashTimer;
        private float postHitInvulnTimer;
        private bool externalInvulnerable;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public bool IsDead => !isImmortalDummy && currentHealth <= 0f;
        public bool IsInvulnerable => externalInvulnerable || postHitInvulnTimer > 0f;

        public event Action<float, float> OnHealthChanged;
        public event Action<float, Vector2> OnDamaged;
        public event Action OnDied;

        private void Awake()
        {
            currentHealth = maxHealth;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }
        }

        private void Start()
        {
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private void Update()
        {
            if (postHitInvulnTimer > 0f)
            {
                postHitInvulnTimer -= Time.deltaTime;
            }

            if (flashTimer <= 0f || spriteRenderer == null)
            {
                return;
            }

            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                spriteRenderer.color = originalColor;
            }
        }

        public void SetExternalInvulnerability(bool invulnerable)
        {
            externalInvulnerable = invulnerable;
        }

        public void GrantTemporaryInvulnerability(float duration)
        {
            if (duration > postHitInvulnTimer)
            {
                postHitInvulnTimer = duration;
            }
        }

        public void RestoreFullHealth()
        {
            currentHealth = maxHealth;
            postHitInvulnTimer = 0f;
            flashTimer = 0f;

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            OnHealthChanged?.Invoke(currentHealth, maxHealth);
        }

        public void TakeUnblockableDamage(float amount, Vector2 hitDirection)
        {
            if (amount <= 0f || IsDead)
            {
                return;
            }

            TriggerHitFlash();
            if (!isImmortalDummy && postHitInvulnerabilityDuration > 0f)
            {
                postHitInvulnTimer = postHitInvulnerabilityDuration;
            }

            OnDamaged?.Invoke(amount, hitDirection);

            if (isImmortalDummy)
            {
                Debug.Log($"[{name}] 허수아비 관통 피격! 데미지: {amount:0.#}", this);
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        public void KillInstant()
        {
            if (IsDead || isImmortalDummy)
            {
                return;
            }

            currentHealth = 0f;
            OnHealthChanged?.Invoke(currentHealth, maxHealth);
            OnDied?.Invoke();
        }

        public void TakeDamage(float amount, Vector2 hitDirection)
        {
            if (amount <= 0f || IsDead || IsInvulnerable)
            {
                return;
            }

            TriggerHitFlash();
            if (!isImmortalDummy && postHitInvulnerabilityDuration > 0f)
            {
                postHitInvulnTimer = postHitInvulnerabilityDuration;
            }

            OnDamaged?.Invoke(amount, hitDirection);

            if (isImmortalDummy)
            {
                Debug.Log($"[{name}] 허수아비 피격! 데미지: {amount:0.#}", this);
                return;
            }

            currentHealth = Mathf.Max(0f, currentHealth - amount);
            OnHealthChanged?.Invoke(currentHealth, maxHealth);

            if (currentHealth <= 0f)
            {
                OnDied?.Invoke();
            }
        }

        private void TriggerHitFlash()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            spriteRenderer.color = hitFlashColor;
            flashTimer = hitFlashDuration;
        }
    }
}
