using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 使用原生文本省略, 仅缓存换行卡片的对齐测量结果. </summary>
    internal sealed class TextDisplay : IDisposable
    {
        private static void RemoveClasses(TextElement element)
        {
            element.RemoveFromClassList("native-ellipsis");
            element.RemoveFromClassList("native-wrap");
            element.RemoveFromClassList("text-multiline");
        }

        // 测量只决定对齐方式, 完整文本始终由原生控件保留并省略.
        private static void UpdateAlignment(Entry entry)
        {
            var element = entry.element;
            var width = element.contentRect.width;

            if (element.panel == null || width <= 0 || float.IsNaN(width) || float.IsInfinity(width) || element.resolvedStyle.display == DisplayStyle.None) return;

            var text = MixedText.GetText(element);
            var fontKey = FontMetrics.GetKey(element);

            if (entry.width == width && entry.fontKey == fontKey && entry.measuredText == text) return;

            var singleLine = MixedText.Measure(element, text, width, false);

            if (float.IsNaN(singleLine.x) || float.IsInfinity(singleLine.x)) return;

            entry.width = width;
            entry.fontKey = fontKey;
            entry.measuredText = text;
            var multiline = text.Contains('\n') || text.Contains('\r') || singleLine.x > width + .01f;

            element.EnableInClassList("text-multiline", multiline);
        }

        private readonly Dictionary<TextElement, Entry> _entries = new();

        internal void Track(TextElement element, bool wrap = false)
        {
            if (_entries.ContainsKey(element)) return;

            element.AddToClassList("native-ellipsis");
            element.EnableInClassList("native-wrap", wrap);
            element.displayTooltipWhenElided = false;
            _entries.Add(element, new Entry { element = element, wrap = wrap });
        }

        internal void SetWrapping(TextElement element, bool wrap)
        {
            var entry = _entries[element];

            if (entry.wrap == wrap) return;

            entry.wrap = wrap;
            entry.width = float.NaN;
            element.EnableInClassList("native-wrap", wrap);
            element.RemoveFromClassList("text-multiline");
        }

        internal void SetText(TextElement element, string source)
        {
            if (!_entries.ContainsKey(element))
            {
                throw new InvalidOperationException(Localization.Get("ui.TextDisplay.SetText"));
            }

            LocalizedBindings.UnbindText(element);
            MixedText.SetText(element, source ?? string.Empty);
        }

        internal void Clear(TextElement element) => SetText(element, string.Empty);

        internal void Untrack(TextElement element)
        {
            if (!_entries.Remove(element)) return;

            RemoveClasses(element);
        }

        internal void Tick()
        {
            foreach (var entry in _entries.Values)
            {
                if (!entry.wrap) continue;

                UpdateAlignment(entry);
            }
        }

        /// <summary> 页面释放后不保留文本控件引用. </summary>
        public void Dispose()
        {
            foreach (var entry in _entries.Values)
            {
                RemoveClasses(entry.element);
            }

            _entries.Clear();
        }

        private sealed class Entry
        {
            internal TextElement element;

            internal bool wrap;

            internal float width = float.NaN;

            internal int fontKey;

            internal string measuredText; // 仅用于对齐测量失效, 不作为展示原文写回.
        }
    }
}
