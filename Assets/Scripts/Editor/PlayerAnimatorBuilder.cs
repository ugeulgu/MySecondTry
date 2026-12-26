using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MySecondTry.EditorTools
{
    public static class PlayerAnimatorBuilder
    {
        private const string ControllerPath = "Assets/Art/Animations/Player/PlayerAnimator.controller";
        private const string GeneratedClipsFolder = "Assets/Art/Animations/Player";
        private const string SpritesFolder = "Assets/Art/Sprites";
        private const float ApexVelocityThreshold = 2.5f;

        [MenuItem("Tools/MySecondTry/Auto-Setup PlayerAnimator (All States)")]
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
            AnimationClip jumpUpClip = FindClipByPrefix("Character_JumpUp");
            AnimationClip jumpApexClip = FindClipByPrefix("Character_JumpApex");
            AnimationClip fallClip = FindClipByPrefix("Character_Fall");
            AnimationClip slidingClip = FindClipByPrefix("Character_Sliding");
            AnimationClip stepDashClip = FindClipByPrefix("Character_StepDash");
            AnimationClip wallClingClip = FindClipByPrefix("Character_Sticking");
            AnimationClip meleeGroundClip = FindClipByPrefix("Character_MeleeAttack");
            AnimationClip meleeAirClip = FindClipByPrefix("Character_Melee(2)");
            AnimationClip edgeBalanceClip = FindClipByPrefix("Character_EdgeBalance");

            if (standingClip == null || walkingClip == null || runningClip == null || turningClip == null
                || jumpUpClip == null || jumpApexClip == null || fallClip == null
                || slidingClip == null || stepDashClip == null || wallClingClip == null
                || meleeGroundClip == null || meleeAirClip == null || edgeBalanceClip == null)
            {
                EditorUtility.DisplayDialog(
                    "클립 찾기 실패",
                    $"일부 애니메이션 클립을 찾지 못했습니다.\n\n" +
                    $"Standing: {(standingClip != null ? standingClip.name : "없음")}\n" +
                    $"Walking: {(walkingClip != null ? walkingClip.name : "없음")}\n" +
                    $"Running: {(runningClip != null ? runningClip.name : "없음")}\n" +
                    $"Turning: {(turningClip != null ? turningClip.name : "없음")}\n" +
                    $"JumpUp: {(jumpUpClip != null ? jumpUpClip.name : "없음")}\n" +
                    $"JumpApex: {(jumpApexClip != null ? jumpApexClip.name : "없음")}\n" +
                    $"Fall: {(fallClip != null ? fallClip.name : "없음")}\n" +
                    $"Sliding: {(slidingClip != null ? slidingClip.name : "없음")}\n" +
                    $"StepDash: {(stepDashClip != null ? stepDashClip.name : "없음")}\n" +
                    $"WallCling: {(wallClingClip != null ? wallClingClip.name : "없음")}\n" +
                    $"MeleeAttack: {(meleeGroundClip != null ? meleeGroundClip.name : "없음")}\n" +
                    $"AirMeleeAttack: {(meleeAirClip != null ? meleeAirClip.name : "없음")}\n" +
                    $"EdgeBalance: {(edgeBalanceClip != null ? edgeBalanceClip.name : "없음")}",
                    "확인"
                );
                return;
            }

            // 파라미터 초기화 후 10개 등록
            while (controller.parameters.Length > 0)
            {
                controller.RemoveParameter(0);
            }
            controller.AddParameter("IsMoving", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsRunning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsTurning", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsGrounded", AnimatorControllerParameterType.Bool);
            controller.AddParameter("VerticalVelocity", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsRolling", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsStepDashing", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsWallClinging", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsMeleeAttacking", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsEdgeBalancing", AnimatorControllerParameterType.Bool);

            AnimatorStateMachine sm = controller.layers[0].stateMachine;

            foreach (AnimatorStateTransition t in sm.anyStateTransitions)
            {
                sm.RemoveAnyStateTransition(t);
            }
            foreach (ChildAnimatorState child in sm.states)
            {
                sm.RemoveState(child.state);
            }

            // 지상 4개 상태
            AnimatorState standing = sm.AddState("Standing", new Vector3(260, 100, 0));
            standing.motion = standingClip;
            standing.speed = 0.3f;

            AnimatorState walking = sm.AddState("Walking", new Vector3(520, 100, 0));
            walking.motion = walkingClip;
            walking.speed = 1.0f;

            AnimatorState running = sm.AddState("Running", new Vector3(780, 100, 0));
            running.motion = runningClip;
            running.speed = 1.0f;

            AnimatorState turning = sm.AddState("Turning", new Vector3(520, 230, 0));
            turning.motion = turningClip;
            turning.speed = 1.0f;

            // 공중 3개 상태
            AnimatorState jumpUp = sm.AddState("JumpUp", new Vector3(260, 380, 0));
            jumpUp.motion = jumpUpClip;
            jumpUp.speed = 1.0f;

            AnimatorState jumpApex = sm.AddState("JumpApex", new Vector3(520, 380, 0));
            jumpApex.motion = jumpApexClip;
            jumpApex.speed = 1.0f;

            AnimatorState fall = sm.AddState("Fall", new Vector3(780, 380, 0));
            fall.motion = fallClip;
            fall.speed = 1.0f;

            // 슬라이딩(구르기) & 스텝대시(몸통박치기) 상태
            AnimatorState sliding = sm.AddState("Sliding", new Vector3(260, 230, 0));
            sliding.motion = slidingClip;
            sliding.speed = 1.0f;

            AnimatorState stepDash = sm.AddState("StepDash", new Vector3(780, 230, 0));
            stepDash.motion = stepDashClip;
            stepDash.speed = 1.0f;

            AnimatorState wallCling = sm.AddState("WallCling", new Vector3(1020, 230, 0));
            wallCling.motion = wallClingClip;
            wallCling.speed = 1.0f;

            // 근접 패링 공격 2개 상태 (지상 / 공중)
            AnimatorState meleeAttack = sm.AddState("MeleeAttack", new Vector3(260, 500, 0));
            meleeAttack.motion = meleeGroundClip;
            meleeAttack.speed = 1.0f;

            AnimatorState airMeleeAttack = sm.AddState("AirMeleeAttack", new Vector3(520, 500, 0));
            airMeleeAttack.motion = meleeAirClip;
            airMeleeAttack.speed = 1.0f;

            // 모서리 균형 잡기 상태
            AnimatorState edgeBalance = sm.AddState("EdgeBalance", new Vector3(40, 100, 0));
            edgeBalance.motion = edgeBalanceClip;
            edgeBalance.speed = 1.0f;

            sm.defaultState = standing;

            // 지상 상태 전환
            AddBoolTransition(standing, edgeBalance, ("IsGrounded", true), ("IsEdgeBalancing", true));
            AddBoolTransition(edgeBalance, standing, ("IsGrounded", true), ("IsEdgeBalancing", false), ("IsMoving", false));
            AddBoolTransition(edgeBalance, walking, ("IsGrounded", true), ("IsMoving", true));
            AddBoolTransition(standing, walking, ("IsGrounded", true), ("IsMoving", true));
            AddBoolTransition(walking, edgeBalance, ("IsGrounded", true), ("IsMoving", false), ("IsEdgeBalancing", true));
            AddBoolTransition(walking, standing, ("IsGrounded", true), ("IsMoving", false), ("IsEdgeBalancing", false));
            AddBoolTransition(walking, running, ("IsGrounded", true), ("IsRunning", true));
            AddBoolTransition(running, walking, ("IsGrounded", true), ("IsRunning", false));

            // Any State -> Sliding (Shift 슬라이딩 최우선)
            AnimatorStateTransition anyToSlide = sm.AddAnyStateTransition(sliding);
            ConfigureInstantTransition(anyToSlide);
            anyToSlide.canTransitionToSelf = false;
            anyToSlide.AddCondition(AnimatorConditionMode.If, 0f, "IsRolling");

            AddBoolTransition(sliding, running, ("IsRolling", false), ("IsGrounded", true), ("IsRunning", true));
            AddBoolTransition(sliding, walking, ("IsRolling", false), ("IsGrounded", true), ("IsRunning", false), ("IsMoving", true));
            AddBoolTransition(sliding, standing, ("IsRolling", false), ("IsGrounded", true), ("IsMoving", false));

            // Any State -> StepDash (스텝대시 및 스텝대시점프 몸통박치기 유지!)
            AnimatorStateTransition anyToStepDash = sm.AddAnyStateTransition(stepDash);
            ConfigureInstantTransition(anyToStepDash);
            anyToStepDash.canTransitionToSelf = false;
            anyToStepDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToStepDash.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMeleeAttacking");
            anyToStepDash.AddCondition(AnimatorConditionMode.If, 0f, "IsStepDashing");

            AddBoolTransition(stepDash, running, ("IsStepDashing", false), ("IsGrounded", true), ("IsRunning", true));
            AddBoolTransition(stepDash, walking, ("IsStepDashing", false), ("IsGrounded", true), ("IsRunning", false), ("IsMoving", true));
            AddBoolTransition(stepDash, standing, ("IsStepDashing", false), ("IsGrounded", true), ("IsMoving", false));

            // Any State -> WallCling (끈끈이벽 벽타기)
            AnimatorStateTransition anyToWallCling = sm.AddAnyStateTransition(wallCling);
            ConfigureInstantTransition(anyToWallCling);
            anyToWallCling.canTransitionToSelf = false;
            anyToWallCling.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToWallCling.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStepDashing");
            anyToWallCling.AddCondition(AnimatorConditionMode.If, 0f, "IsWallClinging");

            AddBoolTransition(wallCling, running, ("IsWallClinging", false), ("IsGrounded", true), ("IsRunning", true));
            AddBoolTransition(wallCling, walking, ("IsWallClinging", false), ("IsGrounded", true), ("IsRunning", false), ("IsMoving", true));
            AddBoolTransition(wallCling, standing, ("IsWallClinging", false), ("IsGrounded", true), ("IsMoving", false));

            // Any State -> MeleeAttack (지상 근접 패링) / AirMeleeAttack (공중 근접 패링)
            AnimatorStateTransition anyToMelee = sm.AddAnyStateTransition(meleeAttack);
            ConfigureInstantTransition(anyToMelee);
            anyToMelee.canTransitionToSelf = false;
            anyToMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToMelee.AddCondition(AnimatorConditionMode.If, 0f, "IsMeleeAttacking");
            anyToMelee.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");

            AddBoolTransition(meleeAttack, running, ("IsMeleeAttacking", false), ("IsGrounded", true), ("IsRunning", true));
            AddBoolTransition(meleeAttack, walking, ("IsMeleeAttacking", false), ("IsGrounded", true), ("IsRunning", false), ("IsMoving", true));
            AddBoolTransition(meleeAttack, standing, ("IsMeleeAttacking", false), ("IsGrounded", true), ("IsMoving", false));

            AnimatorStateTransition anyToAirMelee = sm.AddAnyStateTransition(airMeleeAttack);
            ConfigureInstantTransition(anyToAirMelee);
            anyToAirMelee.canTransitionToSelf = false;
            anyToAirMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToAirMelee.AddCondition(AnimatorConditionMode.If, 0f, "IsMeleeAttacking");
            anyToAirMelee.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");

            AddBoolTransition(airMeleeAttack, running, ("IsMeleeAttacking", false), ("IsGrounded", true), ("IsRunning", true));
            AddBoolTransition(airMeleeAttack, walking, ("IsMeleeAttacking", false), ("IsGrounded", true), ("IsRunning", false), ("IsMoving", true));
            AddBoolTransition(airMeleeAttack, standing, ("IsMeleeAttacking", false), ("IsGrounded", true), ("IsMoving", false));

            // Any State -> Turning (지상 고속 방향전환)
            AnimatorStateTransition anyToTurn = sm.AddAnyStateTransition(turning);
            ConfigureInstantTransition(anyToTurn);
            anyToTurn.canTransitionToSelf = false;
            anyToTurn.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToTurn.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStepDashing");
            anyToTurn.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWallClinging");
            anyToTurn.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMeleeAttacking");
            anyToTurn.AddCondition(AnimatorConditionMode.If, 0f, "IsGrounded");
            anyToTurn.AddCondition(AnimatorConditionMode.If, 0f, "IsTurning");

            AddBoolTransition(turning, running, ("IsGrounded", true), ("IsTurning", false), ("IsRunning", true));
            AddBoolTransition(turning, walking, ("IsGrounded", true), ("IsTurning", false), ("IsRunning", false), ("IsMoving", true));
            AddBoolTransition(turning, standing, ("IsGrounded", true), ("IsTurning", false), ("IsMoving", false));

            // Any State -> JumpUp / JumpApex / Fall (공중 상태)
            AnimatorStateTransition anyToJumpUp = sm.AddAnyStateTransition(jumpUp);
            ConfigureInstantTransition(anyToJumpUp);
            anyToJumpUp.canTransitionToSelf = false;
            anyToJumpUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToJumpUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStepDashing");
            anyToJumpUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWallClinging");
            anyToJumpUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMeleeAttacking");
            anyToJumpUp.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            anyToJumpUp.AddCondition(AnimatorConditionMode.Greater, ApexVelocityThreshold, "VerticalVelocity");

            AnimatorStateTransition anyToJumpApex = sm.AddAnyStateTransition(jumpApex);
            ConfigureInstantTransition(anyToJumpApex);
            anyToJumpApex.canTransitionToSelf = false;
            anyToJumpApex.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToJumpApex.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStepDashing");
            anyToJumpApex.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWallClinging");
            anyToJumpApex.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMeleeAttacking");
            anyToJumpApex.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            anyToJumpApex.AddCondition(AnimatorConditionMode.Less, ApexVelocityThreshold, "VerticalVelocity");
            anyToJumpApex.AddCondition(AnimatorConditionMode.Greater, -ApexVelocityThreshold, "VerticalVelocity");

            AnimatorStateTransition anyToFall = sm.AddAnyStateTransition(fall);
            ConfigureInstantTransition(anyToFall);
            anyToFall.canTransitionToSelf = false;
            anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsRolling");
            anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsStepDashing");
            anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsWallClinging");
            anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsMeleeAttacking");
            anyToFall.AddCondition(AnimatorConditionMode.IfNot, 0f, "IsGrounded");
            anyToFall.AddCondition(AnimatorConditionMode.Less, -ApexVelocityThreshold, "VerticalVelocity");

            // 공중 -> 착지 (Running / Walking / Standing)
            AnimatorState[] airStates = { jumpUp, jumpApex, fall };
            for (int i = 0; i < airStates.Length; i++)
            {
                AddBoolTransition(airStates[i], running, ("IsGrounded", true), ("IsRunning", true));
                AddBoolTransition(airStates[i], walking, ("IsGrounded", true), ("IsRunning", false), ("IsMoving", true));
                AddBoolTransition(airStates[i], standing, ("IsGrounded", true), ("IsMoving", false));
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Selection.activeObject = controller;
            EditorUtility.DisplayDialog(
                "PlayerAnimator 자동 연결 완료!",
                "지상 4종 + 공중 3종 + 슬라이딩 + 스텝대시 + 벽타기 + 근접공격(지상/공중) + 모서리 균형(EdgeBalance) 총 13개 상태를 모두 자동 연결했습니다!",
                "확인"
            );
        }

        private static void ConfigureInstantTransition(AnimatorStateTransition t)
        {
            t.hasExitTime = false;
            t.duration = 0f;
            t.exitTime = 0f;
        }

        private static void AddBoolTransition(
            AnimatorState from,
            AnimatorState to,
            params (string param, bool value)[] conditions)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            ConfigureInstantTransition(t);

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
                if (!fileName.StartsWith(fileNamePrefix, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
                Sprite fallbackSprite = null;

                for (int j = 0; j < subAssets.Length; j++)
                {
                    if (subAssets[j] is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                    {
                        return clip;
                    }

                    if (fallbackSprite == null && subAssets[j] is Sprite sprite)
                    {
                        fallbackSprite = sprite;
                    }
                }

                // 1프레임짜리 정지 .ase 파일은 AnimationClip을 자동 생성해 연결
                if (fallbackSprite != null)
                {
                    return CreateSingleFrameClip(fileNamePrefix, fallbackSprite);
                }
            }

            return null;
        }

        private static AnimationClip CreateSingleFrameClip(string clipName, Sprite sprite)
        {
            string clipPath = $"{GeneratedClipsFolder}/{clipName}_AutoClip.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            clip.frameRate = 12f;
            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes =
            {
                new ObjectReferenceKeyframe { time = 0f, value = sprite }
            };

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            EditorUtility.SetDirty(clip);
            AssetDatabase.SaveAssets();
            return clip;
        }
    }
}
