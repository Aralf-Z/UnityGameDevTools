using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Sanmon.GameDevTools.Editor
{
    /// <summary> 原位更新旧 UI 资源命名, 保留 GUID、自定义样式与目录配置. </summary>
    internal static class ResourceNames
    {
        private static readonly Dictionary<string, string> _names = new(StringComparer.Ordinal)
        {
            ["ToolkitCommandButton"] = "CommandButton",
            ["ToolkitCommandCategory"] = "CommandCategory",
            ["ToolkitCommandDetails"] = "CommandDetails",
            ["ToolkitCommandParameter"] = "CommandParameter",
            ["ToolkitControls"] = "Controls",
            ["ToolkitFloatingLog"] = "FloatingLog",
            ["ToolkitFloatingMonitorSettings"] = "FloatingMonitorSettings",
            ["ToolkitFloatingSettings"] = "FloatingSettings",
            ["ToolkitHeaderPattern"] = "HeaderPattern",
            ["ToolkitHelpWindow"] = "HelpWindow",
            ["ToolkitListItem"] = "ListItem",
            ["ToolkitMacroButton"] = "MacroButton",
            ["ToolkitMacroGrid"] = "MacroGrid",
            ["ToolkitOpacity"] = "Opacity",
            ["ToolkitPinnedDragPreview"] = "PinnedDragPreview",
            ["ToolkitPresetButton"] = "PresetButton",
            ["ToolkitSearchHistoryPopup"] = "SearchHistoryPopup",
            ["ToolkitSearchHistoryWindow"] = "SearchHistoryWindow",
            ["ToolkitTexture"] = "TextureElement",
            ["ToolkitTextures"] = "Textures"
        };

        private static readonly Regex _legacyNames = new(@"\b(?:" + string.Join("|", _names.Keys.OrderByDescending(name => name.Length)) + @")\b", RegexOptions.Compiled);

        private static readonly UTF8Encoding _utf8 = new(false);

        /// <summary> 只迁移已存在的资源, 不从模板覆盖文件或修改用户的 Style 列表. </summary>
        internal static void Upgrade(string root)
        {
            if (!Directory.Exists(root)) return;

            var files = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Where(IsTextResource).ToArray();
            var moves = files.Select(path => (source: path, target: RenamedPath(path))).Where(entry => entry.source != entry.target).ToArray();
            foreach (var entry in moves)
            {
                if (File.Exists(entry.target) || File.Exists(entry.target + ".meta"))
                {
                    throw new IOException("Cannot rename UI resource because its destination already exists: " + entry.target);
                }
            }

            if (moves.Length == 0 && !files.Any(path => Rewrite(File.ReadAllText(path)) != File.ReadAllText(path))) return;

            AssetDatabase.StartAssetEditing();
            try
            {
                Rename(moves);
                RewriteFiles(Directory.GetFiles(root, "*", SearchOption.AllDirectories).Where(IsTextResource));
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
        }

        private static bool IsTextResource(string path)
        {
            var extension = Path.GetExtension(path);
            return extension == ".uxml" || extension == ".uss" || extension == ".tss";
        }

        private static string RenamedPath(string path)
        {
            var name = Path.GetFileNameWithoutExtension(path);
            if (!_names.TryGetValue(name, out var replacement)) return path;

            return Path.Combine(Path.GetDirectoryName(path), replacement + Path.GetExtension(path));
        }

        private static void Rename(IEnumerable<(string source, string target)> moves)
        {
            foreach (var entry in moves)
            {
                File.Move(entry.source, entry.target);
                if (File.Exists(entry.source + ".meta")) File.Move(entry.source + ".meta", entry.target + ".meta");
            }
        }

        private static void RewriteFiles(IEnumerable<string> paths)
        {
            foreach (var path in paths)
            {
                var original = File.ReadAllText(path);
                var replacement = Rewrite(original);
                if (replacement != original) File.WriteAllText(path, replacement, _utf8);
            }
        }

        private static string Rewrite(string text)
        {
            text = text.Replace("GameConsole.UI", "Sanmon.GameDevTools.GameUI");
            text = _legacyNames.Replace(text, match => _names[match.Value]);
            text = text.Replace("toolkit-", string.Empty);
            text = text.Replace("toolkitLayers", "layers").Replace("toolkitDesktop", "desktop").Replace("toolkitWindow", "window").Replace("toolkitVersion", "version");
            return text;
        }
    }
}
