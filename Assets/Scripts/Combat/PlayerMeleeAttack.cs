using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Core;
using MySecondTry.Player;

namespace MySecondTry.Combat
{
    public class PlayerMeleeAttack : MonoBehaviour
    {
        [Header("Required Data")]
        [Tooltip("근접 패링 공격의 데미지, 쿨타임, 히트박스 크기/패링 옵션을 담은 MeleeCombatData 에셋")]
        [SerializeField] private MeleeCombatData meleeData;

        [Header("References (Auto-Found if Empty)")]
        [Tooltip("우클릭 입력을 받는 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("지상 공격 중 이동속도를 줄일 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("지상/공중 여부를 확인할 PlayerGroundCheck")]
        [SerializeField] private PlayerGroundCheck groundCheck;

        [Tooltip("공격 방향(좌/우)을 참조할 PlayerFacing")]
        [SerializeField] private PlayerFacing facing;

        [Tooltip("구르기/스텝 대시 중 중복 입력을 막을 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("우클릭 시 진행 중인 활 차지를 취소할 PlayerBowAttack")]
        [SerializeField] private PlayerBowAttack bowAttack;

        [Tooltip("패링 성공 시 짧은 무적 시간을 부여할 HealthComponent")]
        [SerializeField] private HealthComponent playerHealth;

        [Tooltip("마우스 좌표를 월드 좌표로 변환할 카메라 (비워두면 Main Camera 자동 사용)")]
        [SerializeField] private Camera mainCamera;

        [Header("Debug Hitbox Sorting")]
        [Tooltip("Game 뷰 임시 히트박스의 정렬 순서 (숫자가 클수록 앞에 보임)")]
        [SerializeField] private int debugHitboxSortingOrder = 25;

        private readonly HashSet<IDamageable> hitTargetsThisSwing = new HashSet<IDamageable>();
        private readonly HashSet<IParryableProjectile> parriedProjectilesThisSwing = new HashSet<IParryableProjectile>();

        private float attackCooldownTimer;
        private float swingAnimTimer;
        private float hitboxActiveTimer;
        private int currentSwingDirection = 1;
        private bool appliedGroundSlowdown;
        private Coroutine hitstopCoroutine;

        private GameObject debugHitboxObject;
        private SpriteRenderer debugHitboxRenderer;
        private Sprite runtimeSquareSprite;
        private Texture2D runtimeSquareTexture;

        public bool IsAttacking => swingAnimTimer > 0f;
        public bool IsHitboxActive => hitboxActiveTimer > 0f;

        public event Action<int> OnMeleeSwingStarted;
        public event Action OnParrySucceeded;

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (bowAttack == null) bowAttack = GetComponent<PlayerBowAttack>();
            if (playerHealth == null) playerHealth = GetComponent<HealthComponent>();
            if (mainCamera == null) mainCamera = Camera.main;

            CreateDebugHitboxVisual();
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnMeleePressed += TryStartMeleeAttack;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnMeleePressed -= TryStartMeleeAttack;
            }

            if (hitstopCoroutine != null)
            {
                StopCoroutine(hitstopCoroutine);
                hitstopCoroutine = null;
                Time.timeScale = 1f;
            }

            EndActiveSwing();
        }

        private void OnDestroy()
        {
            if (debugHitboxObject != null)
            {
                Destroy(debugHitboxObject);
            }

            if (runtimeSquareSprite != null)
            {
                Destroy(runtimeSquareSprite);
            }

            if (runtimeSquareTexture != null)
            {
                Destroy(runtimeSquareTexture);
            }
        }

        private void Update()
        {
            if (attackCooldownTimer > 0f)
            {
                attackCooldownTimer -= Time.deltaTime;
            }

            if (hitboxActiveTimer > 0f)
            {
                hitboxActiveTimer -= Time.deltaTime;
                UpdateDebugHitboxTransform();

                if (hitboxActiveTimer <= 0f && debugHitboxRenderer != null)
                {
                    debugHitboxRenderer.enabled = false;
                }
            }

            if (swingAnimTimer > 0f)
            {
                swingAnimTimer -= Time.deltaTime;
                if (swingAnimTimer <= 0f)
                {
                    EndActiveSwing();
                }
            }
        }

        private void FixedUpdate()
        {
            if (hitboxActiveTimer <= 0f || meleeData == null)
            {
                return;
            }

            Vector2 center = GetHitboxCenter(currentSwingDirection);

            // 1. 투사체 패링 판정
            CheckProjectileParry(center);

            // 2. 적 근접 타격 판정
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, meleeData.HitboxSize, 0f, meleeData.EnemyLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable == null || hitTargetsThisSwing.Contains(damageable))
                {
                    continue;
                }

                hitTargetsThisSwing.Add(damageable);
                Vector2 swingDir = new Vector2(currentSwingDirection, 0f);
                damageable.TakeDamage(meleeData.AttackDamage, swingDir);

                EmbeddedArrowTracker arrowTracker = col.GetComponentInParent<EmbeddedArrowTracker>();
                if (arrowTracker != null && arrowTracker.StuckArrowCount > 0)
                {
                    arrowTracker.DislodgeOneArrow(swingDir);
                }
            }
        }

        private void CheckProjectileParry(Vector2 hitboxCenter)
        {
            Collider2D[] projHits = Physics2D.OverlapBoxAll(hitboxCenter, meleeData.HitboxSize, 0f, meleeData.ProjectileLayers);
            bool parriedAnyThisStep = false;
            Vector2 reflectDir = ResolveMouseAimDirection();

            for (int i = 0; i < projHits.Length; i++)
            {
                Collider2D col = projHits[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                IParryableProjectile parryable = col.GetComponentInParent<IParryableProjectile>();
                if (parryable == null || !parryable.CanBeParried || parriedProjectilesThisSwing.Contains(parryable))
                {
                    continue;
                }

                parriedProjectilesThisSwing.Add(parryable);
                parryable.OnParried(transform, reflectDir, meleeData.ParryReflectMode);
                parriedAnyThisStep = true;
            }

            if (parriedAnyThisStep)
            {
                HandleParrySuccess();
            }
        }

        private void HandleParrySuccess()
        {
            if (meleeData.ResetCooldownOnParry)
            {
                attackCooldownTimer = 0f;
            }

            if (playerHealth != null && meleeData.ParryInvulnerabilityDuration > 0f)
            {
                playerHealth.GrantTemporaryInvulnerability(meleeData.ParryInvulnerabilityDuration);
            }

            if (meleeData.ParryHitstopDuration > 0f)
            {
                if (hitstopCoroutine != null)
                {
                    StopCoroutine(hitstopCoroutine);
                }
                hitstopCoroutine = StartCoroutine(HitstopRoutine(meleeData.ParryHitstopDuration));
            }

            OnParrySucceeded?.Invoke();
        }

        private IEnumerator HitstopRoutine(float duration)
        {
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
            hitstopCoroutine = null;
        }

        private void TryStartMeleeAttack()
        {
            if (meleeData == null || attackCooldownTimer > 0f)
            {
                return;
            }

            if (dashController != null && dashController.IsRolling)
            {
                return;
            }

            bowAttack?.CancelCharge();

            attackCooldownTimer = meleeData.AttackCooldown;
            swingAnimTimer = Mathf.Max(meleeData.SwingAnimationDuration, meleeData.HitboxActiveDuration);
            hitboxActiveTimer = meleeData.HitboxActiveDuration;
            currentSwingDirection = ResolveMouseHorizontalDirection();
            if (facing != null)
            {
                facing.SetFacingLocked(false);
                facing.SetFacing(currentSwingDirection);
                facing.SetFacingLocked(true);
            }
            hitTargetsThisSwing.Clear();
            parriedProjectilesThisSwing.Clear();

            bool isGrounded = groundCheck != null && groundCheck.IsGrounded;
            if (isGrounded)
            {
                motor?.SetMoveSpeedMultiplier(meleeData.GroundAttackMoveSpeedMultiplier);
                appliedGroundSlowdown = true;
            }
            else
            {
                appliedGroundSlowdown = false;
            }

            ShowDebugHitbox();
            OnMeleeSwingStarted?.Invoke(0);
        }

        private void EndActiveSwing()
        {
            swingAnimTimer = 0f;
            hitboxActiveTimer = 0f;
            facing?.SetFacingLocked(false);
            hitTargetsThisSwing.Clear();
            parriedProjectilesThisSwing.Clear();

            if (appliedGroundSlowdown)
            {
                appliedGroundSlowdown = false;
                if (bowAttack == null || (!bowAttack.IsCharging && !bowAttack.IsNocking))
                {
                    motor?.ResetMoveSpeedMultiplier();
                }
            }

            if (debugHitboxRenderer != null)
            {
                debugHitboxRenderer.enabled = false;
            }
        }

        private void ShowDebugHitbox()
        {
            if (debugHitboxRenderer == null || meleeData == null || !meleeData.ShowDebugHitbox)
            {
                return;
            }

            debugHitboxRenderer.color = meleeData.DebugHitboxColor;
            debugHitboxRenderer.enabled = true;
            UpdateDebugHitboxTransform();
        }

        private void UpdateDebugHitboxTransform()
        {
            if (debugHitboxObject == null || meleeData == null)
            {
                return;
            }

            Vector2 center = GetHitboxCenter(currentSwingDirection);
            debugHitboxObject.transform.position = new Vector3(center.x, center.y, 0f);
            debugHitboxObject.transform.localScale = new Vector3(meleeData.HitboxSize.x, meleeData.HitboxSize.y, 1f);
        }

        private Vector2 GetHitboxCenter(int direction)
        {
            Vector2 offset = meleeData != null ? meleeData.HitboxOffset : Vector2.right;
            return (Vector2)transform.position + new Vector2(offset.x * direction, offset.y);
        }

        private Vector2 ResolveMouseAimDirection()
        {
            if (inputReader != null)
            {
                if (mainCamera == null)
                {
                    mainCamera = Camera.main;
                }

                if (mainCamera != null)
                {
                    Vector3 screenPos = new Vector3(
                        inputReader.AimScreenPosition.x,
                        inputReader.AimScreenPosition.y,
                        -mainCamera.transform.position.z
                    );
                    Vector3 worldMouse = mainCamera.ScreenToWorldPoint(screenPos);
                    Vector2 dir = (Vector2)(worldMouse - transform.position);
                    if (dir.sqrMagnitude > 0.001f)
                    {
                        return dir.normalized;
                    }
                }
            }

            return new Vector2(currentSwingDirection, 0f);
        }

        private int ResolveMouseHorizontalDirection()
        {
            Vector2 aimDir = ResolveMouseAimDirection();
            return aimDir.x >= 0f ? 1 : -1;
        }

        private void CreateDebugHitboxVisual()
        {
            runtimeSquareTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            runtimeSquareTexture.SetPixel(0, 0, Color.white);
            runtimeSquareTexture.Apply();

            runtimeSquareSprite = Sprite.Create(
                runtimeSquareTexture,
                new Rect(0, 0, 1, 1),
                new Vector2(0.5f, 0.5f),
                1f
            );

            debugHitboxObject = new GameObject("MeleeDebugHitbox");
            debugHitboxRenderer = debugHitboxObject.AddComponent<SpriteRenderer>();
            debugHitboxRenderer.sprite = runtimeSquareSprite;
            debugHitboxRenderer.sortingOrder = debugHitboxSortingOrder;
            debugHitboxRenderer.enabled = false;
        }
    }
}
