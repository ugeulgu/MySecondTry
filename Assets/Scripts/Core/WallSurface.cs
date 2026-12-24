using UnityEngine;

namespace MySecondTry.Core
{
    public class WallSurface : MonoBehaviour
    {
        [Header("벽 재질 데이터")]
        [Tooltip("이 벽의 재질 설정 파일 (예: StickyWallData를 연결하면 끈끈이벽이 됩니다)")]
        [SerializeField] private WallSurfaceData surfaceData;

        public WallSurfaceData SurfaceData => surfaceData;
        public bool AllowsArrowStick => surfaceData == null || surfaceData.AllowsArrowStick;
        public bool AllowsWallCling => surfaceData != null && surfaceData.AllowsWallCling;
        public WallBashReaction BashReaction => surfaceData != null ? surfaceData.BashReaction : WallBashReaction.None;
    }
}
