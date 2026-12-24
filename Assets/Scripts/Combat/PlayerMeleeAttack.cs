using System;
using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Core;
using MySecondTry.Player;

namespace MySecondTry.Combat
{
    public class PlayerMeleeAttack : MonoBehaviour
    {
        private const int ComboLoopCount = 2;

        [Header("필수 데이터")]
        [Tooltip("근접 2타 공격의 데미지, 쿨타임, 히트박스 크기/색상을 담은 MeleeCombatData 에셋")]
        [SerializeField] private MeleeCombatData meleeData;

        [Header("연결 컴포넌트 (비워두면 같은 오브젝트에서 자동 검색)")]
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

        [Tooltip("마우스 좌표를 월드 좌표로 변환할 카메라 (비워두면 Main Camera 자동 사용)")]
        [SerializeField] private Camera mainCamera;

        [Header("디버그 히트박스 정렬")]
        [Tooltip("Game 뷰 임시 히트박스의 정렬 순서 (숫자가 클수록 앞에 보임)")]
        [SerializeField] private int debugHitboxSortingOrder = 25;

        private readonly HashSet<IDamageable> hitTargetsThisSwing = new HashSet<IDamageable>();

        private int comboIndex;
        private float attackCooldownTimer;
        private float comboResetTimer;
        private float hitboxActiveTimer;
        private int currentSwingDirection = 1;
        private float currentSwingDamage;
        private bool appliedGroundSlowdown;

        private GameObject debugHitboxObject;
        private SpriteRenderer debugHitboxRenderer;
        private Sprite runtimeSquareSprite;
        private Texture2D runtimeSquareTexture;

        public int CurrentComboIndex => comboIndex;
        public bool IsAttacking => hitboxActiveTimer > 0f;

        // 추후 Animator 연동 시 comboStep(0 = 1타, 1 = 2타)을 그대로 넘기면 됩니다.
        public event Action<int> OnMeleeSwingStarted;

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (bowAttack == null) bowAttack = GetComponent<PlayerBowAttack>();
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

            EndActiveHitbox();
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

            if (comboResetTimer > 0f)
            {
                comboResetTimer -= Time.deltaTime;
                if (comboResetTimer <= 0f)
                {
                    comboIndex = 0;
                }
            }

            if (hitboxActiveTimer > 0f)
            {
                hitboxActiveTimer -= Time.deltaTime;
                UpdateDebugHitboxTransform();

                if (hitboxActiveTimer <= 0f)
                {
                    EndActiveHitbox();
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
                damageable.TakeDamage(currentSwingDamage, new Vector2(currentSwingDirection, 0f));
            }
        }

        private void TryStartMeleeAttack()
        {
            if (meleeData == null || attackCooldownTimer > 0f)
            {
                return;
            }

            if (dashController != null && dashController.IsPerformingAction)
            {
                return;
            }

            bowAttack?.CancelCharge();

            int executedStep = comboIndex;
            comboIndex = (comboIndex + 1) % ComboLoopCount;

            attackCooldownTimer = meleeData.AttackCooldown;
            comboResetTimer = meleeData.ComboResetWindow;
            hitboxActiveTimer = meleeData.HitboxActiveDuration;
            currentSwingDirection = ResolveMouseHorizontalDirection();
            facing?.SetFacing(currentSwingDirection);
            currentSwingDamage = executedStep == 0 ? meleeData.Attack1Damage : meleeData.Attack2Damage;
            hitTargetsThisSwing.Clear();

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

            ShowDebugHitbox(executedStep);
            OnMeleeSwingStarted?.Invoke(executedStep);
        }

        private void EndActiveHitbox()
        {
            hitboxActiveTimer = 0f;
            hitTargetsThisSwing.Clear();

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

        private void ShowDebugHitbox(int comboStep)
        {
            if (debugHitboxRenderer == null || meleeData == null || !meleeData.ShowDebugHitbox)
            {
                return;
            }

            debugHitboxRenderer.color = comboStep == 0
                ? meleeData.Attack1DebugColor
                : meleeData.Attack2DebugColor;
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

        private int ResolveMouseHorizontalDirection()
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
                    return worldMouse.x >= transform.position.x ? 1 : -1;
                }
            }

            return facing != null ? facing.FacingDirection : 1;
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
