using System.Collections.Generic;
using UnityEngine;
using MySecondTry.Core;

namespace MySecondTry.Player
{
    public class PlayerOneWayDrop2D : MonoBehaviour
    {
        [Header("References (Auto-Found if Empty)")]
        [Tooltip("S + Space 입력을 받을 PlayerInputReader")]
        [SerializeField] private PlayerInputReader inputReader;

        [Tooltip("현재 밟고 있는 발판을 확인할 PlayerGroundCheck")]
        [SerializeField] private PlayerGroundCheck groundCheck;

        [Tooltip("점프 입력을 취소하고 아래로 내려가게 할 PlayerMotor2D")]
        [SerializeField] private PlayerMotor2D motor;

        [Tooltip("충돌을 잠시 무시할 플레이어 Collider2D")]
        [SerializeField] private Collider2D playerCollider;

        [Tooltip("내려가기 시작 시 살짝 아래로 밀어줄 Rigidbody2D")]
        [SerializeField] private Rigidbody2D rb;

        [Header("Drop-Through Settings")]
        [Tooltip("S 키를 누르고 있다고 인정할 최소 수직 입력 크기")]
        [Range(0.2f, 0.95f)]
        [SerializeField] private float downInputThreshold = 0.5f;

        [Tooltip("발판 충돌을 무시하고 아래로 통과하는 시간(초)")]
        [Range(0.1f, 0.6f)]
        [SerializeField] private float dropThroughDuration = 0.28f;

        [Tooltip("내려가기 시작 순간 부여할 약한 하강 속도 (부드럽게 발판에서 떨어지도록 보정)")]
        [Min(0f)]
        [SerializeField] private float initialDropSpeed = 1.5f;

        private readonly List<(Collider2D platformCol, float restoreTime)> activeIgnoredPlatforms =
            new List<(Collider2D, float)>();

        private void Awake()
        {
            if (inputReader == null) inputReader = GetComponent<PlayerInputReader>();
            if (groundCheck == null) groundCheck = GetComponent<PlayerGroundCheck>();
            if (motor == null) motor = GetComponent<PlayerMotor2D>();
            if (playerCollider == null) playerCollider = GetComponent<Collider2D>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
        }

        private void OnEnable()
        {
            if (inputReader != null)
            {
                inputReader.OnJumpPressed += HandleJumpPressed;
            }
        }

        private void OnDisable()
        {
            if (inputReader != null)
            {
                inputReader.OnJumpPressed -= HandleJumpPressed;
            }

            RestoreAllIgnoredPlatforms();
        }

        private void Update()
        {
            if (activeIgnoredPlatforms.Count == 0)
            {
                return;
            }

            float now = Time.time;
            for (int i = activeIgnoredPlatforms.Count - 1; i >= 0; i--)
            {
                (Collider2D col, float restoreTime) entry = activeIgnoredPlatforms[i];
                if (now >= entry.restoreTime)
                {
                    if (playerCollider != null && entry.col != null)
                    {
                        Physics2D.IgnoreCollision(playerCollider, entry.col, false);
                    }
                    activeIgnoredPlatforms.RemoveAt(i);
                }
            }
        }

        private void HandleJumpPressed()
        {
            if (inputReader == null || groundCheck == null || playerCollider == null)
            {
                return;
            }

            if (!groundCheck.IsGrounded || inputReader.VerticalInput > -downInputThreshold)
            {
                return;
            }

            Collider2D platformCol = groundCheck.CurrentGroundCollider;
            if (!IsDroppableOneWayPlatform(platformCol))
            {
                return;
            }

            motor?.ConsumePendingJumpPress();
            BeginDropThrough(platformCol);
        }

        private bool IsDroppableOneWayPlatform(Collider2D col)
        {
            if (col == null)
            {
                return false;
            }

            OneWayPlatform2D oneWay = col.GetComponentInParent<OneWayPlatform2D>();
            if (oneWay != null)
            {
                return oneWay.AllowDropThrough;
            }

            PlatformEffector2D effector = col.GetComponent<PlatformEffector2D>();
            return effector != null && effector.useOneWay && col.usedByEffector;
        }

        private void BeginDropThrough(Collider2D platformCol)
        {
            Physics2D.IgnoreCollision(playerCollider, platformCol, true);

            float restoreTime = Time.time + dropThroughDuration;
            bool updated = false;
            for (int i = 0; i < activeIgnoredPlatforms.Count; i++)
            {
                if (activeIgnoredPlatforms[i].platformCol == platformCol)
                {
                    activeIgnoredPlatforms[i] = (platformCol, restoreTime);
                    updated = true;
                    break;
                }
            }

            if (!updated)
            {
                activeIgnoredPlatforms.Add((platformCol, restoreTime));
            }

            if (rb != null && initialDropSpeed > 0f && rb.linearVelocity.y > -initialDropSpeed)
            {
                rb.linearVelocity = new Vector2(rb.linearVelocity.x, -initialDropSpeed);
            }
        }

        private void RestoreAllIgnoredPlatforms()
        {
            if (playerCollider != null)
            {
                for (int i = 0; i < activeIgnoredPlatforms.Count; i++)
                {
                    Collider2D col = activeIgnoredPlatforms[i].platformCol;
                    if (col != null)
                    {
                        Physics2D.IgnoreCollision(playerCollider, col, false);
                    }
                }
            }

            activeIgnoredPlatforms.Clear();
        }
    }
}
