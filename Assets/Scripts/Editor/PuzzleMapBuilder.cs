using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using MySecondTry.Core;
using MySecondTry.Puzzle;

namespace MySecondTry.EditorTools
{
    public static class PuzzleMapBuilder
    {
        private const string OutputScenePath = "Assets/Scenes/PuzzleStage_01.unity";

        private const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
        private const string CameraPrefabPath = "Assets/Prefabs/Player/Main Camera.prefab";
        private const string HudPrefabPath = "Assets/Prefabs/UI/GameUHD.prefab";

        private const string GroundPrefabPath = "Assets/Prefabs/Environment/GroundFloor.prefab";
        private const string WoodWallPrefabPath = "Assets/Prefabs/Environment/WoodWall.prefab";
        private const string SteelWallPrefabPath = "Assets/Prefabs/Environment/MetalWall.prefab";
        private const string StickyWallPrefabPath = "Assets/Prefabs/Environment/StickyWall.prefab";
        private const string HazardPrefabPath = "Assets/Prefabs/Environment/HazardZone.prefab";

        [MenuItem("Tools/MySecondTry/Build 2-Switch Puzzle Map (PuzzleStage_01)")]
        public static void BuildPuzzleStage01()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Global Light 2D (URP 2D 필수)
            GameObject lightObj = new GameObject("Global Light 2D");
            Light2D globalLight = lightObj.AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 1f;

            // 2. 핵심 프리팹 배치 (Player, Main Camera, GameHUD)
            GameObject player = SpawnPrefab(PlayerPrefabPath, "Player", new Vector3(-9.5f, 1.2f, 0f));
            GameObject camObj = SpawnPrefab(CameraPrefabPath, "Main Camera", new Vector3(-4f, 4f, -10f));
            SpawnPrefab(HudPrefabPath, "GameHUD", Vector3.zero);

            if (camObj != null)
            {
                Camera cam = camObj.GetComponent<Camera>();
                if (cam != null)
                {
                    cam.orthographicSize = 7.5f;
                }

                CameraFollow2D follow = camObj.GetComponent<CameraFollow2D>();
                if (follow != null)
                {
                    SerializedObject camSo = new SerializedObject(follow);
                    if (player != null)
                    {
                        camSo.FindProperty("target").objectReferenceValue = player.transform;
                    }
                    camSo.FindProperty("useCameraBounds").boolValue = true;
                    camSo.FindProperty("minBounds").vector2Value = new Vector2(-15f, -3f);
                    camSo.FindProperty("maxBounds").vector2Value = new Vector2(22f, 14f);
                    camSo.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            Transform envRoot = new GameObject("--- Environment ---").transform;
            Transform puzzleRoot = new GameObject("--- Puzzle ---").transform;

            // 3. 외곽 바닥, 천장, 좌/우 벽
            SpawnBox(GroundPrefabPath, "Floor_Main", new Vector3(2f, -0.5f, 0f), new Vector3(32f, 1f, 1f), envRoot);
            SpawnBox(GroundPrefabPath, "Ceiling_Main", new Vector3(2f, 11.5f, 0f), new Vector3(32f, 1f, 1f), envRoot);
            SpawnBox(SteelWallPrefabPath, "OuterWall_Left", new Vector3(-13.5f, 5.5f, 0f), new Vector3(1f, 13f, 1f), envRoot);
            SpawnBox(SteelWallPrefabPath, "OuterWall_Right", new Vector3(17.5f, 5.5f, 0f), new Vector3(1f, 13f, 1f), envRoot);

            // 4. [퍼즐 1 구역 - 왼쪽 위] 강철벽 너머 포물선 곡사 방
            // 강철 방벽이 정면을 막고 있어, 중앙 발판에서 포물선으로 넘겨 쏴야 스위치 #1 명중!
            SpawnBox(GroundPrefabPath, "Platform_Center", new Vector3(-1.5f, 2.5f, 0f), new Vector3(4.5f, 0.6f, 1f), envRoot);
            SpawnBox(GroundPrefabPath, "Switch1_Floor", new Vector3(-8.5f, 5.0f, 0f), new Vector3(5.5f, 0.6f, 1f), envRoot);
            SpawnBox(SteelWallPrefabPath, "SteelBarrier_Switch1", new Vector3(-5.5f, 7.2f, 0f), new Vector3(0.8f, 4.0f, 1f), envRoot);

            // 5. [퍼즐 2 구역 - 오른쪽 위] 끈끈이벽 등반 + 낮은 천장 구르기 통로
            SpawnBox(StickyWallPrefabPath, "StickyWall_Climb", new Vector3(2.8f, 4.8f, 0f), new Vector3(0.9f, 6.8f, 1f), envRoot);
            SpawnBox(GroundPrefabPath, "UpperRight_Floor", new Vector3(6.8f, 6.2f, 0f), new Vector3(7.2f, 0.6f, 1f), envRoot);
            // 낮은 천장 (바닥 y=6.5 ~ 천장 바닥면 y=7.85 -> 높이 1.35로 서서는 못 지나가고 구르기로 통과!)
            SpawnBox(GroundPrefabPath, "LowCeiling_RollTunnel", new Vector3(5.6f, 8.35f, 0f), new Vector3(3.2f, 1.0f, 1f), envRoot);
            SpawnBox(WoodWallPrefabPath, "WoodWall_Backstop", new Vector3(10.0f, 8.7f, 0f), new Vector3(0.8f, 5.0f, 1f), envRoot);

            // 6. 오른쪽 출구 상단 벽 (문 위를 막아 문이 열려야만 지나갈 수 있게 함)
            SpawnBox(SteelWallPrefabPath, "ExitUpperWall", new Vector3(10.5f, 7.5f, 0f), new Vector3(1.0f, 7.0f, 1f), envRoot);

            // 7. 중앙 아래 작은 함정 (구르기 무적 또는 점프로 회피)
            SpawnBox(HazardPrefabPath, "Hazard_CenterPit", new Vector3(-1.5f, 0.25f, 0f), new Vector3(1.8f, 0.5f, 1f), envRoot);

            // 8. 화살 스위치 2개 생성
            ArrowTargetSwitch switch1 = CreateArrowSwitch(
                "Switch_01_Parabolic",
                new Vector3(-9.5f, 6.2f, 0f),
                puzzleRoot,
                SwitchMode.WhileArrowStuck,
                requireFullCharge: false
            );

            ArrowTargetSwitch switch2 = CreateArrowSwitch(
                "Switch_02_ClimbAndRoll",
                new Vector3(8.8f, 7.4f, 0f),
                puzzleRoot,
                SwitchMode.WhileArrowStuck,
                requireFullCharge: false
            );

            // 9. 셀레스트 스타일 슬라이드 문 (스위치 2개 모두 ON 시 위로 슬라이드!)
            PuzzleDoor2D door = CreatePuzzleDoor(
                "PuzzleDoor_Exit",
                new Vector3(10.5f, 2.0f, 0f),
                new Vector3(0.9f, 4.0f, 1f),
                new Vector2(0f, 4.0f),
                new[] { switch1, switch2 },
                puzzleRoot
            );

            // 10. 퍼즐 영역 배경 (PuzzleZone2D + ResetSpawnPoint)
            GameObject zoneObj = CreateSquareObject(
                "PuzzleZone_Room01",
                new Vector3(-1.2f, 5.5f, 0f),
                new Vector3(23.6f, 11.2f, 1f),
                new Color(0.18f, 0.14f, 0.34f, 0.35f),
                sortingOrder: -10,
                puzzleRoot
            );

            BoxCollider2D zoneCol = zoneObj.AddComponent<BoxCollider2D>();
            zoneCol.isTrigger = true;

            GameObject spawnPoint = new GameObject("ResetSpawnPoint");
            spawnPoint.transform.SetParent(zoneObj.transform, false);
            spawnPoint.transform.position = new Vector3(-9.5f, 1.2f, 0f);

            PuzzleZone2D puzzleZone = zoneObj.AddComponent<PuzzleZone2D>();
            SerializedObject zoneSo = new SerializedObject(puzzleZone);
            zoneSo.FindProperty("clearDoor").objectReferenceValue = door;
            zoneSo.FindProperty("resetSpawnPoint").objectReferenceValue = spawnPoint.transform;
            SerializedProperty switchesProp = zoneSo.FindProperty("switchesToReset");
            switchesProp.arraySize = 2;
            switchesProp.GetArrayElementAtIndex(0).objectReferenceValue = switch1;
            switchesProp.GetArrayElementAtIndex(1).objectReferenceValue = switch2;
            zoneSo.ApplyModifiedPropertiesWithoutUndo();

            // 11. 클리어 보상 아이템 (출구 문 너머 오른쪽 방!)
            CreatePickupItem(
                "Reward_MaxArrowUpgrade",
                new Vector3(13.5f, 1.2f, 0f),
                new Color(1f, 0.85f, 0.2f, 1f),
                PickupRewardType.MaxArrowUpgrade,
                puzzleRoot
            );

            CreatePickupItem(
                "Reward_ArrowDoubleJump",
                new Vector3(15.3f, 1.2f, 0f),
                new Color(0.3f, 0.9f, 1f, 1f),
                PickupRewardType.ArrowDoubleJump,
                puzzleRoot
            );

            EditorSceneManager.SaveScene(scene, OutputScenePath);
            AssetDatabase.Refresh();

            Debug.Log($"[PuzzleMapBuilder] 2-스위치 퍼즐맵 생성 완료: {OutputScenePath}");
            EditorUtility.DisplayDialog(
                "퍼즐맵 생성 완료!",
                "Assets/Scenes/PuzzleStage_01.unity 가 생성되고 열렸습니다!\n\n" +
                "[공략 방법]\n" +
                "1. 스위치 #1 (왼쪽 위): 중앙 발판에서 강철벽 너머로 포물선 화살 쏘기\n" +
                "2. 스위치 #2 (오른쪽 위): 끈끈이벽 타고 올라가 낮은 천장을 Shift 구르기로 통과 후 화살 쏘기\n" +
                "3. 2개 모두 켜지면 셀레스트 문이 열리고 퍼즐 배경이 소멸하며 보상을 얻을 수 있습니다!",
                "확인"
            );
        }

        private static GameObject SpawnPrefab(string path, string name, Vector3 position)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                Debug.LogWarning($"[PuzzleMapBuilder] 프리팹을 찾을 수 없습니다: {path}");
                return null;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.position = position;
            return instance;
        }

        private static GameObject SpawnBox(string prefabPath, string name, Vector3 pos, Vector3 scale, Transform parent)
        {
            GameObject obj = SpawnPrefab(prefabPath, name, pos);
            if (obj == null)
            {
                obj = CreateSquareObject(name, pos, scale, Color.white, 0, parent);
                obj.layer = LayerMask.NameToLayer("Ground") >= 0 ? LayerMask.NameToLayer("Ground") : 0;
                obj.AddComponent<BoxCollider2D>();
                return obj;
            }

            obj.transform.SetParent(parent, true);
            obj.transform.localScale = scale;
            return obj;
        }

        private static ArrowTargetSwitch CreateArrowSwitch(
            string name,
            Vector3 pos,
            Transform parent,
            SwitchMode mode,
            bool requireFullCharge)
        {
            GameObject obj = CreateSquareObject(name, pos, new Vector3(0.85f, 0.85f, 1f), new Color(0.9f, 0.25f, 0.25f, 1f), 2, parent);
            obj.AddComponent<BoxCollider2D>();
            ArrowTargetSwitch sw = obj.AddComponent<ArrowTargetSwitch>();

            SerializedObject so = new SerializedObject(sw);
            so.FindProperty("switchMode").enumValueIndex = (int)mode;
            so.FindProperty("requireFullCharge").boolValue = requireFullCharge;
            so.ApplyModifiedPropertiesWithoutUndo();

            return sw;
        }

        private static PuzzleDoor2D CreatePuzzleDoor(
            string name,
            Vector3 pos,
            Vector3 scale,
            Vector2 openOffset,
            ArrowTargetSwitch[] switches,
            Transform parent)
        {
            GameObject obj = CreateSquareObject(name, pos, scale, new Color(0.25f, 0.75f, 0.9f, 1f), 2, parent);
            int groundLayer = LayerMask.NameToLayer("Ground");
            if (groundLayer >= 0)
            {
                obj.layer = groundLayer;
            }

            obj.AddComponent<BoxCollider2D>();
            PuzzleDoor2D door = obj.AddComponent<PuzzleDoor2D>();

            SerializedObject so = new SerializedObject(door);
            SerializedProperty arr = so.FindProperty("requiredSwitches");
            arr.arraySize = switches.Length;
            for (int i = 0; i < switches.Length; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = switches[i];
            }
            so.FindProperty("openOffset").vector2Value = openOffset;
            so.ApplyModifiedPropertiesWithoutUndo();

            return door;
        }

        private static void CreatePickupItem(
            string name,
            Vector3 pos,
            Color color,
            PickupRewardType rewardType,
            Transform parent)
        {
            GameObject obj = CreateSquareObject(name, pos, new Vector3(0.6f, 0.6f, 1f), color, 3, parent);
            obj.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            BoxCollider2D col = obj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            AbilityPickup2D pickup = obj.AddComponent<AbilityPickup2D>();
            SerializedObject so = new SerializedObject(pickup);
            so.FindProperty("rewardType").enumValueIndex = (int)rewardType;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite GetUnitSquareSprite()
        {
            GameObject groundPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefabPath);
            if (groundPrefab != null)
            {
                SpriteRenderer groundSr = groundPrefab.GetComponentInChildren<SpriteRenderer>();
                if (groundSr != null && groundSr.sprite != null)
                {
                    return groundSr.sprite;
                }
            }

            return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        }

        private static GameObject CreateSquareObject(
            string name,
            Vector3 pos,
            Vector3 scale,
            Color color,
            int sortingOrder,
            Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(parent, false);
            obj.transform.position = pos;
            obj.transform.localScale = scale;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = GetUnitSquareSprite();
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return obj;
        }
    }
}
