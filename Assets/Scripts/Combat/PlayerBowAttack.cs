using System;
using UnityEngine;
using MySecondTry.Player;
using MySecondTry.Puzzle;

namespace MySecondTry.Combat
{
    public class PlayerBowAttack : MonoBehaviour
    {
        [Header("필수 데이터 & 프리팹")]
        [Tooltip("활 전투의 모든 수치 파라미터가 들어있는 BowCombatData 에셋")]
        [SerializeField] private BowCombatData combatData;

        [Tooltip("일반 포물선 사격 시 발사할 화살 프리팹 (ArrowProjectile2D 컴포넌트 필수)")]
        [SerializeField] private ArrowProjectile2D arrowProjectilePrefab;

        [Tooltip("화살과 레이저가 발사되는 시작 위치 (보통 활 앞쪽 빈 오브젝트)")]
        [SerializeField] private Transform firePoint;

        [Header("연결 컴포넌트 (비워두면 같은 오브젝트에서 자동 검색)")]
        [Tooltip("마우스 조준과 좌클릭 입력을 받는 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("차지/시위 걸기 중 이동속도 감소 및 점프 캔슬을 연동할 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("구르기/스텝 대시 시 차지 캔슬 여부를 연동할 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("조준 방향으로 캐릭터를 바라보게 할 PlayerFacing")]
        [SerializeField] private PlayerFacing facing;

        [Tooltip("남은 화살 개수를 관리하는 ArrowInventory")]
        [SerializeField] private ArrowInventory arrowInventory;

        [Tooltip("예상 궤도 점선을 그리는 BowTrajectoryPreview")]
        [SerializeField] private BowTrajectoryPreview trajectoryPreview;

        [Tooltip("활 회전, 흰색 플래시, 떨림, 시위 화살 표시를 담당하는 BowVisualFeedback")]
        [SerializeField] private BowVisualFeedback bowVisualFeedback;

        [Header("카메라 및 레이저 연출 (선택 사항)")]
        [Tooltip("마우스 좌표를 월드 좌표로 변환할 카메라 (비워두면 Main Camera 자동 사용)")]
        [SerializeField] private Camera mainCamera;

        [Tooltip("풀차지 붉은 레이저에 쓸 머티리얼 (비워두면 기본 스프라이트 셰이더 자동 사용)")]
        [SerializeField] private Material optionalLaserMaterial;

        [Header("차지샷 모드 설정 (Q 키 토글)")]
        [Tooltip("체크하면 좌클릭 유지 시 풀차지 히트스캔이 활성화됩니다 (게임 중 Q 키로 언제든 ON/OFF 전환 가능)")]
        [SerializeField] private bool isChargeModeEnabled = true;

        private Collider2D playerCollider;
        private Rigidbody2D playerRb;
        private PlayerGroundCheck groundCheck;
        private PlayerWallCling2D wallCling;
        private PlayerAbilityUnlocks abilityUnlocks;
        private PuzzleZone2D activePuzzleZone;
        private int remainingAirArrowJumps;
        private bool isCharging;
        private bool isFullCharged;
        private float chargeTimer;
        private float nockTimer;
        private Vector2 currentAimDirection = Vector2.right;

        public bool IsCharging => isCharging;
        public bool IsFullCharged => isFullCharged;
        public bool IsChargeModeEnabled => isChargeModeEnabled;
        public bool IsNocking => nockTimer > 0f;
        public float ChargeProgress => combatData != null && combatData.FullChargeTime > 0f
            ? Mathf.Clamp01(chargeTimer / combatData.FullChargeTime)
            : 0f;

        public event Action<RaycastHit2D, float> OnHitscanHit;
        public event Action<bool> OnArrowFired;
        public event Action<bool> OnChargeModeChanged;

        private void Awake()
        {
            playerCollider = GetComponent<Collider2D>();
            playerRb = GetComponent<Rigidbody2D>();
            groundCheck = GetComponent<PlayerGroundCheck>();
            wallCling = GetComponent<PlayerWallCling2D>();
            abilityUnlocks = GetComponent<PlayerAbilityUnlocks>();

            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (dashController == null) dashController = GetComponent<PlayerDash2D>();
            if (facing == null) facing = GetComponent<PlayerFacing>();
            if (arrowInventory == null) arrowInventory = GetComponent<ArrowInventory>();
            if (trajectoryPreview == null) trajectoryPreview = GetComponent<BowTrajectoryPreview>();
            if (bowVisualFeedback == null) bowVisualFeedback = GetComponent<BowVisualFeedback>();
            if (mainCamera == null) mainCamera = Camera.main;
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnBowPressed += HandleBowPressed;
                inputReader.OnBowReleased += HandleBowReleased;
                inputReader.OnToggleChargeModePressed += HandleToggleChargeMode;
            }

            if (motor != null)
            {
                motor.OnJumped += HandlePlayerJumped;
            }

            if (dashController != null)
            {
                dashController.OnRollStarted += HandleRollStarted;
                dashController.OnStepDashStarted += HandleStepDashStarted;
            }

            if (arrowInventory != null)
            {
                arrowInventory.OnArrowCountChanged += HandleArrowCountChanged;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnBowPressed -= HandleBowPressed;
                inputReader.OnBowReleased -= HandleBowReleased;
                inputReader.OnToggleChargeModePressed -= HandleToggleChargeMode;
            }

            if (motor != null)
            {
                motor.OnJumped -= HandlePlayerJumped;
            }

            if (dashController != null)
            {
                dashController.OnRollStarted -= HandleRollStarted;
                dashController.OnStepDashStarted -= HandleStepDashStarted;
            }

            if (arrowInventory != null)
            {
                arrowInventory.OnArrowCountChanged -= HandleArrowCountChanged;
            }

            CancelCharge();
        }

        private void Start()
        {
            RefreshNockedArrowVisual();
        }

        public void SetActivePuzzleZone(PuzzleZone2D zone)
        {
            activePuzzleZone = zone;
        }

        public void ClearActivePuzzleZone(PuzzleZone2D zone)
        {
            if (activePuzzleZone == zone)
            {
                activePuzzleZone = null;
            }
        }

        private void Update()
        {
            UpdateAimDirection();

            if (combatData != null && groundCheck != null && groundCheck.IsGrounded)
            {
                remainingAirArrowJumps = combatData.MaxAirArrowJumps;
            }

            if (nockTimer > 0f)
            {
                nockTimer -= Time.deltaTime;
                if (nockTimer <= 0f)
                {
                    nockTimer = 0f;
                    if (!isCharging)
                    {
                        motor?.ResetMoveSpeedMultiplier();
                    }

                    RefreshNockedArrowVisual();

                    if (inputReader != null && inputReader.IsBowHeld)
                    {
                        HandleBowPressed();
                    }
                }
            }

            if (isCharging && combatData != null)
            {
                UpdateChargingState();
            }
        }

        private void UpdateAimDirection()
        {
            if (inputReader == null)
            {
                return;
            }

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
                if (mainCamera == null)
                {
                    return;
                }
            }

            Vector2 aimOrigin = (Vector2)transform.position;
            Vector3 screenPos = new Vector3(
                inputReader.AimScreenPosition.x,
                inputReader.AimScreenPosition.y,
                -mainCamera.transform.position.z
            );

            Vector3 worldMouse = mainCamera.ScreenToWorldPoint(screenPos);
            Vector2 delta = (Vector2)worldMouse - aimOrigin;

            if (delta.sqrMagnitude > 0.01f)
            {
                currentAimDirection = delta.normalized;
            }

            bool isClingingToWall = wallCling != null && wallCling.IsWallClinging;
            if (isCharging && !isClingingToWall && facing != null && Mathf.Abs(delta.x) > 0.15f)
            {
                facing.SetFacing(delta.x > 0f ? 1 : -1);
            }

            bowVisualFeedback?.SetAimDirection(currentAimDirection, isCharging, isFullCharged);
        }

        private void UpdateChargingState()
        {
            bool canChargeShot = abilityUnlocks == null || abilityUnlocks.IsChargeShotUnlocked;
            if (isChargeModeEnabled && canChargeShot)
            {
                chargeTimer += Time.deltaTime;

                if (!isFullCharged && chargeTimer >= combatData.FullChargeTime)
                {
                    isFullCharged = true;
                    bowVisualFeedback?.TriggerFullChargeReached();
                }
            }

            Vector2 origin = GetFireOrigin();
            if (isFullCharged)
            {
                trajectoryPreview?.ShowStraightHitscan(origin, currentAimDirection, transform);
            }
            else
            {
                trajectoryPreview?.ShowParabolic(origin, currentAimDirection, transform);
            }
        }

        private void HandleToggleChargeMode()
        {
            if (abilityUnlocks != null && !abilityUnlocks.IsChargeShotUnlocked)
            {
                return;
            }

            isChargeModeEnabled = !isChargeModeEnabled;

            if (!isChargeModeEnabled && isCharging)
            {
                chargeTimer = 0f;
                isFullCharged = false;
                bowVisualFeedback?.StopChargeFeedback();
            }

            Debug.Log($"[PlayerBowAttack] 차지샷 모드: {(isChargeModeEnabled ? "ON" : "OFF")}", this);
            OnChargeModeChanged?.Invoke(isChargeModeEnabled);
        }

        private void HandleBowPressed()
        {
            if (combatData == null || IsNocking)
            {
                return;
            }

            if (arrowInventory != null && !arrowInventory.HasArrows)
            {
                return;
            }

            if (dashController != null && dashController.IsRolling)
            {
                return;
            }

            if (TryPerformArrowDoubleJump())
            {
                return;
            }

            isCharging = true;
            isFullCharged = false;
            chargeTimer = 0f;

            motor?.SetMoveSpeedMultiplier(combatData.ChargeMoveSpeedMultiplier);
        }

        private bool TryPerformArrowDoubleJump()
        {
            if (combatData == null)
            {
                return false;
            }

            if (abilityUnlocks != null && !abilityUnlocks.IsArrowDoubleJumpUnlocked)
            {
                return false;
            }

            bool isAirborne = groundCheck != null && !groundCheck.IsGrounded;
            bool isHoldingDown = inputReader != null && inputReader.VerticalInput < -0.5f;
            if (!isAirborne || !isHoldingDown || remainingAirArrowJumps <= 0)
            {
                return false;
            }

            if (arrowInventory != null && !arrowInventory.TryConsumeArrow())
            {
                return false;
            }

            remainingAirArrowJumps--;

            if (arrowProjectilePrefab != null)
            {
                Vector2 spawnPos = (Vector2)transform.position + Vector2.down * 0.4f;
                ArrowProjectile2D arrow = Instantiate(arrowProjectilePrefab, spawnPos, Quaternion.identity);
                arrow.Launch(
                    Vector2.down,
                    combatData.NormalArrowSpeed,
                    combatData.NormalArrowGravityScale,
                    combatData.NormalArrowDamage,
                    combatData.ArrowLifetime,
                    playerCollider,
                    arrowInventory,
                    transform,
                    combatData,
                    activePuzzleZone,
                    isFullCharge: false
                );
            }

            float currentVx = playerRb != null ? playerRb.linearVelocity.x : 0f;
            motor?.ApplyExternalImpulse(new Vector2(currentVx, combatData.ArrowDoubleJumpVelocity), 0.04f);

            Vector2 vfxPos = (Vector2)transform.position + new Vector2(0f, combatData.ArrowJumpVfxYOffset);
            ArrowJumpBurstVFX.Spawn(vfxPos, combatData);

            OnArrowFired?.Invoke(false);
            StartNockingRoutine();
            return true;
        }

        private void HandleBowReleased()
        {
            if (!isCharging || combatData == null)
            {
                return;
            }

            bool wasFullCharged = isFullCharged;
            StopChargeStateOnly();

            if (arrowInventory != null && !arrowInventory.TryConsumeArrow())
            {
                motor?.ResetMoveSpeedMultiplier();
                return;
            }

            if (wasFullCharged)
            {
                FireHitscan();
            }
            else
            {
                FireNormalArrow();
            }

            bowVisualFeedback?.TriggerFireRecoil();
            OnArrowFired?.Invoke(wasFullCharged);
            StartNockingRoutine();
        }

        private void FireNormalArrow()
        {
            if (arrowProjectilePrefab == null)
            {
                Debug.LogWarning("[PlayerBowAttack] Arrow Projectile Prefab이 연결되지 않아 일반 화살을 생성할 수 없습니다.", this);
                return;
            }

            Vector2 origin = GetFireOrigin();
            ArrowProjectile2D arrow = Instantiate(arrowProjectilePrefab, origin, Quaternion.identity);
            arrow.Launch(
                currentAimDirection,
                combatData.NormalArrowSpeed,
                combatData.NormalArrowGravityScale,
                combatData.NormalArrowDamage,
                combatData.ArrowLifetime,
                playerCollider,
                arrowInventory,
                transform,
                combatData,
                activePuzzleZone,
                isFullCharge: false
            );
        }

        private void FireHitscan()
        {
            Vector2 origin = GetFireOrigin();
            Vector2 direction = currentAimDirection.normalized;
            float maxDistance = combatData.HitscanMaxDistance;
            Vector2 endPoint = origin + direction * maxDistance;
            RaycastHit2D validHit = default;
            bool didHit = false;

            RaycastHit2D[] hits = Physics2D.RaycastAll(origin, direction, maxDistance, combatData.HitscanHitLayers);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col.isTrigger)
                {
                    continue;
                }

                if (col.transform.IsChildOf(transform))
                {
                    continue;
                }

                endPoint = hits[i].point;
                validHit = hits[i];
                didHit = true;
                OnHitscanHit?.Invoke(hits[i], combatData.HitscanDamage);
                break;
            }

            if (activePuzzleZone != null && !activePuzzleZone.IsCleared && !activePuzzleZone.IsPointInsideBounds(endPoint))
            {
                endPoint = activePuzzleZone.ClampPointToBounds(endPoint);
                didHit = false;
            }

            HitscanBeamEffect.Spawn(
                origin,
                endPoint,
                combatData.LaserColor,
                combatData.LaserWidth,
                combatData.LaserFadeDuration,
                optionalLaserMaterial
            );

            if (arrowProjectilePrefab != null)
            {
                ArrowProjectile2D stuckArrow = Instantiate(arrowProjectilePrefab, endPoint, Quaternion.identity);
                stuckArrow.StickAtPoint(
                    endPoint,
                    direction,
                    didHit ? validHit.collider : null,
                    combatData.HitscanDamage,
                    arrowInventory,
                    transform,
                    combatData,
                    activePuzzleZone,
                    isFullCharge: true
                );
            }
        }

        private void StartNockingRoutine()
        {
            if (combatData.NockDuration <= 0f)
            {
                motor?.ResetMoveSpeedMultiplier();
                RefreshNockedArrowVisual();
                return;
            }

            nockTimer = combatData.NockDuration;
            motor?.SetMoveSpeedMultiplier(combatData.NockMoveSpeedMultiplier);
            RefreshNockedArrowVisual();
        }

        public void CancelCharge()
        {
            if (!isCharging)
            {
                return;
            }

            StopChargeStateOnly();

            if (!IsNocking)
            {
                motor?.ResetMoveSpeedMultiplier();
            }
        }

        private void StopChargeStateOnly()
        {
            isCharging = false;
            isFullCharged = false;
            chargeTimer = 0f;
            trajectoryPreview?.Hide();
            bowVisualFeedback?.StopChargeFeedback();
        }

        private void HandlePlayerJumped()
        {
            if (combatData != null && combatData.CancelChargeOnJump)
            {
                CancelCharge();
            }
        }

        private void HandleRollStarted(int direction)
        {
            if (combatData != null && combatData.CancelChargeOnRoll)
            {
                CancelCharge();
            }
        }

        private void HandleStepDashStarted(int direction)
        {
            if (combatData != null && combatData.CancelChargeOnStepDash)
            {
                CancelCharge();
            }
        }

        private void HandleArrowCountChanged(int current, int max)
        {
            RefreshNockedArrowVisual();
        }

        private void RefreshNockedArrowVisual()
        {
            bool hasArrow = arrowInventory == null || arrowInventory.HasArrows;
            bowVisualFeedback?.SetNockedArrowVisible(hasArrow && !IsNocking);
        }

        private Vector2 GetFireOrigin()
        {
            return firePoint != null ? (Vector2)firePoint.position : (Vector2)transform.position;
        }
    }
}
