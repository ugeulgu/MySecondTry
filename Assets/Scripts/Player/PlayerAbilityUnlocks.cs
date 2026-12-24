using System;
using UnityEngine;

namespace MySecondTry.Player
{
    public enum PlayerAbilityType
    {
        StepDash,
        ArrowDoubleJump
    }

    public class PlayerAbilityUnlocks : MonoBehaviour
    {
        [Header("시작 시 능력 해금 상태 (테스트 시 체크박스로 즉시 ON/OFF 가능)")]
        [Tooltip("체크하면 게임 시작부터 스텝 대시(더블탭)를 사용할 수 있습니다 (해제하면 아이템을 얻어야 해금)")]
        [SerializeField] private bool isStepDashUnlocked = false;

        [Tooltip("체크하면 게임 시작부터 화살 더블점프(공중에서 S + 좌클릭)를 사용할 수 있습니다 (해제하면 아이템을 얻어야 해금)")]
        [SerializeField] private bool isArrowDoubleJumpUnlocked = false;

        public bool IsStepDashUnlocked => isStepDashUnlocked;
        public bool IsArrowDoubleJumpUnlocked => isArrowDoubleJumpUnlocked;

        public event Action<PlayerAbilityType> OnAbilityUnlocked;

        public bool IsUnlocked(PlayerAbilityType abilityType)
        {
            return abilityType switch
            {
                PlayerAbilityType.StepDash => isStepDashUnlocked,
                PlayerAbilityType.ArrowDoubleJump => isArrowDoubleJumpUnlocked,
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

                default:
                    return;
            }

            Debug.Log($"[PlayerAbilityUnlocks] 능력 해금: {abilityType}", this);
            OnAbilityUnlocked?.Invoke(abilityType);
        }
    }
}
