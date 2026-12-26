using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MySecondTry.Player
{
    public class PlayerInputReader : MonoBehaviour
    {
        [Header("Input Asset")]
        [Tooltip("InputSystem_Actions 에셋 참조")]
        [SerializeField] private InputActionAsset inputActions;

        [Tooltip("더블탭 판정 시간을 읽어올 이동 데이터")]
        [SerializeField] private PlayerMovementData movementData;

        [Header("Action Names (Rebind-Safe)")]
        [Tooltip("InputSystem_Actions 안의 액션 맵 이름 (기본: Player)")]
        [SerializeField] private string actionMapName = "Player";
        [Tooltip("좌우 이동 액션 이름")]
        [SerializeField] private string moveActionName = "Move";
        [Tooltip("점프 액션 이름")]
        [SerializeField] private string jumpActionName = "Jump";
        [Tooltip("구르기 액션 이름")]
        [SerializeField] private string rollActionName = "Roll";
        [Tooltip("마우스 조준 좌표 액션 이름")]
        [SerializeField] private string aimPositionActionName = "AimPosition";
        [Tooltip("활 발사/차지 액션 이름 (기본: 좌클릭)")]
        [SerializeField] private string bowAttackActionName = "BowAttack";
        [Tooltip("근접 공격 액션 이름 (기본: 우클릭)")]
        [SerializeField] private string meleeAttackActionName = "MeleeAttack";
        [Tooltip("퍼즐 영역 내 화살 일괄 회수 액션 이름 (기본: G)")]
        [SerializeField] private string recallArrowsActionName = "RecallArrows";
        [Tooltip("퍼즐 영역 리셋 액션 이름 (기본: H)")]
        [SerializeField] private string resetPuzzleActionName = "ResetPuzzle";
        [Tooltip("활 차지샷 활성화 ON/OFF 전환 액션 이름 (기본: Q)")]
        [SerializeField] private string toggleChargeModeActionName = "ToggleChargeMode";
        [Tooltip("표지판 읽기, 아이템 줍기 등 범용 상호작용 액션 이름 (기본: Z)")]
        [SerializeField] private string interactActionName = "Interact";

        [Header("Double-Tap Detection")]
        [Tooltip("좌/우 방향 입력으로 인정할 최소 축 크기")]
        [Range(0.1f, 0.95f)]
        [SerializeField] private float horizontalPressThreshold = 0.5f;

        [Tooltip("movementData가 없을 때 사용할 기본 더블탭 인정 시간(초)")]
        [Range(0.05f, 0.5f)]
        [SerializeField] private float fallbackDoubleTapWindow = 0.25f;

        private InputActionMap playerMap;
        private InputAction moveAction;
        private InputAction jumpAction;
        private InputAction rollAction;
        private InputAction aimPositionAction;
        private InputAction bowAttackAction;
        private InputAction meleeAttackAction;
        private InputAction recallArrowsAction;
        private InputAction resetPuzzleAction;
        private InputAction toggleChargeModeAction;
        private InputAction interactAction;

        private int previousHorizontalSign;
        private int lastTapDirection;
        private float lastTapTime = -999f;

        public Vector2 MoveInput { get; private set; }
        public float HorizontalInput => MoveInput.x;
        public float VerticalInput => MoveInput.y;
        public Vector2 AimScreenPosition { get; private set; }
        public bool IsBowHeld { get; private set; }
        public bool IsRecallArrowsHeld => recallArrowsAction != null && recallArrowsAction.IsPressed();
        public bool IsResetPuzzleHeld => resetPuzzleAction != null && resetPuzzleAction.IsPressed();

        public event Action OnJumpPressed;
        public event Action OnJumpReleased;
        public event Action OnRollPressed;
        public event Action<int> OnStepDashRequested;
        public event Action OnBowPressed;
        public event Action OnBowReleased;
        public event Action OnMeleePressed;
        public event Action OnToggleChargeModePressed;
        public event Action OnInteractPressed;

        private void Awake()
        {
            if (inputActions == null)
            {
                Debug.LogError("[PlayerInputReader] InputActionAsset이 할당되지 않았습니다.", this);
                return;
            }

            playerMap = inputActions.FindActionMap(actionMapName, throwIfNotFound: false);
            if (playerMap == null)
            {
                Debug.LogError($"[PlayerInputReader] '{actionMapName}' ActionMap을 찾을 수 없습니다.", this);
                return;
            }

            moveAction = playerMap.FindAction(moveActionName, throwIfNotFound: false);
            jumpAction = playerMap.FindAction(jumpActionName, throwIfNotFound: false);
            rollAction = playerMap.FindAction(rollActionName, throwIfNotFound: false);
            aimPositionAction = playerMap.FindAction(aimPositionActionName, throwIfNotFound: false);
            bowAttackAction = playerMap.FindAction(bowAttackActionName, throwIfNotFound: false);
            meleeAttackAction = playerMap.FindAction(meleeAttackActionName, throwIfNotFound: false);
            recallArrowsAction = playerMap.FindAction(recallArrowsActionName, throwIfNotFound: false);
            resetPuzzleAction = playerMap.FindAction(resetPuzzleActionName, throwIfNotFound: false);
            toggleChargeModeAction = playerMap.FindAction(toggleChargeModeActionName, throwIfNotFound: false);
            interactAction = playerMap.FindAction(interactActionName, throwIfNotFound: false);
        }

        private void OnEnable()
        {
            if (playerMap == null)
            {
                return;
            }

            if (jumpAction != null)
            {
                jumpAction.performed += HandleJumpPerformed;
                jumpAction.canceled += HandleJumpCanceled;
            }

            if (rollAction != null)
            {
                rollAction.performed += HandleRollPerformed;
            }

            if (bowAttackAction != null)
            {
                bowAttackAction.started += HandleBowStarted;
                bowAttackAction.canceled += HandleBowCanceled;
            }

            if (meleeAttackAction != null)
            {
                meleeAttackAction.performed += HandleMeleePerformed;
            }

            if (toggleChargeModeAction != null)
            {
                toggleChargeModeAction.performed += HandleToggleChargeModePerformed;
            }

            if (interactAction != null)
            {
                interactAction.performed += HandleInteractPerformed;
            }

            playerMap.Enable();
        }

        private void OnDisable()
        {
            if (jumpAction != null)
            {
                jumpAction.performed -= HandleJumpPerformed;
                jumpAction.canceled -= HandleJumpCanceled;
            }

            if (rollAction != null)
            {
                rollAction.performed -= HandleRollPerformed;
            }

            if (bowAttackAction != null)
            {
                bowAttackAction.started -= HandleBowStarted;
                bowAttackAction.canceled -= HandleBowCanceled;
            }

            if (meleeAttackAction != null)
            {
                meleeAttackAction.performed -= HandleMeleePerformed;
            }

            if (toggleChargeModeAction != null)
            {
                toggleChargeModeAction.performed -= HandleToggleChargeModePerformed;
            }

            if (interactAction != null)
            {
                interactAction.performed -= HandleInteractPerformed;
            }

            playerMap?.Disable();
            MoveInput = Vector2.zero;
            IsBowHeld = false;
            previousHorizontalSign = 0;
        }

        private void Update()
        {
            if (aimPositionAction != null)
            {
                AimScreenPosition = aimPositionAction.ReadValue<Vector2>();
            }

            if (moveAction == null)
            {
                return;
            }

            MoveInput = moveAction.ReadValue<Vector2>();
            DetectHorizontalDoubleTap(MoveInput.x);
        }

        private void DetectHorizontalDoubleTap(float horizontal)
        {
            int currentSign = 0;
            if (horizontal >= horizontalPressThreshold)
            {
                currentSign = 1;
            }
            else if (horizontal <= -horizontalPressThreshold)
            {
                currentSign = -1;
            }

            if (currentSign != 0 && previousHorizontalSign == 0)
            {
                float window = movementData != null ? movementData.DoubleTapWindow : fallbackDoubleTapWindow;
                if (currentSign == lastTapDirection && (Time.time - lastTapTime) <= window)
                {
                    OnStepDashRequested?.Invoke(currentSign);
                    lastTapDirection = 0;
                    lastTapTime = -999f;
                }
                else
                {
                    lastTapDirection = currentSign;
                    lastTapTime = Time.time;
                }
            }

            previousHorizontalSign = currentSign;
        }

        private void HandleJumpPerformed(InputAction.CallbackContext context)
        {
            OnJumpPressed?.Invoke();
        }

        private void HandleJumpCanceled(InputAction.CallbackContext context)
        {
            OnJumpReleased?.Invoke();
        }

        private void HandleRollPerformed(InputAction.CallbackContext context)
        {
            OnRollPressed?.Invoke();
        }

        private void HandleBowStarted(InputAction.CallbackContext context)
        {
            IsBowHeld = true;
            OnBowPressed?.Invoke();
        }

        private void HandleBowCanceled(InputAction.CallbackContext context)
        {
            IsBowHeld = false;
            OnBowReleased?.Invoke();
        }

        private void HandleMeleePerformed(InputAction.CallbackContext context)
        {
            OnMeleePressed?.Invoke();
        }

        private void HandleToggleChargeModePerformed(InputAction.CallbackContext context)
        {
            OnToggleChargeModePressed?.Invoke();
        }

        private void HandleInteractPerformed(InputAction.CallbackContext context)
        {
            OnInteractPressed?.Invoke();
        }
    }
}
