using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 文字会话持有的共享动态字体, 生命周期覆盖 TextCore 的静态更新队列. </summary>
    internal static class RuntimeFonts
    {
        private const uint UNDERLINE_CHARACTER = 0x5F;

        private const int UNDERLINE_ATLAS_SIZE = 128;

        private static readonly Dictionary<Font, Entry> _fonts = new();

        private static readonly List<Entry> _retired = new(); // 已替换的字体随文字会话回收, 保留 TextCore 尚未消费的引用.

        internal static int Revision { get; private set; }

        static RuntimeFonts()
        {
#if UNITY_EDITOR
            // Application.quitting 在退出 Play 时也会触发, 而关闭 Domain Reload 后 TextCore 队列仍然存活.
            UnityEditor.EditorApplication.quitting += Release;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += Release;
#else
            Application.quitting += Release;
#endif
        }

        /// <summary> 同一源字体复用 SDF 资源, 窗口关闭或模块重启不销毁共享图集. </summary>
        internal static FontAsset Get(Font source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (!_fonts.TryGetValue(source, out var entry))
            {
                entry = new Entry(source);
                _fonts.Add(source, entry);
            }
            else if (!entry.IsValid())
            {
                var replacement = new Entry(source);

                _retired.Add(entry);
                entry = replacement;
                _fonts[source] = entry;
                Revision++;
            }

            entry.ProtectTextures();
            return entry.asset;
        }

        // 仅在文字系统结束或重载时回收, 不能随 View 或工具模块释放.
        private static void Release()
        {
            foreach (var entry in _fonts.Values)
            {
                entry.Dispose();
            }

            foreach (var entry in _retired)
            {
                entry.Dispose();
            }

            _fonts.Clear();
            _retired.Clear();
            Revision++;
        }

        private static void DestroyResource(UnityEngine.Object resource)
        {
            if (resource == null) return;

            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(resource);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(resource);
            }
        }

        private sealed class Entry : IDisposable
        {
            internal readonly FontAsset asset;

            private readonly FontAsset _underline;

            private int _checkedGlyphs = -1;

            private int _checkedAtlases = -1; // 图集页数改变时也重新检查字形引用.

            /// <summary> 使用 Unity 2022 默认动态字体规格, 保留中日韩文本的多图集能力. </summary>
            internal Entry(Font source)
            {
                asset = FontAsset.CreateFontAsset(source);
                if (asset == null)
                {
                    throw new InvalidOperationException("Cannot create GameDevTools FontAsset: " + source.name);
                }

                asset.name = source.name + " (GameDevTools Runtime)";
                asset.hideFlags = HideFlags.HideAndDontSave;
                asset.isMultiAtlasTexturesEnabled = true;
                asset.material.hideFlags = HideFlags.HideAndDontSave;
                _underline = CreateUnderline(source);
            }

            internal bool IsValid()
            {
                if (asset == null || asset.material == null) return false;

                if (_underline == null || _underline.material == null || _underline.atlasTexture == null || _underline.material.mainTexture != _underline.atlasTexture) return false;

                var textures = asset.atlasTextures;
                var count = asset.atlasTextureCount;

                if (textures == null || count <= 0 || textures.Length < count) return false;

                for (var index = 0; index < count; index++)
                {
                    if (textures[index] == null) return false;
                }

                if (asset.material.mainTexture != textures[0]) return false;

                var glyphs = asset.glyphTable;

                if (_checkedGlyphs == glyphs.Count && _checkedAtlases == count) return true;

                foreach (var glyph in glyphs)
                {
                    if (glyph.atlasIndex < 0 || glyph.atlasIndex >= count) return false;
                }

                _checkedGlyphs = glyphs.Count;
                _checkedAtlases = count;
                return true;
            }

            /// <summary> 追加图集页也保持运行时所有权, 不只保护第一页纹理. </summary>
            internal void ProtectTextures()
            {
                // TextCore 的同字体多图集路径沿用正文材质, 独立字形资产使装饰线使用自己的材质.
                if (_underline.characterLookupTable.TryGetValue(UNDERLINE_CHARACTER, out var character))
                {
                    asset.characterLookupTable[UNDERLINE_CHARACTER] = character;
                }

                _underline.atlasTexture.hideFlags = HideFlags.HideAndDontSave;
                var textures = asset.atlasTextures;

                for (var index = 0; index < asset.atlasTextureCount; index++)
                {
                    var texture = textures[index];

                    if (texture != null && texture.hideFlags != HideFlags.HideAndDontSave)
                    {
                        texture.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
            }

            /// <summary> FontAsset 自身负责释放图集和材质, 不卸载原始 TTF 或 OTF. </summary>
            public void Dispose()
            {
                DestroyResource(asset);
                DestroyResource(_underline);
            }

            // 与正文字体保持相同的字形度量, 只准备下划线和删除线共用的下划线字符.
            private FontAsset CreateUnderline(Font source)
            {
                var result = FontAsset.CreateFontAsset(source, (int)asset.faceInfo.pointSize, asset.atlasPadding, asset.atlasRenderMode, UNDERLINE_ATLAS_SIZE, UNDERLINE_ATLAS_SIZE);

                if (result == null) throw new InvalidOperationException("Cannot create GameDevTools underline FontAsset: " + source.name);

                result.name = source.name + " (GameDevTools Underline)";
                result.hideFlags = HideFlags.HideAndDontSave;
                result.material.hideFlags = HideFlags.HideAndDontSave;
                result.isMultiAtlasTexturesEnabled = false;
                result.TryAddCharacters("_");
                return result;
            }
        }
    }
}
