using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sanmon.GameDevTools.Editor
{
    /// <summary> 公共 UI 纹理使用同一导入规格, 与图文混排 Sprite 图标分开. </summary>
    internal sealed class TextureAssetImporter : AssetPostprocessor
    {
        private const string RESOURCE_ROOT = "Assets/Resources/Sanmon/GameDevTools/UIStyle/";

        private const string TEMPLATE_ROOT = "Packages/com.sanmon.gamedevtools/DefaultResources/UIStyle/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(RESOURCE_ROOT, StringComparison.Ordinal) && !assetPath.StartsWith(TEMPLATE_ROOT, StringComparison.Ordinal)) return;

            var name = Path.GetFileName(assetPath);
            if (name != "SurfaceTexture.png" && name != "WindowFrame.png" && name != "HeaderPattern.png" && name != "HeaderDecoration.png" && name != "FloatingBadge.png" && name != "WindowResize.png") return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.streamingMipmaps = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.crunchedCompression = false;
        }
    }
}
