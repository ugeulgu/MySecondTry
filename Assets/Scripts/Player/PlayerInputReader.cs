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
        [SerializeField] private string actionMapName = "Player";
        [SerializeField] private string moveActionName = "Move";
        [SerializeField] private string jumpActionName = "Jump";
        [SerializeField] private string rollActionName = "Roll";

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

        private int previousHorizontalSign;
        private int lastTapDirection;
        private float lastTapTime = -999f;

        public Vector2 MoveInput { get; private set; }
        public float HorizontalInput => MoveInput.x;

        public event Action OnJumpPressed;
        public event Action OnJumpReleased;
        public event Action OnRollPressed;
        public event Action<int> OnStepDashRequested;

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

            playerMap?.Disable();
            MoveInput = Vector2.zero;
            previousHorizontalSign = 0;
        }

        private void Update()
        {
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
    }
}
