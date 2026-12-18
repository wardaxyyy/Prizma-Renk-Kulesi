using UnityEditor;
using UnityEngine;

/// <summary>
/// Assets/Art klasörüne gelen her PNG'yi otomatik olarak piksel-art sprite ayarlarıyla içe aktarır.
/// Böylece proje ilk açıldığında Inspector'dan tek tek ayar yapmak gerekmez.
/// </summary>
public class SpriteImportSettings : AssetPostprocessor
{
    public const string ArtFolder = "Assets/Art";
    public const float PixelsPerUnit = 16f;

    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(ArtFolder)) return;
        Apply((TextureImporter)assetImporter);
    }

    public static bool NeedsFix(TextureImporter importer)
    {
        return importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Single
            || !Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit)
            || importer.filterMode != FilterMode.Point;
    }

    public static void Apply(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = PixelsPerUnit; // 16 piksel = 1 Unity birimi
        importer.filterMode = FilterMode.Point;        // piksel sanatı bulanıklaşmasın
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
