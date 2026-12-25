using System;
using UnityEngine;

namespace MySecondTry.Player
{
    public enum PlayerAbilityType
    {
        // Movement
        StepDash,
        ArrowDoubleJump,

        // Bow & Arrow
        AutoRecall,
        ChargeShot,

        // Combat & Equipment Items
        ShoulderBash
    }

    public class PlayerAbilityUnlocks : MonoBehaviour
    {
        [Header("Movement Abilities")]
        [Tooltip("스텝 대시 (방향키 더블탭 빠른 돌진)")]
        [SerializeField] private bool isStepDashUnlocked = false;

        [Tooltip("화살 더블점프 (공중에서 S + 좌클릭 반동 점프)")]
        [SerializeField] private bool isArrowDoubleJumpUnlocked = false;

        [Header("Bow & Arrow Abilities")]
        [Tooltip("화살 자동회수 (바닥/벽에 박히거나 적에게서 뽑힌 화살이 일정 시간 후 빛나며 손으로 날아옴)")]
        [SerializeField] private bool isAutoRecallUnlocked = false;

        [Tooltip("활 차지샷 (좌클릭 유지 시 풀차지 히트스캔 직선 사격 가능)")]
        [SerializeField] private bool isChargeShotUnlocked = false;

        [Header("Combat & Equipment Items")]
        [Tooltip("어깨뽕 아이템 (스텝 대시 및 스텝 대시 점프 시 적에게 몸통박치기 + 화살 전부 뽑아내기 발동)")]
        [SerializeField] private bool isShoulderBashUnlocked = false;

        public bool IsStepDashUnlocked => isStepDashUnlocked;
        public bool IsArrowDoubleJumpUnlocked => isArrowDoubleJumpUnlocked;
        public bool IsAutoRecallUnlocked => isAutoRecallUnlocked;
        public bool IsChargeShotUnlocked => isChargeShotUnlocked;
        public bool IsShoulderBashUnlocked => isShoulderBashUnlocked;

        public event Action<PlayerAbilityType> OnAbilityUnlocked;

        public bool IsUnlocked(PlayerAbilityType abilityType)
        {
            return abilityType switch
            {
                PlayerAbilityType.StepDash => isStepDashUnlocked,
                PlayerAbilityType.ArrowDoubleJump => isArrowDoubleJumpUnlocked,
                PlayerAbilityType.AutoRecall => isAutoRecallUnlocked,
                PlayerAbilityType.ChargeShot => isChargeShotUnlocked,
                PlayerAbilityType.ShoulderBash => isShoulderBashUnlocked,
                _ => false
            };
        }

        public void UnlockAbility(PlayerAbilityType abilityType)
        {
            switch (abilityType)
            {
                case PlayerAbilityType.StepDash:
                    if (isStepDashUnlocked) return;
                    isStepDashUnlocked = true;
                    break;

                case PlayerAbilityType.ArrowDoubleJump:
                    if (isArrowDoubleJumpUnlocked) return;
                    isArrowDoubleJumpUnlocked = true;
                    break;

                case PlayerAbilityType.AutoRecall:
                    if (isAutoRecallUnlocked) return;
                    isAutoRecallUnlocked = true;
                    break;

                case PlayerAbilityType.ChargeShot:
                    if (isChargeShotUnlocked) return;
                    isChargeShotUnlocked = true;
                    break;

                case PlayerAbilityType.ShoulderBash:
                    if (isShoulderBashUnlocked) return;
                    isShoulderBashUnlocked = true;
                    break;

                default:
                    return;
            }

            Debug.Log($"[PlayerAbilityUnlocks] 능력/아이템 해금: {abilityType}", this);
            OnAbilityUnlocked?.Invoke(abilityType);
        }

        public void LockAbility(PlayerAbilityType abilityType)
        {
            switch (abilityType)
            {
                case PlayerAbilityType.StepDash: isStepDashUnlocked = false; break;
                case PlayerAbilityType.ArrowDoubleJump: isArrowDoubleJumpUnlocked = false; break;
                case PlayerAbilityType.AutoRecall: isAutoRecallUnlocked = false; break;
                case PlayerAbilityType.ChargeShot: isChargeShotUnlocked = false; break;
                case PlayerAbilityType.ShoulderBash: isShoulderBashUnlocked = false; break;
            }
        }
    }
}
