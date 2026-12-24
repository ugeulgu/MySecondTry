using UnityEngine;

namespace MySecondTry.Core
{
    public enum WallBashReaction
    {
        None,
        KnockbackPlayer,
        ClingToWall
    }

    [CreateAssetMenu(fileName = "WallSurfaceData", menuName = "MySecondTry/Environment/Wall Surface Data")]
    public class WallSurfaceData : ScriptableObject
    {
        [Header("벽 재질 성질")]
        [Tooltip("체크하면 화살이 이 벽에 박힙니다 (나무벽·끈끈이벽 ON / 강철벽 OFF)")]
        [SerializeField] private bool allowsArrowStick = true;

        [Tooltip("체크하면 플레이어가 이 벽에 닿았을 때 벽타기(고정 및 미끄러짐)를 할 수 있습니다 (끈끈이벽 ON)")]
        [SerializeField] private bool allowsWallCling = false;

        [Tooltip("스텝 대시(몸통박치기)로 이 벽에 부딪혔을 때의 반응 (None / KnockbackPlayer / ClingToWall)")]
        [SerializeField] private WallBashReaction bashReaction = WallBashReaction.None;

        public bool AllowsArrowStick => allowsArrowStick;
        public bool AllowsWallCling => allowsWallCling;
        public WallBashReaction BashReaction => bashReaction;
    }
}
