using System;
using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Core;
using MySecondTry.Player;

namespace MySecondTry.Combat
{
    public class PlayerShoulderBash : MonoBehaviour
    {
        [Header("연결 컴포넌트 (비워두면 자동 검색)")]
        [Tooltip("스텝 대시 시작/종료 이벤트를 구독할 PlayerDash2D")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("몸통박치기 반동을 플레이어에게 적용할 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("스텝 대시 점프 착지 여부를 확인할 PlayerGroundCheck")]
        [SerializeField] private PlayerGroundCheck groundCheck;

        [Tooltip("끈끈이벽에 붙는 순간 몸통박치기 상태를 종료할 PlayerWallCling2D")]
        [SerializeField] private PlayerWallCling2D wallCling;

        [Tooltip("어깨뽕 아이템 해금 여부를 확인할 PlayerAbilityUnlocks")]
        [SerializeField] private PlayerAbilityUnlocks abilityUnlocks;

        [Header("질량 기반 작용·반작용 반동 설정")]
        [Tooltip("플레이어의 기준 질량 (적의 질량과 비교해 서로 밀리는 비율이 자동 계산됨)")]
        [Min(0.05f)]
        [SerializeField] private float playerMass = 1.0f;

        [Tooltip("몸통박치기 충돌 시 발생하는 기본 총 힘 (이 힘이 질량 비율에 따라 나뉘어 적용됨)")]
        [Min(0f)]
        [SerializeField] private float baseBashForce = 14f;

        [Tooltip("플레이어가 뒤로 튕겨나는 반동 세기 개별 배율")]
        [Min(0f)]
        [SerializeField] private float playerRecoilMultiplier = 1.0f;

        [Tooltip("적이 앞으로 밀려나는 넉백 세기 개별 배율")]
        [Min(0f)]
        [SerializeField] private float enemyKnockbackMultiplier = 1.0f;

        [Tooltip("플레이어가 반동으로 튕겨날 때 살짝 위로 뜨는 힘")]
        [Min(0f)]
        [SerializeField] private float playerRecoilUpwardLift = 3.5f;

        [Tooltip("적이 밀려날 때 살짝 위로 뜨는 힘 (적에 Dynamic Rigidbody2D가 있을 때 적용)")]
        [Min(0f)]
        [SerializeField] private float enemyKnockbackUpwardLift = 2.0f;

        [Tooltip("플레이어가 반동을 받은 직후 이동 입력을 잠깐 잠그는 시간(초)")]
        [Min(0f)]
        [SerializeField] private float playerRecoilControlLockDuration = 0.14f;

        [Tooltip("적에 KnockbackReceiver2D가 없을 때 사용할 기본 질량")]
        [Min(0.05f)]
        [SerializeField] private float fallbackEnemyMass = 1.0f;

        [Tooltip("나무벽·강철벽에 몸통박치기했을 때 플레이어가 튕겨나는 반동 배율")]
        [Min(0f)]
        [SerializeField] private float wallBashRecoilMultiplier = 0.85f;

        [Tooltip("어깨뽕으로 유리 플랫폼을 깨뜨렸을 때 플레이어가 튕겨나는 반동 배율 (0이면 반동 없이 그대로 돌파)")]
        [Min(0f)]
        [SerializeField] private float glassBreakRecoilMultiplier = 0.65f;

        [Header("몸통박치기 판정 설정")]
        [Tooltip("캐릭터 중심 기준 몸통박치기 판정 박스 오프셋 (X는 대시 방향에 따라 자동 반전)")]
        [SerializeField] private Vector2 bashBoxOffset = new Vector2(0.45f, 0f);

        [Tooltip("몸통박치기 판정 박스 크기")]
        [SerializeField] private Vector2 bashBoxSize = new Vector2(1.1f, 1.4f);

        [Tooltip("몸통박치기로 화살을 털어낼 적의 레이어 (예: Enemy, 테스트 시 Everything 가능)")]
        [SerializeField] private LayerMask enemyLayers = ~0;

        [Header("디버그 기즈모")]
        [Tooltip("Scene 뷰에서 몸통박치기 판정 박스를 표시할 색상")]
        [SerializeField] private Color gizmoColor = new Color(0.2f, 0.9f, 1f, 0.8f);

        private readonly HashSet<Transform> bashedTargetsThisDash = new HashSet<Transform>();
        private bool isBashing;
        private bool isBashFromDashJump;
        private float dashJumpGraceTimer;
        private int bashDirection = 1;

        public bool IsShoulderBashing => isBashing;
        public event Action<float> OnBashImpact;

        private void Awake()
        {
            if (dashController == null)
            {
                dashController = GetComponent<PlayerDash2D>();
            }

            if (motor == null)
            {
                motor = GetComponent<PlayerMotor2D>();
            }

            if (groundCheck == null)
            {
                groundCheck = GetComponent<PlayerGroundCheck>();
            }

            if (wallCling == null)
            {
                wallCling = GetComponent<PlayerWallCling2D>();
            }

            if (abilityUnlocks == null)
            {
                abilityUnlocks = GetComponent<PlayerAbilityUnlocks>();
            }
        }

        private void OnEnable()
        {
            if (dashController != null)
            {
                dashController.OnStepDashStarted += HandleStepDashStarted;
                dashController.OnStepDashEnded += HandleStepDashEnded;
            }

            if (motor != null)
            {
                motor.OnStepDashJumped += HandleStepDashJumped;
            }

            if (wallCling != null)
            {
                wallCling.OnWallClingStarted += HandleWallClingStarted;
            }
        }

        private void OnDisable()
        {
            if (dashController != null)
            {
                dashController.OnStepDashStarted -= HandleStepDashStarted;
                dashController.OnStepDashEnded -= HandleStepDashEnded;
            }

            if (motor != null)
            {
                motor.OnStepDashJumped -= HandleStepDashJumped;
            }

            if (wallCling != null)
            {
                wallCling.OnWallClingStarted -= HandleWallClingStarted;
            }

            isBashing = false;
            isBashFromDashJump = false;
            bashedTargetsThisDash.Clear();
        }

        private void FixedUpdate()
        {
            if (!isBashing)
            {
                return;
            }

            if (isBashFromDashJump)
            {
                if (dashJumpGraceTimer > 0f)
                {
                    dashJumpGraceTimer -= Time.fixedDeltaTime;
                }
                else if (groundCheck != null && groundCheck.IsGrounded)
                {
                    EndBash();
                    return;
                }
            }

            Vector2 center = GetBoxCenter(bashDirection);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, bashBoxSize, 0f, enemyLayers);

            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                EmbeddedArrowTracker tracker = col.GetComponentInParent<EmbeddedArrowTracker>();
                KnockbackReceiver2D knockbackReceiver = col.GetComponentInParent<KnockbackReceiver2D>();
                WallSurface wallSurface = col.GetComponentInParent<WallSurface>();
                BreakableGlassPlatform2D breakableGlass = col.GetComponentInParent<BreakableGlassPlatform2D>();

                if (breakableGlass != null && !breakableGlass.IsBroken)
                {
                    if (bashedTargetsThisDash.Contains(breakableGlass.transform))
                    {
                        continue;
                    }

                    bashedTargetsThisDash.Add(breakableGlass.transform);
                    breakableGlass.Shatter(new Vector2(bashDirection, 0f));

                    if (glassBreakRecoilMultiplier > 0f)
                    {
                        ApplyRecoilWithMultiplier(glassBreakRecoilMultiplier);
                        EndBash();
                        break;
                    }

                    OnBashImpact?.Invoke(0.75f);
                    continue;
                }

                if (wallSurface != null && wallSurface.BashReaction == WallBashReaction.KnockbackPlayer)
                {
                    if (bashedTargetsThisDash.Contains(wallSurface.transform))
                    {
                        continue;
                    }

                    bashedTargetsThisDash.Add(wallSurface.transform);
                    ApplyWallBashRecoil();
                    EndBash();
                    break;
                }

                if (tracker == null && knockbackReceiver == null)
                {
                    continue;
                }

                Transform targetRoot = tracker != null ? tracker.transform : knockbackReceiver.transform;
                if (bashedTargetsThisDash.Contains(targetRoot))
                {
                    continue;
                }

                bashedTargetsThisDash.Add(targetRoot);

                if (tracker != null)
                {
                    tracker.DislodgeAllArrows(new Vector2(bashDirection, 0.35f));
                }

                ApplyActionReactionRecoil(knockbackReceiver);
                EndBash();
                break;
            }
        }

        private void ApplyActionReactionRecoil(KnockbackReceiver2D enemyReceiver)
        {
            bool enemyImmovable = enemyReceiver != null && enemyReceiver.IsImmovable;
            float enemyMass = enemyReceiver != null ? enemyReceiver.Mass : fallbackEnemyMass;

            float totalMass = Mathf.Max(0.05f, playerMass + enemyMass);
            float enemyRatio = enemyImmovable ? 0f : (playerMass / totalMass);
            float playerRatio = enemyImmovable ? 1f : (enemyMass / totalMass);

            if (enemyReceiver != null && !enemyImmovable)
            {
                float enemyHorizontal = bashDirection * baseBashForce * enemyRatio * enemyKnockbackMultiplier;
                float enemyVertical = enemyKnockbackUpwardLift * enemyRatio;
                enemyReceiver.ApplyKnockback(new Vector2(enemyHorizontal, enemyVertical));
            }

            if (dashController != null && dashController.IsStepDashing)
            {
                dashController.CancelActiveAction(applyEndVelocityMultiplier: false);
            }

            dashController?.ConsumeAllAirStepDashes(Mathf.Max(0.15f, playerRecoilControlLockDuration));

            float playerHorizontal = -bashDirection * baseBashForce * playerRatio * playerRecoilMultiplier;
            float playerVertical = playerRecoilUpwardLift * playerRatio;
            motor?.ApplyExternalImpulse(new Vector2(playerHorizontal, playerVertical), playerRecoilControlLockDuration);
            OnBashImpact?.Invoke(playerRatio);
        }

        private void ApplyWallBashRecoil()
        {
            ApplyRecoilWithMultiplier(wallBashRecoilMultiplier);
        }

        private void ApplyRecoilWithMultiplier(float multiplier)
        {
            if (dashController != null && dashController.IsStepDashing)
            {
                dashController.CancelActiveAction(applyEndVelocityMultiplier: false);
            }

            dashController?.ConsumeAllAirStepDashes(Mathf.Max(0.15f, playerRecoilControlLockDuration));

            float playerHorizontal = -bashDirection * baseBashForce * playerRecoilMultiplier * multiplier;
            float playerVertical = playerRecoilUpwardLift * multiplier;
            motor?.ApplyExternalImpulse(new Vector2(playerHorizontal, playerVertical), playerRecoilControlLockDuration);
            OnBashImpact?.Invoke(Mathf.Clamp01(multiplier));
        }

        private void HandleStepDashStarted(int direction)
        {
            if (abilityUnlocks != null && !abilityUnlocks.IsShoulderBashUnlocked)
            {
                return;
            }

            isBashing = true;
            isBashFromDashJump = false;
            bashDirection = direction >= 0 ? 1 : -1;
            bashedTargetsThisDash.Clear();
        }

        private void HandleStepDashEnded()
        {
            if (!isBashFromDashJump)
            {
                EndBash();
            }
        }

        private void HandleStepDashJumped(int direction)
        {
            if (abilityUnlocks != null && !abilityUnlocks.IsShoulderBashUnlocked)
            {
                return;
            }

            isBashing = true;
            isBashFromDashJump = true;
            dashJumpGraceTimer = 0.08f;
            bashDirection = direction >= 0 ? 1 : -1;
            bashedTargetsThisDash.Clear();
        }

        private void HandleWallClingStarted(int wallDirection)
        {
            EndBash();
        }

        private void EndBash()
        {
            isBashing = false;
            isBashFromDashJump = false;
            bashedTargetsThisDash.Clear();
        }

        private Vector2 GetBoxCenter(int direction)
        {
            return (Vector2)transform.position + new Vector2(bashBoxOffset.x * direction, bashBoxOffset.y);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = gizmoColor;
            int dir = Application.isPlaying ? bashDirection : 1;
            Vector2 center = GetBoxCenter(dir);
            Gizmos.DrawWireCube(new Vector3(center.x, center.y, 0f), new Vector3(bashBoxSize.x, bashBoxSize.y, 0.01f));
        }
    }
}
