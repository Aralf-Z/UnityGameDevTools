using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using Sanmon.GameDevTools.GameUI;

namespace Sanmon.GameDevTools.Editor
{
    /// <summary> 将已登记主题的图标生成为 TextCore SpriteAsset, 原始 PNG 及已有资产 GUID 保持不变. </summary>
    [InitializeOnLoad]
    internal sealed class NativeSpriteAssetImporter : AssetPostprocessor, IPreprocessBuildWithReport
    {
        private const string ICON_ROOT = StyleInitializer.ASSET_ROOT + "/Icon/";
        private const string CATALOG_PATH = StyleInitializer.ASSET_ROOT + "/Style.asset";
        private const string ASSET_NAME = "NativeIcons";
        private const int ATLAS_SIZE = 4096;
        private const int FACE_SIZE = 64;
        private const float ASCENT = 56f;

        private static readonly HashSet<string> _changedThemes = new(StringComparer.Ordinal);

        private static bool _queued;
        private static bool _rebuildAll;

        public int callbackOrder => 20;

        static NativeSpriteAssetImporter()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            QueueInitialize();
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom, bool didDomainReload)
        {
            var changed = imported.Concat(deleted).Concat(moved).Concat(movedFrom);
            var relevant = false;

            foreach (var path in changed)
            {
                relevant |= RecordChange(path);
            }

            if (relevant || didDomainReload) QueueInitialize();
        }

        private static bool RecordChange(string path)
        {
            if (path == CATALOG_PATH)
            {
                _rebuildAll = true;
                return true;
            }

            if (!path.StartsWith(ICON_ROOT, StringComparison.Ordinal) || !path.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || Path.GetFileNameWithoutExtension(path) == ASSET_NAME) return false;

            var relative = path.Substring(ICON_ROOT.Length);
            var separator = relative.LastIndexOf('/');
            if (separator < 0) return false;

            var theme = relative.Substring(0, separator);

            if (theme == "Shared")
            {
                _rebuildAll = true;
            }
            else
            {
                _changedThemes.Add(theme);
            }

            return true;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode) QueueInitialize();
        }

        private static void QueueInitialize()
        {
            if (_queued) return;

            _queued = true;
            EditorApplication.delayCall += InitializeWhenReady;
        }

        private static void InitializeWhenReady()
        {
            _queued = false;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                QueueInitialize();
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            try
            {
                GenerateCatalog(false);
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameDevTools] Native icon generation failed. Fix the source icons and reimport them before building.\n" + exception);
            }
        }

        private static void GenerateCatalog(bool required)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<Style>(CATALOG_PATH);
            if (catalog == null)
            {
                if (required) throw new BuildFailedException("Missing GameDevTools Style: " + CATALOG_PATH);

                return;
            }

            var themes = (catalog.uiStyles ?? Array.Empty<UIStyleEntry>()).Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.path))
                .Select(entry => ThemeName(entry.path))
                .Distinct(StringComparer.Ordinal);

            foreach (var theme in themes)
            {
                if (_rebuildAll || _changedThemes.Contains(theme) || MissingAssets(theme)) GenerateTheme(theme);
            }

            _rebuildAll = false;
            _changedThemes.Clear();
        }

        private static string ThemeName(string path)
        {
            var theme = path.Replace('\\', '/').Trim('/');
            if (theme.StartsWith("UIStyle/", StringComparison.Ordinal)) theme = theme.Substring("UIStyle/".Length);

            var segments = theme.Split('/');
            if (segments.Any(segment => string.IsNullOrEmpty(segment) || segment == "." || segment == ".." || segment.IndexOf(':') >= 0))
            {
                throw new InvalidDataException("Invalid GameDevTools UI style path: " + path);
            }

            return theme;
        }

        private static bool MissingAssets(string theme)
        {
            var prefix = ICON_ROOT + theme + "/" + ASSET_NAME;
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + ".png");
            var material = AssetDatabase.LoadAssetAtPath<Material>(prefix + ".mat");
            var asset = AssetDatabase.LoadAssetAtPath<SpriteAsset>(prefix + ".asset");

            return atlas == null || material == null || asset == null || asset.spriteSheet != atlas || asset.material != material || material.mainTexture != atlas || asset.spriteCharacterTable.Count == 0;
        }

        private static void GenerateTheme(string theme)
        {
            var sources = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            CollectIcons(ICON_ROOT + "Shared", sources);
            CollectIcons(ICON_ROOT + theme, sources);
            if (sources.Count == 0) throw new InvalidDataException("No GameDevTools icon PNGs for theme: " + theme);

            var textures = new List<Texture2D>();
            var atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false);

            try
            {
                foreach (var source in sources) textures.Add(DecodeIcon(source.Value));

                var rectangles = atlas.PackTextures(textures.ToArray(), 2, ATLAS_SIZE, false);

                ValidatePacking(atlas, textures, rectangles);
                SaveTheme(theme, sources.Keys.ToArray(), atlas, rectangles);
            }
            finally
            {
                foreach (var texture in textures) UnityEngine.Object.DestroyImmediate(texture);

                UnityEngine.Object.DestroyImmediate(atlas);
            }
        }

        private static void CollectIcons(string folder, IDictionary<string, string> sources)
        {
            if (!Directory.Exists(folder)) return;

            foreach (var path in Directory.GetFiles(folder, "*", SearchOption.TopDirectoryOnly))
            {
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;

                var key = Path.GetFileNameWithoutExtension(path);
                if (key != ASSET_NAME) sources[key] = path;
            }
        }

        // 文件解码使用临时可读副本, 不修改项目源纹理的 Read/Write 或 Sprite 设置.
        private static Texture2D DecodeIcon(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

            try
            {
                var bytes = File.ReadAllBytes(path);
                if (!ImageConversion.LoadImage(texture, bytes, false)) throw new InvalidDataException("Cannot decode icon PNG: " + path);

                texture.name = Path.GetFileNameWithoutExtension(path);
                return texture;
            }
            catch
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw;
            }
        }

        private static void ValidatePacking(Texture2D atlas, IReadOnlyList<Texture2D> textures, IReadOnlyList<Rect> rectangles)
        {
            if (rectangles.Count != textures.Count) throw new InvalidDataException("Cannot pack the GameDevTools native icon atlas.");

            for (var index = 0; index < textures.Count; index++)
            {
                var width = Mathf.RoundToInt(rectangles[index].width * atlas.width);
                var height = Mathf.RoundToInt(rectangles[index].height * atlas.height);
                if (width != textures[index].width || height != textures[index].height)
                {
                    throw new InvalidDataException("Native icon atlas exceeds " + ATLAS_SIZE + " pixels; packing would resize icon: " + textures[index].name);
                }
            }
        }

        private static void SaveTheme(string theme, IReadOnlyList<string> names, Texture2D packed, IReadOnlyList<Rect> rectangles)
        {
            var folder = ICON_ROOT + theme;
            var prefix = folder + "/" + ASSET_NAME;
            var shader = FindSpriteShader();

            EnsureFolder(folder);
            var material = LoadOrCreate<Material>(prefix + ".mat", () => new Material(shader));
            var asset = LoadOrCreate<SpriteAsset>(prefix + ".asset", ScriptableObject.CreateInstance<SpriteAsset>);
            var bytes = packed.EncodeToPNG();

            File.WriteAllBytes(prefix + ".png", bytes);
            AssetDatabase.ImportAsset(prefix + ".png", ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(prefix + ".png");
            if (atlas == null) throw new InvalidDataException("Cannot import native icon atlas: " + prefix + ".png");

            material.name = ASSET_NAME + " (" + theme + ")";
            material.shader = shader;
            material.mainTexture = atlas;
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);

            ConfigureAsset(asset, atlas, material, theme);
            FillTables(asset, names, rectangles, atlas);
            EditorUtility.SetDirty(material);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(material);
            AssetDatabase.SaveAssetIfDirty(asset);
        }

        private static T LoadOrCreate<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            if (File.Exists(path)) throw new InvalidDataException("Native icon output has an unexpected asset type: " + path);

            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Shader FindSpriteShader()
        {
            foreach (var name in new[] { "TextMeshPro/Sprite", "Text/Sprite", "Hidden/TextCore/Sprite" })
            {
                var shader = Shader.Find(name);
                if (shader != null) return shader;
            }

            throw new InvalidOperationException("Cannot find a native TextCore sprite shader.");
        }

        // TextCore 2022.3 的图集与 FaceInfo setter 不公开, 仅在 Editor 通过原生序列化接口写入.
        private static void ConfigureAsset(SpriteAsset asset, Texture2D atlas, Material material, string theme)
        {
            var serialized = new SerializedObject(asset);
            var sheet = serialized.FindProperty("m_SpriteAtlasTexture");
            var face = serialized.FindProperty("m_FaceInfo");
            if (sheet == null || face == null) throw new InvalidOperationException("Unsupported TextCore SpriteAsset serialization layout.");

            sheet.objectReferenceValue = atlas;
            face.FindPropertyRelative("m_PointSize").intValue = FACE_SIZE;
            face.FindPropertyRelative("m_Scale").floatValue = 1f;
            face.FindPropertyRelative("m_LineHeight").floatValue = FACE_SIZE;
            face.FindPropertyRelative("m_AscentLine").floatValue = ASCENT;
            face.FindPropertyRelative("m_Baseline").floatValue = 0f;
            face.FindPropertyRelative("m_DescentLine").floatValue = ASCENT - FACE_SIZE;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            asset.name = ASSET_NAME + " (" + theme + ")";
            asset.hashCode = 0;
            asset.material = material;
        }

        private static void FillTables(SpriteAsset asset, IReadOnlyList<string> names, IReadOnlyList<Rect> rectangles, Texture2D atlas)
        {
            asset.spriteGlyphTable.Clear();
            asset.spriteCharacterTable.Clear();
            for (var index = 0; index < names.Count; index++)
            {
                var rectangle = rectangles[index];
                var x = Mathf.RoundToInt(rectangle.x * atlas.width);
                var y = Mathf.RoundToInt(rectangle.y * atlas.height);
                var width = Mathf.RoundToInt(rectangle.width * atlas.width);
                var height = Mathf.RoundToInt(rectangle.height * atlas.height);
                var advance = (float)FACE_SIZE * width / height;
                var metrics = new GlyphMetrics(advance, FACE_SIZE, 0, ASCENT, advance);
                var glyphRectangle = new GlyphRect(x, y, width, height);
                var glyph = new SpriteGlyph((uint)index, metrics, glyphRectangle, 1f, 0);
                var character = new SpriteCharacter(0xE000u + (uint)index, asset, glyph)
                { name = names[index] };

                asset.spriteGlyphTable.Add(glyph);
                asset.spriteCharacterTable.Add(character);
            }

            asset.UpdateLookupTables();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;

            var parent = Path.GetDirectoryName(folder).Replace('\\', '/');

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(ICON_ROOT, StringComparison.Ordinal) || Path.GetFileName(assetPath) != ASSET_NAME + ".png") return;

            var importer = (TextureImporter)assetImporter;

            importer.textureType = TextureImporterType.Default;
            importer.textureShape = TextureImporterShape.Texture2D;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = ATLAS_SIZE;
        }

        /// <summary> Style 初始化之后补齐原生图标资产, 失败时中止构建以免发布缺失的 Sprite. </summary>
        public void OnPreprocessBuild(BuildReport report) => GenerateCatalog(true);
    }
}
