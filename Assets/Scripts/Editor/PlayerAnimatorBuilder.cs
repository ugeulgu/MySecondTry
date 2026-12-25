using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MySecondTry.EditorTools
{
    public static class PlayerAnimatorBuilder
    {
        private const string ControllerPath = "Assets/Art/Animations/Player/PlayerAnimator.controller";
        private const string SpritesFolder = "Assets/Art/Sprites";

        [MenuItem("Tools/MySecondTry/Auto-Setup PlayerAnimator (Standing/Walk/Run/Turn)")]
        public static void AutoSetupPlayerAnimator()
        {
            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            AnimationClip standingClip = FindClipByPrefix("Character_Standing");
            AnimationClip walkingClip = FindClipByPrefix("Character_Walking");
            AnimationClip runningClip = FindClipByPrefix("Character_Running");
            AnimationClip turningClip = FindClipByPrefix("Character_Turning");

            if (standingClip == null || walkingClip == null || runningClip == null || turningClip == null)
            {
                EditorUtility.DisplayDialog(
                    "클립 찾기 실패",
                    $"일부 애니메이션 클립을 찾지 못했습니다.\n\n" +
                    $"Standing: {(standingClip != null ? standingClip.name : "없음")}\n" +
                    $"Walking: {(walkingClip != null ? walkingClip.name : "없음")}\n" +
                    $"Running: {(runningClip != null ? runningClip.name : "없음")}\n" +
                    $"Turning: {(turningClip != null ? turningClip.name : "없음")}",
                    "확인"
                );
                return;
            }

            // 파라미터 초기화 후 정확히 3개 등록
            while (controller.parameters.Length > 0)
            {
                controller.RemoveParameter(0);
            }
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsTurning", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            // 기존 상태 & AnyState 트랜지션 정리
            foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            {
                sm.RemoveAnyStateTransition(t);
            }
            foreach (ChildAnimatorState child in sm.states)
            {
                sm.RemoveState(child.state);
            }

            // 4개 상태 생성 및 배치
            AnimatorState standing = sm.AddState("Standing", new Vector3(260, 120, 0));
            standing.motion = standingClip;
            standing.speed = 0.3f;

            AnimatorState walking = sm.AddState("Walking", new Vector3(520, 120, 0));
            walking.motion = walkingClip;
            walking.speed = 1.0f;

            AnimatorState running = sm.AddState("Running", new Vector3(780, 120, 0));
            running.motion = runningClip;
            running.speed = 1.0f;

            AnimatorState turning = sm.AddState("Turning", new Vector3(520, 260, 0));
            turning.motion = turningClip;
            turning.speed = 1.0f;

            sm.defaultState = standing;

            // Standing <-> Walking <-> Running
            AddInstantTransition(standing, walking, ("IsMoving", true));
            AddInstantTransition(walking, standing, ("IsMoving", false));
            AddInstantTransition(walking, running, ("IsRunning", true));
            AddInstantTransition(running, walking, ("IsRunning", false));

            // Any State -> Turning
            AnimatorStateTransition anyToTurn = sm.AddAnyStateTransition(turning);
            anyToTurn.hasExitTime = false;
            anyToTurn.duration = 0f;
            anyToTurn.canTransitionToSelf = false;
            anyToTurn.AddCondition(AnimatorConditionMode.If, 0f, "IsTurning");

            // Turning -> Running / Walking / Standing
            AddInstantTransition(turning, running, ("IsTurning", false), ("IsRunning", true));
            AddInstantTransition(turning, walking, ("IsTurning", false), ("IsRunning", false), ("IsMoving", true));
            AddInstantTransition(turning, standing, ("IsTurning", false), ("IsMoving", false));

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = controller;
            EditorUtility.DisplayDialog(
                "PlayerAnimator 자동 연결 완료!",
                "Standing, Walking, Running, Turning 4개 상태와 모든 화살표(즉시 전환)를 자동으로 연결했습니다!\n\n" +
                "Animator 창에서 키보드 [F] 키를 누르면 상태들이 화면 가운데로 정렬됩니다.",
                "확인"
            );
        }

        private static void AddInstantTransition(
            AnimatorState from,
            AnimatorState to,
            params (string param, bool value)[] conditions)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false;
            t.duration = 0f;
            t.exitTime = 0f;

            for (int i = 0; i < conditions.Length; i++)
            {
                t.AddCondition(
                    conditions[i].value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot,
                    0f,
                    conditions[i].param
                );
            }
        }

        private static AnimationClip FindClipByPrefix(string fileNamePrefix)
        {
            string[] guids = AssetDatabase.FindAssets("", new[] { SpritesFolder });
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                string fileName = Path.GetFileName(path);
                if (!fileName.StartsWith(fileNamePrefix))
                {
                    continue;
                }

                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                for (int j = 0; j < subAssets.Length; j++)
                {
                    if (subAssets[j] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        return clip;
                    }
                }
            }

            return null;
        }
    }
}
