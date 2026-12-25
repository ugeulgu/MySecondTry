using UnityEngine;

namespace MySecondTry.Player
{
    public class CharacterBlink2D : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("눈 감은 스프라이트가 붙어있는 EyeBlinkOverlay의 SpriteRenderer")]
        [SerializeField] private SpriteRenderer eyeBlinkRenderer;

        [Tooltip("구르기 중 눈 깜빡임을 숨길 때 참조할 PlayerDash2D (비워두면 자동 검색)")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("서 있을 때만 눈을 깜빡이게 할 때 참조할 PlayerAnimator2D (비워두면 자동 검색)")]
        [SerializeField] private PlayerAnimator2D playerAnimator;

        [Header("Blink Timing")]
        [Tooltip("다음 눈 깜빡임까지 기다리는 최소 시간(초)")]
        [Min(0.1f)]
        [SerializeField] private float minBlinkInterval = 2.5f;

        [Tooltip("다음 눈 깜빡임까지 기다리는 최대 시간(초)")]
        [Min(0.1f)]
        [SerializeField] private float maxBlinkInterval = 5.5f;

        [Tooltip("눈을 감고 있는 시간(초) (보통 0.08 ~ 0.15초가 가장 자연스러움)")]
        [Range(0.03f, 0.4f)]
        [SerializeField] private float blinkDuration = 0.12f;

        [Header("Natural Double Blink")]
        [Tooltip("가끔 두 번 연속(톡-톡) 깜빡일 확률 (0 = 안 함, 0.2 = 20%)")]
        [Range(0f, 1f)]
        [SerializeField] private float doubleBlinkChance = 0.2f;

        [Tooltip("두 번 연속 깜빡일 때 첫 번째와 두 번째 사이의 짧은 간격(초)")]
        [Range(0.04f, 0.3f)]
        [SerializeField] private float doubleBlinkGap = 0.1f;

        [Header("Options")]
        [Tooltip("체크하면 구르기 중에는 눈 감은 오버레이를 숨깁니다")]
        [SerializeField] private bool hideWhileRolling = true;

        [Tooltip("체크하면 제자리에 서 있을 때만 눈을 깜빡입니다 (달리기/방향전환 중 눈 위치 어긋남 방지)")]
        [SerializeField] private bool blinkOnlyWhenStanding = true;

        private bool isBlinking;
        private bool pendingSecondBlink;
        private float stateTimer;

        private void Awake()
        {
            if (dashController == null)
            {
                dashController = GetComponent<PlayerDash2D>();
            }

            if (playerAnimator == null)
            {
                playerAnimator = GetComponent<PlayerAnimator2D>();
            }
        }

        private void OnEnable()
        {
            isBlinking = false;
            pendingSecondBlink = false;
            SetBlinkVisible(false);
            ScheduleNextBlink();
        }

        private void OnDisable()
        {
            SetBlinkVisible(false);
        }

        private void Update()
        {
            if (eyeBlinkRenderer == null)
            {
                return;
            }

            if (hideWhileRolling && dashController != null && dashController.IsRolling)
            {
                SetBlinkVisible(false);
                return;
            }

            if (blinkOnlyWhenStanding && playerAnimator != null && !playerAnimator.IsStandingIdle)
            {
                isBlinking = false;
                pendingSecondBlink = false;
                SetBlinkVisible(false);
                return;
            }

            stateTimer -= Time.deltaTime;
            if (stateTimer > 0f)
            {
                return;
            }

            if (isBlinking)
            {
                isBlinking = false;
                SetBlinkVisible(false);

                if (pendingSecondBlink)
                {
                    pendingSecondBlink = false;
                    stateTimer = doubleBlinkGap;
                }
                else
                {
                    ScheduleNextBlink();
                }
            }
            else
            {
                isBlinking = true;
                SetBlinkVisible(true);
                stateTimer = blinkDuration;

                if (!pendingSecondBlink && doubleBlinkChance > 0f && Random.value < doubleBlinkChance)
                {
                    pendingSecondBlink = true;
                }
            }
        }

        private void ScheduleNextBlink()
        {
            float minVal = Mathf.Min(minBlinkInterval, maxBlinkInterval);
            float maxVal = Mathf.Max(minBlinkInterval, maxBlinkInterval);
            stateTimer = Random.Range(minVal, maxVal);
        }

        private void SetBlinkVisible(bool visible)
        {
            if (eyeBlinkRenderer != null && eyeBlinkRenderer.enabled != visible)
            {
                eyeBlinkRenderer.enabled = visible;
            }
        }
    }
}
