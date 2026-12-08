using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 文案保留语义图标键, 显示层使用主题的原生 SpriteAsset. </summary>
    internal static class Icons
    {
        internal static readonly Regex tokens = new(@"<icon=([A-Za-z0-9_-]+)>", RegexOptions.Compiled);

        internal static string Token(string key)
        {
            if (string.IsNullOrEmpty(key) || !key.All(IsKeyCharacter)) return key;

            return "<icon=" + key + ">";
        }

        internal static string PlainText(string text)
        {
            return tokens.Replace(text ?? string.Empty, "$1");
        }

        internal static int[] TextBoundaries(string text)
        {
            var starts = StringInfo.ParseCombiningCharacters(text);
            var matches = tokens.Matches(text)
                .Cast<Match>()
                .ToArray();

            return starts.Where(start => !matches.Any(match => start > match.Index && start < match.Index + match.Length))
                .Concat(new[] { text.Length })
                .ToArray();
        }

        /// <summary> 原生菜单保留原交互, 只替换菜单标签的图文展示. </summary>
        internal static void EnableMenuIcons(VisualElement root)
        {
            var labels = root.Query<Label>()
                .ToList();

            foreach (var label in labels)
            {
                if (tokens.IsMatch(label.text ?? string.Empty))
                {
                    MixedText.SetText(label, label.text);
                }
            }
        }

        private static bool IsKeyCharacter(char character)
        {
            return character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z' || character >= '0' && character <= '9' || character == '_' || character == '-';
        }

        // 关闭 Domain Reload 时也不保留旧界面和上一次运行的缺失结果.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ReleaseCache()
        {
            MixedText.Reset();
            NativeSprites.Use(null);
        }
    }
}
