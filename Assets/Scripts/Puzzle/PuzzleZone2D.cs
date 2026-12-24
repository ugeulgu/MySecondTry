using System;
using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Combat;
using MySecondTry.Player;

namespace MySecondTry.Puzzle
{
    [RequireComponent(typeof(Collider2D))]
    public class PuzzleZone2D : MonoBehaviour
    {
        [Header("퍼즐 클리어 & 리셋 설정")]
        [Tooltip("이 문이 열리면 퍼즐이 클리어되어 배경 오브젝트가 소멸하고 퍼즐 영역 규칙이 해제됩니다")]
        [SerializeField] private PuzzleDoor2D clearDoor;

        [Tooltip("H 키로 퍼즐을 리셋할 때 플레이어가 이동할 시작 지점 (비워두면 현재 위치 유지)")]
        [SerializeField] private Transform resetSpawnPoint;

        [Tooltip("퍼즐 리셋 시 함께 초기화할 버튼 목록 (비워두면 이 퍼즐 영역 안의 자식 버튼들을 자동 초기화)")]
        [SerializeField] private ArrowTargetSwitch[] switchesToReset;

        [Header("퍼즐 내 특수 조작 수치")]
        [Tooltip("G 키를 몇 초 동안 누르고 있어야 퍼즐 영역 안의 화살이 전부 회수되는지 설정 (기본 2초)")]
        [Min(0.1f)]
        [SerializeField] private float recallHoldDuration = 2.0f;

        [Tooltip("H 키를 몇 초 동안 누르고 있어야 퍼즐이 리셋되는지 설정 (기본 2초)")]
        [Min(0.1f)]
        [SerializeField] private float resetHoldDuration = 2.0f;

        [Tooltip("퍼즐 영역 안 화살이 경계 밖으로 나가지 않도록 안쪽으로 살짝 여유를 두는 거리")]
        [Min(0f)]
        [SerializeField] private float boundaryPadding = 0.15f;

        private Collider2D zoneCollider;
        private readonly List<ArrowProjectile2D> zoneArrows = new List<ArrowProjectile2D>();

        private PlayerBowAttack playerBow;
        private PlayerInputReader playerInput;
        private PlayerMotor2D playerMotor;
        private PlayerDash2D playerDash;
        private PlayerWallCling2D playerWallCling;
        private Rigidbody2D playerRb;

        private bool isPlayerInside;
        private bool isCleared;
        private float recallHoldTimer;
        private float resetHoldTimer;

        public bool IsCleared => isCleared;

        public event Action<float> OnRecallHoldProgress;
        public event Action<float> OnResetHoldProgress;
        public event Action OnPuzzleCleared;

        private void Awake()
        {
            zoneCollider = GetComponent<Collider2D>();
            if (zoneCollider != null)
            {
                zoneCollider.isTrigger = true;
            }
        }

        private void OnEnable()
        {
            if (clearDoor != null)
            {
                clearDoor.OnDoorOpened += HandleDoorOpened;
            }
        }

        private void OnDisable()
        {
            if (clearDoor != null)
            {
                clearDoor.OnDoorOpened -= HandleDoorOpened;
            }

            if (isPlayerInside && playerBow != null)
            {
                playerBow.OnArrowFired -= HandlePlayerArrowFired;
                playerBow.ClearActivePuzzleZone(this);
            }

            isPlayerInside = false;
        }

        private void Update()
        {
            if (!isPlayerInside || isCleared || playerInput == null)
            {
                return;
            }

            UpdateRecallHold();
            UpdateResetHold();
        }

        public void RegisterArrow(ArrowProjectile2D arrow)
        {
            if (arrow != null && !zoneArrows.Contains(arrow))
            {
                zoneArrows.Add(arrow);
            }
        }

        public bool IsPointInsideBounds(Vector2 point)
        {
            if (zoneCollider == null)
            {
                return true;
            }

            Bounds b = zoneCollider.bounds;
            return point.x >= b.min.x + boundaryPadding
                && point.x <= b.max.x - boundaryPadding
                && point.y >= b.min.y + boundaryPadding
                && point.y <= b.max.y - boundaryPadding;
        }

        public Vector2 ClampPointToBounds(Vector2 point)
        {
            if (zoneCollider == null)
            {
                return point;
            }

            Bounds b = zoneCollider.bounds;
            float x = Mathf.Clamp(point.x, b.min.x + boundaryPadding, b.max.x - boundaryPadding);
            float y = Mathf.Clamp(point.y, b.min.y + boundaryPadding, b.max.y - boundaryPadding);
            return new Vector2(x, y);
        }

        private void UpdateRecallHold()
        {
            if (playerInput.IsRecallArrowsHeld)
            {
                recallHoldTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(recallHoldTimer / Mathf.Max(0.1f, recallHoldDuration));
                OnRecallHoldProgress?.Invoke(progress);

                if (recallHoldTimer >= recallHoldDuration)
                {
                    RecallAllZoneArrows();
                    recallHoldTimer = 0f;
                    OnRecallHoldProgress?.Invoke(0f);
                }
            }
            else if (recallHoldTimer > 0f)
            {
                recallHoldTimer = 0f;
                OnRecallHoldProgress?.Invoke(0f);
            }
        }

        private void UpdateResetHold()
        {
            if (playerInput.IsResetPuzzleHeld)
            {
                resetHoldTimer += Time.deltaTime;
                float progress = Mathf.Clamp01(resetHoldTimer / Mathf.Max(0.1f, resetHoldDuration));
                OnResetHoldProgress?.Invoke(progress);

                if (resetHoldTimer >= resetHoldDuration)
                {
                    ResetPuzzle();
                    resetHoldTimer = 0f;
                    OnResetHoldProgress?.Invoke(0f);
                }
            }
            else if (resetHoldTimer > 0f)
            {
                resetHoldTimer = 0f;
                OnResetHoldProgress?.Invoke(0f);
            }
        }

        public void RecallAllZoneArrows()
        {
            for (int i = zoneArrows.Count - 1; i >= 0; i--)
            {
                ArrowProjectile2D arrow = zoneArrows[i];
                if (arrow != null)
                {
                    arrow.ForceRecallFromPuzzle();
                }
            }

            zoneArrows.Clear();
        }

        public void ResetPuzzle()
        {
            RecallAllZoneArrows();

            if (switchesToReset != null && switchesToReset.Length > 0)
            {
                for (int i = 0; i < switchesToReset.Length; i++)
                {
                    switchesToReset[i]?.ResetSwitch();
                }
            }
            else
            {
                ArrowTargetSwitch[] childSwitches = GetComponentsInChildren<ArrowTargetSwitch>();
                for (int i = 0; i < childSwitches.Length; i++)
                {
                    childSwitches[i].ResetSwitch();
                }
            }

            if (resetSpawnPoint != null && playerMotor != null)
            {
                playerDash?.CancelActiveAction(false);
                playerWallCling?.ReleaseWallCling(0f);
                playerBow?.CancelCharge();

                if (playerRb != null)
                {
                    playerRb.linearVelocity = Vector2.zero;
                }

                playerMotor.transform.position = resetSpawnPoint.position;
            }
        }

        private void HandleDoorOpened()
        {
            if (isCleared)
            {
                return;
            }

            isCleared = true;
            RecallAllZoneArrows();

            if (playerBow != null)
            {
                playerBow.OnArrowFired -= HandlePlayerArrowFired;
                playerBow.ClearActivePuzzleZone(this);
            }

            isPlayerInside = false;
            OnPuzzleCleared?.Invoke();

            // 클리어한 퍼즐 영역은 배경 오브젝트가 소멸하여 더 이상 영향을 받지 않음
            gameObject.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isCleared)
            {
                return;
            }

            PlayerBowAttack bow = other.GetComponentInParent<PlayerBowAttack>();
            if (bow == null)
            {
                return;
            }

            isPlayerInside = true;
            playerBow = bow;
            playerInput = bow.GetComponent<PlayerInputReader>();
            playerMotor = bow.GetComponent<PlayerMotor2D>();
            playerDash = bow.GetComponent<PlayerDash2D>();
            playerWallCling = bow.GetComponent<PlayerWallCling2D>();
            playerRb = bow.GetComponent<Rigidbody2D>();

            playerBow.SetActivePuzzleZone(this);
            playerBow.OnArrowFired += HandlePlayerArrowFired;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerBowAttack bow = other.GetComponentInParent<PlayerBowAttack>();
            if (bow == null || bow != playerBow)
            {
                return;
            }

            isPlayerInside = false;
            recallHoldTimer = 0f;
            resetHoldTimer = 0f;
            playerBow.OnArrowFired -= HandlePlayerArrowFired;
            playerBow.ClearActivePuzzleZone(this);
        }

        private void HandlePlayerArrowFired(bool _)
        {
            if (recallHoldTimer > 0f)
            {
                recallHoldTimer = 0f;
                OnRecallHoldProgress?.Invoke(0f);
            }
        }
    }
}
