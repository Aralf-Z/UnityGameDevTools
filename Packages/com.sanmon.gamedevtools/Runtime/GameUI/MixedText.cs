using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    internal enum MixedTextMode
    {
        Auto = 0,
        Inline = 1,
        Control = 2
    }

    /// <summary> 将业务图标标记转换为原生 Sprite 富文本, 排版和省略均由 TextCore 完成. </summary>
    internal static partial class MixedText
    {
        internal const float CONTROL_ICON_SIZE = 24f;

        private const string CONTROL_CLASS = "icon-control";

        private const string INDICATOR_CLASS = "icon-indicator";

        private const int GLYPH_BATCH_SIZE = 4;

        private static readonly Regex _markup = new("<[^>]*>", RegexOptions.Compiled);

        private static readonly Regex _nativeTokens = new("(?<literal>(?i:</?noparse>))|<icon=(?<key>[A-Za-z0-9_-]+)>", RegexOptions.Compiled);

        private static readonly ConditionalWeakTable<TextElement, Binding> _bindings = new();

        private static readonly List<WeakReference<Binding>> _live = new();

        internal static void SetText(TextElement element, string source, MixedTextMode mode = MixedTextMode.Auto)
        {
            source ??= string.Empty;
            if (!Icons.tokens.IsMatch(source))
            {
                Unbind(element);
                element.text = source;
                return;
            }

            if (!_bindings.TryGetValue(element, out var binding))
            {
                binding = new Binding(element);
                _bindings.Add(element, binding);
                _live.Add(new WeakReference<Binding>(binding));
            }

            binding.SetText(source, mode);
        }

        internal static string GetText(TextElement element)
        {
            if (_bindings.TryGetValue(element, out var binding) && element.text == binding.Rendered) return binding.Source;

            return element.text ?? string.Empty;
        }

        internal static void SetFoldoutText(Foldout foldout, string source)
        {
            foldout.text = Icons.PlainText(source);
            var label = foldout.Q<TextElement>(className: "unity-toggle__text");

            if (label != null)
            {
                SetText(label, source, MixedTextMode.Inline);
            }
        }

        internal static Vector2 Measure(TextElement element, string text, float width, bool wrap)
        {
            var richText = element.enableRichText;
            var control = false;
            if (_bindings.TryGetValue(element, out var binding))
            {
                richText = binding.RichText;
                control = binding.IsControl;
            }

            var icons = Icons.tokens.IsMatch(text ?? string.Empty);
            var native = icons
                ? Format(text, richText, control)
                : text ?? string.Empty;
            var widthMode = wrap
                ? VisualElement.MeasureMode.Exactly
                : VisualElement.MeasureMode.Undefined;
            var original = element.enableRichText;
            element.enableRichText = richText || icons;
            try
            {
                return element.MeasureTextSize(native, wrap ? width : 0, widthMode, 0, VisualElement.MeasureMode.Undefined);
            }
            finally
            {
                element.enableRichText = original;
            }
        }

        /// <summary> 帮助正文保留代码字面量, 只有业务图标标记参与原生排版. </summary>
        internal static string Escape(string source) => Format(source ?? string.Empty, false, false);

        internal static void RefreshAll() => Visit(binding => binding.Refresh());

        internal static void Release(VisualElement root)
        {
            if (root == null) return;

            Visit(binding =>
            {
                if (binding.Element == root || root.Contains(binding.Element))
                {
                    Unbind(binding.Element);
                }
            });
        }

        internal static void Reset()
        {
            Visit(binding => Unbind(binding.Element));
            _live.Clear();
        }

        /// <summary> 冷字形分批准备, 最终页高和显示共用原生富文本规则. </summary>
        internal static IEnumerable<int> MeasureHeightSteps(TextElement element, string nativeText, float width, HashSet<string> warmedGlyphs, Action<float> complete)
        {
            var visible = _markup.Replace(nativeText, string.Empty);
            var elements = StringInfo.GetTextElementEnumerator(visible);
            var batch = new StringBuilder();
            var count = 0;
            while (elements.MoveNext())
            {
                var glyph = elements.GetTextElement();
                if (string.IsNullOrWhiteSpace(glyph) || !warmedGlyphs.Add(glyph)) continue;

                batch.Append(glyph);
                count++;
                if (count < GLYPH_BATCH_SIZE) continue;

                element.MeasureTextSize(batch.ToString(), 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                batch.Clear();
                count = 0;
                yield return 0;
            }

            if (batch.Length > 0)
            {
                element.MeasureTextSize(batch.ToString(), 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
                yield return 0;
            }

            var size = element.MeasureTextSize(nativeText, width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
            complete(size.y);
            yield return 0;
        }

        private static string Format(string source, bool richText, bool control)
        {
            var result = new StringBuilder();
            var offset = 0;
            var literal = false;
            foreach (Match match in _nativeTokens.Matches(source))
            {
                AppendText(result, source.Substring(offset, match.Index - offset), richText);
                if (richText && match.Groups["literal"].Success)
                {
                    literal = match.Value[1] != '/';
                    result.Append(match.Value);
                }
                else if (literal)
                {
                    result.Append(match.Value);
                }
                else if (match.Groups["key"].Success)
                {
                    AppendIcon(result, match.Groups["key"].Value, control);
                }
                else
                {
                    AppendText(result, match.Value, richText);
                }

                offset = match.Index + match.Length;
            }

            AppendText(result, source.Substring(offset), richText);
            return result.ToString();
        }

        private static void AppendText(StringBuilder result, string text, bool richText)
        {
            var native = richText
                ? text
                : text.Replace("<", "<noparse><</noparse>");
            result.Append(native);
        }

        private static void AppendIcon(StringBuilder result, string key, bool control)
        {
            if (!NativeSprites.Contains(key))
            {
                result.Append(key);
                return;
            }

            if (control) result.Append("<size=24>");

            result.Append("<sprite name=\"").Append(key).Append("\" tint=0>");
            if (control) result.Append("</size>");
        }

        private static bool IsSingleIcon(string source)
        {
            var text = source.Trim();
            var match = Icons.tokens.Match(text);
            return match.Success && match.Index == 0 && match.Length == text.Length;
        }

        private static VisualElement FindControl(TextElement element)
        {
            if (element is Button) return element;

            for (var parent = element.parent; parent != null; parent = parent.parent)
            {
                if (parent is TextField) return null;

                if (parent is Toggle) return parent;
            }

            return null;
        }

        private static void Unbind(TextElement element)
        {
            if (!_bindings.TryGetValue(element, out var binding)) return;

            _bindings.Remove(element);
            binding.Dispose();
        }

        private static void Visit(Action<Binding> action)
        {
            for (var index = _live.Count - 1; index >= 0; index--)
            {
                if (!_live[index].TryGetTarget(out var binding) || binding.IsDisposed)
                {
                    _live.RemoveAt(index);
                    continue;
                }

                action(binding);
            }
        }
    }
}
