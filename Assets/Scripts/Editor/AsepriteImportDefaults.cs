using UnityEditor;
using UnityEditor.U2D.Aseprite;
using UnityEngine;

namespace Cardian.EditorTools
{
    /// <summary>
    /// Assets/Art 아래 .aseprite 파일이 처음 임포트될 때(메타 파일이 없을 때) 프로젝트 규칙을 적용한다.
    /// PPU 32, Point 필터, 무압축, 프레임 병합, 애니메이션 클립 생성, 피벗(캐릭터류는 바닥 중앙).
    /// </summary>
    public class AsepriteImportDefaults : AssetPostprocessor
    {
        static readonly string[] BottomPivotFolders =
        {
            "Assets/Art/Characters/", "Assets/Art/Enemies/",
        };

        // 버전을 올리면 Unity가 전부 다시 임포트한다(아래 ClearStoredSpriteRects 적용용).
        public override uint GetVersion() => 2;

        void OnPreprocessAsset()
        {
            if (!assetPath.StartsWith("Assets/Art/") || !assetPath.EndsWith(".aseprite", System.StringComparison.OrdinalIgnoreCase)) return;
            if (!(assetImporter is AsepriteImporter imp)) return;
            ClearStoredSpriteRects(imp);
            if (!imp.importSettingsMissing) return; // 사람이 바꾼 설정은 존중

            Apply(imp, assetPath);
        }

        /// <summary>
        /// 임포터는 .meta에 저장해 둔 스프라이트 사각형(투명 테두리를 잘라낸 범위)을, 셀 크기·아틀라스 크기가 그대로면 다시 계산하지 않는다.
        /// 그림만 바뀌어 불투명 범위가 달라지면 새 그림이 옛 범위로 잘린다(초상이 잘려 보인 원인).
        /// → 임포트할 때마다 저장된 사각형을 비워 항상 새로 계산하게 한다(스프라이트 ID는 셀에 저장돼 있어 그대로 유지).
        /// </summary>
        static void ClearStoredSpriteRects(AsepriteImporter imp)
        {
            const System.Reflection.BindingFlags F = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            foreach (var name in new[] { "m_AnimatedSpriteImportData", "m_SpriteSheetImportData" })
            {
                var field = typeof(AsepriteImporter).GetField(name, F);
                if (field == null) { Debug.LogWarning("[Aseprite] 임포터 필드 없음(패키지 버전 확인): " + name); continue; }
                (field.GetValue(imp) as System.Collections.IList)?.Clear();
            }
        }

        public static void Apply(AsepriteImporter imp, string path)
        {
            imp.importMode = FileImportModes.AnimatedSprite;
            imp.layerImportMode = LayerImportModes.MergeFrame;
            imp.spritePixelsPerUnit = 32f;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.generateAnimationClips = true;
            imp.generateModelPrefab = true;
            imp.pivotSpace = PivotSpaces.Canvas;

            bool bottom = false;
            foreach (var f in BottomPivotFolders) if (path.StartsWith(f)) bottom = true;
            
            imp.pivotAlignment = bottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center;

            // 배경: 레이어 1장 = 깊이 1장(sky/far/mid/ground/front). 캔버스 기준 왼쪽 아래 피벗 → 같은 자리에 겹치면 원본 구도
            // ui_icons: 레이어 1장 = 아이콘 1개(레이어 이름 = 아이콘 이름)
            if (path.EndsWith("/UI/ui_icons.aseprite") || path.EndsWith("/UI/ui_items.aseprite") || path.EndsWith("/UI/ui_equip.aseprite") || path.EndsWith("/UI/ui_loot.aseprite") || path.EndsWith("/UI/ui_relics.aseprite"))
            {
                imp.layerImportMode = LayerImportModes.IndividualLayers;
                imp.pivotSpace = PivotSpaces.Canvas; // UI_SPEC 3-1: 잘린 위치를 되찾도록 캔버스 기준
                imp.pivotAlignment = SpriteAlignment.Center;
            }
            if (path.StartsWith("Assets/Art/Environment/"))
            {
                imp.layerImportMode = LayerImportModes.IndividualLayers;
                imp.pivotSpace = PivotSpaces.Canvas;
                imp.pivotAlignment = SpriteAlignment.BottomLeft;
            }

            var ps = imp.GetImporterPlatformSettings(BuildTarget.NoTarget);
            if (ps != null)
            {
                ps.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SetImporterPlatformSettings(ps);
            }
        }

        /// <summary>
        /// Assets/Art의 .aseprite를 전부 강제로 다시 임포트(스프라이트 사각형을 새로 계산). 연결·빌드 전에 매번 부른다.
        /// 그림 파일만 바뀐 경우 Unity가 옛 사각형을 유지하는 문제를 확실히 없앤다.
        /// </summary>
        public static void ReimportAllArt()
        {
            int n = 0;
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var g in AssetDatabase.FindAssets("", new[] { "Assets/Art" }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g);
                    if (!p.EndsWith(".aseprite", System.StringComparison.OrdinalIgnoreCase)) continue;
                    AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate);
                    n++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log($"[Aseprite] 아트 {n}개 강제 재임포트(스프라이트 사각형 새로 계산)");
        }

        /// <summary>레이어별 임포트가 필요한 파일(배경·아이콘)이 기본 모드로 들어와 있으면 규칙을 다시 적용하고 재임포트.</summary>
        public static void EnsureLayerModes()
        {
            foreach (var g in AssetDatabase.FindAssets("", new[] { "Assets/Art" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                bool layered = p.StartsWith("Assets/Art/Environment/") || p.EndsWith("/UI/ui_icons.aseprite") || p.EndsWith("/UI/ui_items.aseprite") || p.EndsWith("/UI/ui_equip.aseprite") || p.EndsWith("/UI/ui_loot.aseprite") || p.EndsWith("/UI/ui_relics.aseprite");
                if (!layered || !p.EndsWith(".aseprite", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (!(AssetImporter.GetAtPath(p) is AsepriteImporter imp)) continue;
                bool icons = p.EndsWith("/UI/ui_icons.aseprite") || p.EndsWith("/UI/ui_items.aseprite") || p.EndsWith("/UI/ui_equip.aseprite") || p.EndsWith("/UI/ui_loot.aseprite") || p.EndsWith("/UI/ui_relics.aseprite");
                if (imp.layerImportMode == LayerImportModes.IndividualLayers && (!icons || imp.pivotSpace == PivotSpaces.Canvas)) continue;
                Apply(imp, p);
                imp.SaveAndReimport();
                Debug.Log("[Aseprite] 레이어별 임포트로 재적용: " + p);
            }
        }

        [MenuItem("Cardian/Re-apply Aseprite Import Defaults")]
        static void ReapplyAll()
        {
            var guids = AssetDatabase.FindAssets("", new[] { "Assets/Art" });
            int n = 0;
            foreach (var g in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (!p.EndsWith(".aseprite", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (!(AssetImporter.GetAtPath(p) is AsepriteImporter imp)) continue;
                Apply(imp, p);
                imp.SaveAndReimport();
                n++;
            }
            Debug.Log($"[Aseprite] 임포트 기본값 재적용: {n}개");
        }
    }
}
