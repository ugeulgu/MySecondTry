using UnityEngine;

namespace MySecondTry.Player
{
    public class ScarfPhysics2D : MonoBehaviour
    {
        [Header("Anchor & References")]
        [Tooltip("스카프가 매달릴 목 뒤 기준점(ScarfAnchor 자식 오브젝트). 비워두면 이 오브젝트 자신의 위치를 사용합니다")]
        [SerializeField] private Transform neckAnchor;

        [Tooltip("구르기 중 목 높이 보정을 위해 참조할 PlayerDash2D (비워두면 부모에서 자동 검색)")]
        [SerializeField] private PlayerDash2D dashController;

        [Tooltip("캐릭터가 바라보는 반대 방향으로 바람을 불어줄 PlayerFacing (비워두면 부모에서 자동 검색)")]
        [SerializeField] private PlayerFacing facing;

        [Tooltip("구르기 중일 때 목 앵커를 추가로 내릴 오프셋 (구르기 애니메이션 전에도 낮게 따라오도록 보정)")]
        [SerializeField] private Vector2 rollAnchorOffset = new Vector2(0f, -0.55f);

        [Header("Scarf Shape")]
        [Tooltip("스카프를 이루는 마디 개수 (많을수록 부드럽고 길어짐, 짧은 스카프는 5~7 추천)")]
        [Range(3, 16)]
        [SerializeField] private int segmentCount = 6;

        [Tooltip("마디 하나당 길이 (짧은 스카프는 0.11 ~ 0.16 추천)")]
        [Range(0.04f, 0.4f)]
        [SerializeField] private float segmentLength = 0.13f;

        [Tooltip("목에 붙은 시작 부분의 스카프 두께")]
        [Min(0.02f)]
        [SerializeField] private float startWidth = 0.18f;

        [Tooltip("스카프 꼬리 끝부분의 두께")]
        [Min(0.02f)]
        [SerializeField] private float endWidth = 0.12f;

        [Header("Physics & Inertia")]
        [Tooltip("스카프 관성 유지력 (0.85~0.96: 높을수록 점프/대시 후 관성으로 더 오래 펄럭임)")]
        [Range(0.7f, 0.98f)]
        [SerializeField] private float inertiaDamping = 0.9f;

        [Tooltip("스카프에 아래로 작용하는 중력")]
        [SerializeField] private Vector2 gravity = new Vector2(0f, -14f);

        [Tooltip("가만히 서 있을 때도 등 뒤로 살짝 뻗어 있게 밀어주는 기본 바람 세기")]
        [Min(0f)]
        [SerializeField] private float backWindForce = 4.5f;

        [Tooltip("바람에 의한 펄럭임 진폭 (위아래로 살랑거리는 정도)")]
        [Min(0f)]
        [SerializeField] private float flutterAmplitude = 2.8f;

        [Tooltip("바람에 의한 펄럭임 속도")]
        [Min(0.1f)]
        [SerializeField] private float flutterFrequency = 6.5f;

        [Tooltip("마디 길이 제약 반복 횟수 (높을수록 스카프가 늘어나지 않고 탄탄함)")]
        [Range(2, 12)]
        [SerializeField] private int constraintIterations = 6;

        [Tooltip("플레이어가 순간이동(퍼즐 리셋 등)했을 때 스카프가 길게 늘어나지 않고 즉시 따라붙는 거리 기준")]
        [Min(0.5f)]
        [SerializeField] private float teleportResetDistance = 3f;

        [Header("Visual & Pixel Snap")]
        [Tooltip("스카프 시작 색상 (목 쪽 진홍색)")]
        [SerializeField] private Color startColor = new Color(0.79f, 0.19f, 0.22f, 1f);

        [Tooltip("스카프 끝 색상 (꼬리 쪽 살짝 어두운 진홍색)")]
        [SerializeField] private Color endColor = new Color(0.56f, 0.11f, 0.16f, 1f);

        [Tooltip("스카프 렌더링 순서 (-1이면 캐릭터 등 뒤, 1이면 캐릭터 앞)")]
        [SerializeField] private int sortingOrder = -1;

        [Tooltip("체크하면 캐릭터 도트 격자(PPU)에 딱 맞춰져 픽셀아트 이질감이 줄어듭니다")]
        [SerializeField] private bool snapToPixelGrid = true;

        [Tooltip("픽셀 스냅에 사용할 Pixels Per Unit (캐릭터 스프라이트 PPU와 동일하게 맞추세요, 예: 22)")]
        [Min(1f)]
        [SerializeField] private float pixelsPerUnit = 22f;

        private LineRenderer lineRenderer;
        private Vector2[] currentPositions;
        private Vector2[] previousPositions;
        private Vector2 lastAnchorPosition;

        private void Awake()
        {
            if (neckAnchor == null) neckAnchor = transform;
            if (dashController == null) dashController = GetComponentInParent<PlayerDash2D>();
            if (facing == null) facing = GetComponentInParent<PlayerFacing>();

            SetupLineRenderer();
            InitializeSegments();
        }

        private void OnEnable()
        {
            InitializeSegments();
        }

        private void FixedUpdate()
        {
            if (currentPositions == null || currentPositions.Length != segmentCount)
            {
                InitializeSegments();
            }

            Vector2 anchorPos = GetCurrentAnchorWorldPosition();

            // 순간이동(퍼즐 리셋 등) 시 스카프가 화면을 가로질러 늘어나지 않도록 즉시 초기화
            if (Vector2.Distance(anchorPos, lastAnchorPosition) >= teleportResetDistance)
            {
                ResetSegmentsToAnchor(anchorPos);
            }

            lastAnchorPosition = anchorPos;

            SimulateVerlet(Time.fixedDeltaTime, anchorPos);
            SolveConstraints(anchorPos);
        }

        private void LateUpdate()
        {
            if (lineRenderer == null || currentPositions == null)
            {
                return;
            }

            // 렌더링 직전에 0번 마디를 현재 프레임의 목 위치에 딱 고정해 미세한 떨림 방지
            Vector2 anchorPos = GetCurrentAnchorWorldPosition();
            currentPositions[0] = anchorPos;

            for (int i = 0; i < currentPositions.Length; i++)
            {
                Vector2 renderPos = snapToPixelGrid
                    ? SnapToPixel(currentPositions[i])
                    : currentPositions[i];

                lineRenderer.SetPosition(i, new Vector3(renderPos.x, renderPos.y, 0f));
            }
        }

        private void SimulateVerlet(float dt, Vector2 anchorPos)
        {
            int facingDir = facing != null ? facing.FacingDirection : 1;
            float dtSq = dt * dt;

            currentPositions[0] = anchorPos;
            previousPositions[0] = anchorPos;

            for (int i = 1; i < currentPositions.Length; i++)
            {
                Vector2 current = currentPositions[i];
                Vector2 velocity = (current - previousPositions[i]) * inertiaDamping;
                previousPositions[i] = current;

                float tailWeight = (float)i / (currentPositions.Length - 1);
                float flutter = Mathf.Sin(Time.time * flutterFrequency - i * 0.9f) * flutterAmplitude * tailWeight;

                Vector2 wind = new Vector2(-facingDir * backWindForce, flutter);
                Vector2 totalAccel = gravity + wind;

                currentPositions[i] = current + velocity + totalAccel * dtSq;
            }
        }

        private void SolveConstraints(Vector2 anchorPos)
        {
            for (int iter = 0; iter < constraintIterations; iter++)
            {
                currentPositions[0] = anchorPos;

                for (int i = 0; i < currentPositions.Length - 1; i++)
                {
                    Vector2 p1 = currentPositions[i];
                    Vector2 p2 = currentPositions[i + 1];
                    Vector2 delta = p2 - p1;
                    float dist = delta.magnitude;

                    if (dist < 0.0001f)
                    {
                        delta = Vector2.left * segmentLength;
                        dist = segmentLength;
                    }

                    float error = dist - segmentLength;
                    Vector2 correction = (delta / dist) * error;

                    if (i == 0)
                    {
                        currentPositions[i + 1] -= correction;
                    }
                    else
                    {
                        currentPositions[i] += correction * 0.5f;
                        currentPositions[i + 1] -= correction * 0.5f;
                    }
                }
            }
        }

        private Vector2 GetCurrentAnchorWorldPosition()
        {
            Vector2 basePos = neckAnchor != null ? (Vector2)neckAnchor.position : (Vector2)transform.position;
            if (dashController != null && dashController.IsRolling)
            {
                int facingDir = facing != null ? facing.FacingDirection : 1;
                basePos += new Vector2(rollAnchorOffset.x * facingDir, rollAnchorOffset.y);
            }

            return basePos;
        }

        private Vector2 SnapToPixel(Vector2 pos)
        {
            float ppu = Mathf.Max(1f, pixelsPerUnit);
            return new Vector2(
                Mathf.Round(pos.x * ppu) / ppu,
                Mathf.Round(pos.y * ppu) / ppu
            );
        }

        private void InitializeSegments()
        {
            int count = Mathf.Max(3, segmentCount);
            currentPositions = new Vector2[count];
            previousPositions = new Vector2[count];

            if (lineRenderer != null)
            {
                lineRenderer.positionCount = count;
            }

            Vector2 anchorPos = GetCurrentAnchorWorldPosition();
            lastAnchorPosition = anchorPos;
            ResetSegmentsToAnchor(anchorPos);
        }

        private void ResetSegmentsToAnchor(Vector2 anchorPos)
        {
            int facingDir = facing != null ? facing.FacingDirection : 1;
            for (int i = 0; i < currentPositions.Length; i++)
            {
                Vector2 pos = anchorPos + new Vector2(-facingDir * segmentLength * i, 0f);
                currentPositions[i] = pos;
                previousPositions[i] = pos;
            }
        }

        private void SetupLineRenderer()
        {
            lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null)
            {
                lineRenderer = gameObject.AddComponent<LineRenderer>();
            }

            lineRenderer.useWorldSpace = true;
            lineRenderer.startWidth = startWidth;
            lineRenderer.endWidth = endWidth;
            lineRenderer.sortingOrder = sortingOrder;
            lineRenderer.numCapVertices = 2;
            lineRenderer.numCornerVertices = 2;

            Shader defaultShader = Shader.Find("Sprites/Default");
            if (defaultShader != null)
            {
                lineRenderer.material = new Material(defaultShader);
            }

            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(startColor, 0f),
                    new GradientColorKey(endColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(startColor.a, 0f),
                    new GradientAlphaKey(endColor.a, 1f)
                }
            );
            lineRenderer.colorGradient = gradient;
        }
    }
}
