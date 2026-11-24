using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Cardian.EditorTools
{
    /// <summary>
    /// Galmuri(OFL) TTF → 픽셀 정렬 TMP 폰트 에셋(Raster Hinted, Point 필터, 동적 아틀라스).
    /// 각 폰트는 설계 크기로만 쓴다: Galmuri11=12px, Galmuri9=10px, Galmuri7=8px. (UI 캔버스 단위, 화면에서는 ×배율)
    /// </summary>
    public static class FontSetup
    {
        const string Dir = "Assets/Fonts/Galmuri";

        static readonly (string ttf, string asset, int size)[] Fonts =
        {
            ("Galmuri11.ttf", "Galmuri11_12px", 12),
            ("Galmuri9.ttf", "Galmuri9_10px", 10),
            ("Galmuri7.ttf", "Galmuri7_8px", 8),
        };

        // 미리 아틀라스에 넣어둘 글자(런타임 첫 표시 끊김 감소). 나머지 한글은 필요할 때 동적으로 추가된다.
        const string Prewarm =
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~" +
            "×→▲▼·…%" +
            "인벤토리덱버린카드장착칸선제연계마무리전투개시턴적의공격패링경합반격성공실패승리패배다시하기" +
            "베기사슬찌르기마력날세우기룬각인막기응급약피해회복받는오른쪽모든이번노린이면이벤트대시회타격추가" +
            "리에트가용병이끼고블린시작숲의뢰출현카드를배치하세요남은시간방어체력스킬배치놓기선택";

        [MenuItem("Cardian/Create Pixel Fonts (Galmuri)")]
        public static void CreateMenu()
        {
            Create();
            Debug.Log(AssetWiring.Wire());
        }

        public static void RunBatch()
        {
            try
            {
                Create();
                Debug.Log(AssetWiring.Wire());
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogError(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Create()
        {
            foreach (var (ttf, assetName, size) in Fonts)
            {
                string ttfPath = $"{Dir}/{ttf}";
                string assetPath = $"{Dir}/{assetName}.asset";
                var font = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
                if (font == null) { Debug.LogWarning($"[Font] {ttfPath} 없음"); continue; }
                if (File.Exists(assetPath)) AssetDatabase.DeleteAsset(assetPath);

                var fa = TMP_FontAsset.CreateFontAsset(font, size, 1, GlyphRenderMode.RASTER_HINTED, 2048, 2048,
                                                       AtlasPopulationMode.Dynamic, true);
                if (fa == null) { Debug.LogError($"[Font] {ttf} 폰트 에셋 생성 실패"); continue; }
                fa.name = assetName;
                AssetDatabase.CreateAsset(fa, assetPath);

                var tex = fa.atlasTextures[0];
                tex.name = assetName + " Atlas";
                tex.filterMode = FilterMode.Point;
                AssetDatabase.AddObjectToAsset(tex, fa);
                fa.material.name = assetName + " Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);

                fa.TryAddCharacters(Prewarm, out string missing);
                foreach (var t in fa.atlasTextures) if (t != null) t.filterMode = FilterMode.Point;
                if (!string.IsNullOrEmpty(missing)) Debug.Log($"[Font] {assetName} 없는 글자: {missing}");

                EditorUtility.SetDirty(fa);
                Debug.Log($"[Font] {assetName} 생성 (샘플링 {size}px, Raster Hinted, Point)");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }
    }
}
