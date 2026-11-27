using UnityEditor;
using UnityEngine;

namespace Cardian.EditorTools
{
    /// <summary>
    /// scrabling 「32x32 Pixel Isometric Tiles」 원본 타일(Assets/Art/Field/scrabling/sc_NNN.png)을 손대지 않은 그대로 쓰기 위한 가져오기 설정.
    /// 필드 블록과 같은 32 PPU · 가운데 피벗 · 점 필터 · 무압축. 그림은 ArtSource/third_party/scrabling_iso에서 복사만 한다(크레딧 "scrabling").
    /// </summary>
    public sealed class ScrablingImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').StartsWith("Assets/Art/Field/scrabling/")) return;
            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 32f;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteAlignment = (int)SpriteAlignment.Center;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteExtrude = 0;
            imp.SetTextureSettings(s);
        }
    }
}
