using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 已准备完成的主题资源, 提交前不改变界面或配置. </summary>
    internal sealed class AppearanceResources
    {
        internal readonly string uiStyle;

        internal readonly string fontPath;

        internal readonly Font font;

        internal readonly StyleSheet sheet;

        internal readonly SpriteAsset sprites;

        internal AppearanceResources(string uiStyle, string fontPath, Font font, StyleSheet sheet, SpriteAsset sprites)
        {
            this.uiStyle = uiStyle;
            this.fontPath = fontPath;
            this.font = font;
            this.sheet = sheet;
            this.sprites = sprites;
        }
    }

    public static partial class Factory
    {
        private const string MAIN_SHEET_NAME = "GameDevToolUIStyles"; // 工厂挂载的风格外观入口, 其他样式保留原位.

        private const string LAYOUT_SHEET_NAME = "GameDevToolLayout"; // 公共模板的布局标记, 外观必须在其后挂载.

        private static readonly string[] _templateNames =
        {
            "GameDevTool",
            "GameDevToolOptions",
            "GameDevToolCheat",
            "GameDevToolConsole",
            "GameDevToolMacro",
            "CommandButton",
            "CommandCategory",
            "CommandDetails",
            "CommandParameter",
            "FloatingLog",
            "FloatingSettings",
            "HelpWindow",
            "ListItem",
            "MacroButton",
            "MacroGrid",
            "MacroShortcutHint",
            "PinnedDragPreview",
            "PresetButton",
            "SearchHistoryPopup"
        };

        private static readonly Dictionary<string, AppearanceResources> _appearanceCache = new(StringComparer.Ordinal);

        private static readonly Dictionary<string, Font> _fontCache = new(StringComparer.Ordinal);

        private static readonly List<WeakReference<VisualElement>> _menuRoots = new(); // 原生菜单位于 UIDocument 层级之外, 不延长其生命周期.

        private static readonly Dictionary<string, VisualTreeAsset> _templates = new(StringComparer.Ordinal);

        /// <summary> 仅初始化和成功提交后递增, 供测量缓存识别主题变化. </summary>
        internal static int AppearanceVersion { get; private set; }

        internal static IEnumerator PrepareAppearance(string style, string font, Action<AppearanceResources> ready)
        {
            if (ready == null)
            {
                throw new ArgumentNullException(nameof(ready));
            }

            Font loadedFont = null;

            foreach (var path in FontCandidates(font))
            {
                _fontCache.TryGetValue(path, out loadedFont);
                if (Config.IsExternalFont(path))
                {
                    _externalFonts.TryGetValue(path, out loadedFont);
                }
                else if (loadedFont == null)
                {
                    var request = ResourceLoader.LoadAsync<Font>(path);

                    while (!request.isDone)
                    {
                        yield return request;
                    }

                    loadedFont = request.asset as Font;
                }

                if (loadedFont == null)
                {
                    continue;
                }

                font = path;
                _fontCache[path] = loadedFont;
                break;
            }

            if (loadedFont == null)
            {
                font = string.Empty;
            }

            Exception failure = null;

            foreach (var path in CandidatePaths(ResolveUIStylePath(style), _uiStyles.Select(entry => entry.path)))
            {
                AppearanceResources prepared = null;
                var work = PrepareAppearanceCandidate(path, font, loadedFont, value => prepared = value);
                using var lifetime = work as IDisposable;

                while (true)
                {
                    bool moved;
                    object current = null;

                    try
                    {
                        moved = work.MoveNext();
                        if (moved)
                        {
                            current = work.Current;
                        }
                    }
                    catch (Exception exception)
                    {
                        failure = exception;
                        break;
                    }

                    if (!moved)
                    {
                        break;
                    }

                    yield return current;
                }

                if (prepared == null)
                {
                    continue;
                }

                ready(prepared);
                yield break;
            }

            throw new InvalidOperationException(Localization.Get("style.uiStyles.unavailable"), failure);
        }

        // 仅准备风格外观与字体, 公共模板和面板不参与切换.
        private static IEnumerator PrepareAppearanceCandidate(string style, string font, Font loadedFont, Action<AppearanceResources> ready)
        {
            if (ready == null)
            {
                throw new ArgumentNullException(nameof(ready));
            }

            style = NormalizeResourcePath(style);
            if (style == null || !_uiStyles.Any(entry => entry.path == style))
            {
                throw new InvalidOperationException(Localization.Get("ui.Factory_Appearance.PrepareAppearance"));
            }

            yield return null;
            _appearanceCache.TryGetValue(style, out var cached);
            var prefix = style + "/";
            var sheetRequest = cached?.sheet != null
                ? null
                : ResourceLoader.LoadAsync<StyleSheet>(prefix + "GameDevToolUIStyles");
            var spriteRequest = cached?.sprites != null
                ? null
                : ResourceLoader.LoadAsync<SpriteAsset>(NativeSprites.ResourcePath(style));

            if (sheetRequest != null)
            {
                while (!sheetRequest.isDone)
                {
                    yield return sheetRequest;
                }
            }

            if (spriteRequest != null)
            {
                while (!spriteRequest.isDone)
                {
                    yield return spriteRequest;
                }
            }

            var sheet = sheetRequest == null
                ? cached.sheet
                : sheetRequest.asset as StyleSheet;

            if (sheet == null)
            {
                throw new InvalidOperationException(Localization.Format("ui.Factory_Appearance.PrepareAppearance.4", ("p0", (object)(style))));
            }

            var sprites = spriteRequest == null
                ? cached.sprites
                : spriteRequest.asset as SpriteAsset;
            if (sprites == null)
            {
                throw new InvalidOperationException("Missing native text sprites: " + NativeSprites.ResourcePath(style));
            }

            var prepared = new AppearanceResources(style, font, loadedFont, sheet, sprites);

            _appearanceCache[style] = prepared;
            if (loadedFont != null) _fontCache[font] = loadedFont;
            ready(prepared);
        }

        internal static void CommitAppearance(AppearanceResources prepared, VisualElement root, PanelSettings panel)
        {
            if (prepared == null || root == null || panel == null)
            {
                throw new ArgumentNullException(Localization.Get("ui.Factory_Appearance.CommitAppearance"));
            }

            if (prepared.sheet == null)
            {
                throw new InvalidOperationException(Localization.Get("ui.Factory_Appearance.CommitAppearance.2"));
            }

            var sheets = new List<SheetSnapshot>();
            var fonts = new List<FontSnapshot>();
            var roots = new List<VisualElement>
            { root };
            for (var i = _menuRoots.Count - 1; i >= 0; i--)
            {
                if (!_menuRoots[i].TryGetTarget(out var menu))
                {
                    _menuRoots.RemoveAt(i);
                    continue;
                }

                if (!root.Contains(menu) && !roots.Contains(menu))
                {
                    roots.Add(menu);
                }
            }

            try
            {
                foreach (var target in roots)
                {
                    fonts.Add(new FontSnapshot(target));
                    NormalizeThemeSheets(target, prepared.sheet, sheets);
                    ApplyFont(target, prepared.font);
                }
            }
            catch
            {
                for (var i = sheets.Count - 1; i >= 0; i--)
                {
                    sheets[i].Restore();
                }

                foreach (var saved in fonts)
                {
                    saved.Restore();
                }

                throw;
            }

            ActiveUIStyle = prepared.uiStyle;
            ActiveFont = prepared.fontPath;
            _uiStyleSheet = prepared.sheet;
            _font = prepared.font;
            _appearanceCache[prepared.uiStyle] = prepared;
            panel.textSettings.defaultSpriteAsset = prepared.sprites;
            NativeSprites.Use(prepared.sprites);
            AppearanceVersion++;
            Localization.RefreshPresentation();
        }

        internal static TemplateContainer InstantiateTemplate(string name) => InstantiateTemplate(RequireTemplate(name));

        internal static TemplateContainer InstantiateTemplate(VisualTreeAsset template)
        {
            if (template == null)
            {
                throw new ArgumentNullException(nameof(template));
            }

            var instance = template.Instantiate();

            LocalizedBindings.Bind(instance);
            NormalizeThemeSheets(instance);
            instance.RegisterCallback<AttachToPanelEvent>(TemplateAttached);
            return instance;
        }

        /// <summary> 只替换节点直接挂载的主题主样式, 保留无关表及其顺序. </summary>
        internal static void NormalizeThemeSheets(VisualElement root)
        {
            if (root != null && _uiStyleSheet != null)
            {
                NormalizeThemeSheets(root, _uiStyleSheet, null);
            }
        }

        // 初次创建重置外观缓存, 公共模板缓存独立保留.
        private static void InitializeAppearanceCache(StyleSheet sheet)
        {
            _appearanceCache.Clear();
            _fontCache.Clear();
            _appearanceCache[ActiveUIStyle] = new AppearanceResources(ActiveUIStyle, ActiveFont, _font, sheet, NativeSprites.Require(ActiveUIStyle));
            if (_font != null)
            {
                _fontCache[ActiveFont] = _font;
            }

            AppearanceVersion++;
        }

        private static void TemplateAttached(AttachToPanelEvent evt)
        {
            var root = evt.target as VisualElement;

            NormalizeThemeSheets(root);
            TextOpacity.Track(root);
        }

        private static void TrackMenu(VisualElement root)
        {
            for (var i = _menuRoots.Count - 1; i >= 0; i--)
            {
                if (!_menuRoots[i].TryGetTarget(out var tracked))
                {
                    _menuRoots.RemoveAt(i);
                }
                else if (ReferenceEquals(tracked, root)) return;
            }

            _menuRoots.Add(new WeakReference<VisualElement>(root));
            root.RegisterCallback<AttachToPanelEvent>(MenuAttached);
            root.RegisterCallback<DetachFromPanelEvent>(MenuDetached);
        }

        private static void ReleaseTrackedMenus()
        {
            foreach (var reference in _menuRoots)
            {
                if (reference.TryGetTarget(out var root))
                {
                    UntrackMenu(root);
                }
            }

            _menuRoots.Clear();
        }

        private static void UntrackMenu(VisualElement root)
        {
            ReleaseMenuOpacity(root);
            root.UnregisterCallback<AttachToPanelEvent>(MenuAttached);
            root.UnregisterCallback<DetachFromPanelEvent>(MenuDetached);
        }

        private static void MenuAttached(AttachToPanelEvent evt)
        {
            var root = evt.target as VisualElement;

            NormalizeThemeSheets(root);
            ApplyFont(root);
            ApplyMenuOpacity(root);
        }

        private static void MenuDetached(DetachFromPanelEvent evt)
        {
            var root = evt.target as VisualElement;

            if (root == null) return;

            UntrackMenu(root);
            _menuRoots.RemoveAll(reference => !reference.TryGetTarget(out var tracked) || ReferenceEquals(tracked, root));
        }

        // 每个公共模板在布局之后挂载外观, 原生菜单保留原样式位置和其他无关样式.
        private static void NormalizeThemeSheets(VisualElement root, StyleSheet sheet, List<SheetSnapshot> snapshots)
        {
            var themed = new List<int>();
            var layout = -1;

            for (var i = 0; i < root.styleSheets.count; i++)
            {
                if (root.styleSheets[i] != null && root.styleSheets[i].name == MAIN_SHEET_NAME)
                {
                    themed.Add(i);
                }

                if (root.styleSheets[i] != null && root.styleSheets[i].name == LAYOUT_SHEET_NAME)
                {
                    layout = i;
                }
            }

            if ((themed.Count == 0 && layout >= 0) || (themed.Count > 0 && (themed.Count != 1 || root.styleSheets[themed[0]] != sheet)))
            {
                snapshots?.Add(new SheetSnapshot(root));
                var replacement = new List<StyleSheet>();

                for (var i = 0; i < root.styleSheets.count; i++)
                {
                    if (themed.Count > 0 && i == themed[0])
                    {
                        replacement.Add(sheet);
                    }

                    if (!themed.Contains(i))
                    {
                        replacement.Add(root.styleSheets[i]);
                    }

                    if (themed.Count == 0 && i == layout)
                    {
                        replacement.Add(sheet);
                    }
                }

                ReplaceSheets(root, replacement);
            }

            if (layout >= 0 || themed.Count > 0)
            {
                EnsureControlSheetLast(root, snapshots);
            }

            for (var i = 0; i < root.hierarchy.childCount; i++)
            {
                NormalizeThemeSheets(root.hierarchy[i], sheet, snapshots);
            }
        }

        private static void EnsureControlSheetLast(VisualElement root, List<SheetSnapshot> snapshots)
        {
            if (_controlsSheet == null) return;

            var count = root.styleSheets.count;

            if (count > 0 && root.styleSheets[count - 1] == _controlsSheet) return;

            snapshots?.Add(new SheetSnapshot(root));
            root.styleSheets.Remove(_controlsSheet);
            root.styleSheets.Add(_controlsSheet);
        }

        private static void ReplaceSheets(VisualElement root, List<StyleSheet> sheets)
        {
            root.styleSheets.Clear();
            foreach (var sheet in sheets)
            {
                root.styleSheets.Add(sheet);
            }
        }

        // 保存完整顺序, 失败时精确恢复包括第三方样式在内的原引用.
        private sealed class SheetSnapshot
        {
            private readonly VisualElement _root;

            private readonly List<StyleSheet> _sheets = new();

            internal SheetSnapshot(VisualElement root)
            {
                _root = root;
                for (var i = 0; i < root.styleSheets.count; i++)
                {
                    _sheets.Add(root.styleSheets[i]);
                }
            }

            internal void Restore()
            {
                ReplaceSheets(_root, _sheets);
            }
        }

        // 保留 inline 的值和关键字, 而不是把 resolved 值错误地永久写回元素.
        private readonly struct FontSnapshot
        {
            private readonly VisualElement _root;

            private readonly StyleFont _font;

            private readonly StyleFontDefinition _definition;

            internal FontSnapshot(VisualElement root)
            {
                _root = root;
                _font = root.style.unityFont;
                _definition = root.style.unityFontDefinition;
            }

            internal void Restore()
            {
                _root.style.unityFont = _font;
                _root.style.unityFontDefinition = _definition;
            }
        }
    }
}
