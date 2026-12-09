using UnityEditor;
using UnityEngine;

// Піксель-арт з Assets/Resources/Art: спрайт 16 px = 1 юніт, без розмиття і стиснення,
// FullRect — щоб працював Tiled-режим (плитка підлоги та стін).
public class PixelArtImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("Assets/Resources/Art/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.alphaIsTransparency = true;
        ti.wrapMode = TextureWrapMode.Repeat;   // фон меню тайлиться через UV
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteAlignment = (int)SpriteAlignment.Center;
        s.spriteGenerateFallbackPhysicsShape = false;
        ti.SetTextureSettings(s);
    }
}
