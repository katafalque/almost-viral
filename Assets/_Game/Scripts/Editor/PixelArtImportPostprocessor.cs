using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Enforces the Phase-4 pixel-art import contract (SPEC-pixel-pivot-phase4 §1.3) on every
    /// texture under Assets/_Game/Art/Pixel/. Implemented as an OnPreprocessTexture guard (not a
    /// one-shot fixer script) so re-imports stay correct forever (asset-import-pipeline skill).
    /// PPU = 1: presentation is 100% UI Toolkit background-image, where PPU has zero rendering
    /// effect, so 1 sprite-px == 1 Unity unit and the anchor table's numbers transfer literally.
    /// </summary>
    public sealed class PixelArtImportPostprocessor : AssetPostprocessor
    {
        private const string PixelArtRoot = "Assets/_Game/Art/Pixel/";

        /// <summary>SPEC-ui-layout-v2.md §8.2: the app-shell kit (nav bar, tab icons,
        /// chips, create button, stat icons) lives under a sibling root — same pixel-art
        /// contract, previously unguarded (manual per-texture settings only). Extending
        /// the path check here also retro-fixes the existing UIPixel set on next
        /// reimport; non-destructive, Editor-assembly only.</summary>
        private const string UiPixelRoot = "Assets/_Game/Art/UIPixel/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(PixelArtRoot) && !assetPath.StartsWith(UiPixelRoot)) return;

            var importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 1f;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.maxTextureSize = 2048;

            // spriteMeshType / spriteExtrude / spriteAlignment are no longer direct
            // TextureImporter properties in this Unity version — they live on
            // TextureImporterSettings (Read/SetTextureSettings round-trip).
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteExtrude = 0;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);

            var iosSettings = importer.GetPlatformTextureSettings("iPhone");
            iosSettings.overridden = true;
            iosSettings.format = TextureImporterFormat.RGBA32;
            iosSettings.textureCompression = TextureImporterCompression.Uncompressed;
            iosSettings.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(iosSettings);

            var androidSettings = importer.GetPlatformTextureSettings("Android");
            androidSettings.overridden = true;
            androidSettings.format = TextureImporterFormat.RGBA32;
            androidSettings.textureCompression = TextureImporterCompression.Uncompressed;
            androidSettings.maxTextureSize = 2048;
            importer.SetPlatformTextureSettings(androidSettings);
        }
    }
}
