using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace MySecondTry.EditorTools
{
    public static class TileSetPhysicsOutlineFixer
    {
        private const string MossyTileSetPath = "Assets/Art/Sprites/Tilesets/Mossy Tileset/Mossy - TileSet.png";

        // 512px 타일 기준, 이끼 풀잎이 있는 바깥쪽 면을 안쪽으로 깎을 픽셀 여백 (검은 바위 경계 맞춤)
        private const float MossEdgeInsetPixels = 104f;

        [MenuItem("Tools/MySecondTry/Auto-Fix Mossy TileSet Physics Outlines (Straight Boxes)")]
        public static void FixMossyTileSetOutlines()
        {
            TextureImporter importer = AssetImporter.GetAtPath(MossyTileSetPath) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog(
                    "파일을 찾을 수 없음",
                    $"다음 경로에서 Mossy - TileSet.png를 찾지 못했습니다:\n{MossyTileSetPath}",
                    "확인"
                );
                return;
            }

            // 원본 PNG 픽셀 직접 읽기 (MaxSize 축소 영향 없이 512x512 원본 해상도 기준으로 정확히 분석)
            string fullPath = Path.GetFullPath(MossyTileSetPath);
            byte[] pngBytes = File.ReadAllBytes(fullPath);
            Texture2D rawTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            rawTex.LoadImage(pngBytes);

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            SpriteRect[] spriteRects = dataProvider.GetSpriteRects();
            ISpritePhysicsOutlineDataProvider outlineProvider = dataProvider.GetDataProvider<ISpritePhysicsOutlineDataProvider>();

            if (spriteRects == null || spriteRects.Length == 0 || outlineProvider == null)
            {
                Object.DestroyImmediate(rawTex);
                EditorUtility.DisplayDialog(
                    "슬라이스 필요",
                    "먼저 Mossy - TileSet.png를 512x512로 Slice + Apply 해주세요!",
                    "확인"
                );
                return;
            }

            int fixedCount = 0;
            for (int i = 0; i < spriteRects.Length; i++)
            {
                SpriteRect sr = spriteRects[i];
                Rect r = sr.rect;

                if (IsRectMostlyEmpty(rawTex, r))
                {
                    outlineProvider.SetOutlines(sr.spriteID, new List<Vector2[]>());
                    continue;
                }

                // 각 변의 중앙부가 '완전히 불투명한 검은 바위'면 옆 타일과 이어지는 안쪽 면 -> 여백 0
                // 투명하거나 초록 이끼가 있으면 바깥쪽 면 -> MossEdgeInsetPixels 만큼 안쪽으로 직각 깎기!
                bool leftIsSolidRock = IsEdgeSolidRock(rawTex, r, EdgeSide.Left);
                bool rightIsSolidRock = IsEdgeSolidRock(rawTex, r, EdgeSide.Right);
                bool bottomIsSolidRock = IsEdgeSolidRock(rawTex, r, EdgeSide.Bottom);
                bool topIsSolidRock = IsEdgeSolidRock(rawTex, r, EdgeSide.Top);

                float halfW = r.width * 0.5f;
                float halfH = r.height * 0.5f;

                float minX = -halfW + (leftIsSolidRock ? 0f : MossEdgeInsetPixels);
                float maxX = halfW - (rightIsSolidRock ? 0f : MossEdgeInsetPixels);
                float minY = -halfH + (bottomIsSolidRock ? 0f : MossEdgeInsetPixels);
                float maxY = halfH - (topIsSolidRock ? 0f : MossEdgeInsetPixels);

                if (maxX <= minX + 16f || maxY <= minY + 16f)
                {
                    minX = -halfW + 64f;
                    maxX = halfW - 64f;
                    minY = -halfH + 64f;
                    maxY = halfH - 64f;
                }

                // Sprite Physics Outline 좌표계는 스프라이트 중심(0,0) 기준 반시계 방향 4점
                Vector2[] box =
                {
                    new Vector2(minX, minY),
                    new Vector2(maxX, minY),
                    new Vector2(maxX, maxY),
                    new Vector2(minX, maxY)
                };

                outlineProvider.SetOutlines(sr.spriteID, new List<Vector2[]> { box });
                fixedCount++;
            }

            dataProvider.Apply();
            importer.SaveAndReimport();
            Object.DestroyImmediate(rawTex);

            EditorUtility.DisplayDialog(
                "충돌판정 직각 정렬 완료!",
                $"Mossy - TileSet.png의 타일 {fixedCount}개 충돌판정을 모두 100% 직각 사각형으로 자동 정렬했습니다!\n\n" +
                "(씬의 Tilemap에 바로 반영되지 않으면 Tilemap Collider 2D 체크를 한 번 껐다 켜주세요!)",
                "확인"
            );
        }

        private enum EdgeSide
        {
            Left,
            Right,
            Bottom,
            Top
        }

        private static bool IsRectMostlyEmpty(Texture2D tex, Rect r)
        {
            int opaque = 0;
            int step = 32;
            for (int y = (int)r.yMin; y < (int)r.yMax; y += step)
            {
                for (int x = (int)r.xMin; x < (int)r.xMax; x += step)
                {
                    if (tex.GetPixel(x, y).a > 0.5f)
                    {
                        opaque++;
                        if (opaque >= 4) return false;
                    }
                }
            }
            return true;
        }

        private static bool IsEdgeSolidRock(Texture2D tex, Rect r, EdgeSide side)
        {
            // 해당 변의 안쪽 16px 지점 중앙 50% 구간을 샘플링해서 대부분 검은 바위(어둡고 불투명)인지 확인
            int samples = 9;
            int darkRockHits = 0;

            for (int i = 0; i < samples; i++)
            {
                float t = Mathf.Lerp(0.25f, 0.75f, i / (float)(samples - 1));
                int px, py;

                switch (side)
                {
                    case EdgeSide.Left:
                        px = (int)(r.xMin + 12f);
                        py = (int)Mathf.Lerp(r.yMin, r.yMax - 1f, t);
                        break;
                    case EdgeSide.Right:
                        px = (int)(r.xMax - 12f);
                        py = (int)Mathf.Lerp(r.yMin, r.yMax - 1f, t);
                        break;
                    case EdgeSide.Bottom:
                        px = (int)Mathf.Lerp(r.xMin, r.xMax - 1f, t);
                        py = (int)(r.yMin + 12f);
                        break;
                    default: // Top
                        px = (int)Mathf.Lerp(r.xMin, r.xMax - 1f, t);
                        py = (int)(r.yMax - 12f);
                        break;
                }

                Color c = tex.GetPixel(px, py);
                // 불투명하고 어두운 바위 색(이끼 초록이 아닌 검정에 가까운 픽셀)
                if (c.a > 0.85f && c.r < 0.08f && c.g < 0.08f && c.b < 0.08f)
                {
                    darkRockHits++;
                }
            }

            return darkRockHits >= 6;
        }
    }
}
