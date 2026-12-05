using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 缓存原文与展示结果, 仅在内容或几何变化后执行字体测量. </summary>
    internal sealed class TextDisplay : IDisposable
    {
        private readonly Dictionary<TextElement, Entry> _entries = new();

        /// <summary> 注册静态或虚拟化控件, 换行模式使用控件内容区宽高并按实际行数对齐. </summary>
        internal void Track(TextElement element, bool wrap = false)
        {
            if (_entries.ContainsKey(element)) return;

            var source = MixedText.GetText(element);
            var entry = new Entry
            { element = element, source = source, rendered = source, wrap = wrap };

            entry.geometry = evt => entry.dirty = true;
            element.RegisterCallback(entry.geometry);
            _entries.Add(element, entry);
        }

        /// <summary> 预设在纯文字与配图模式之间切换时重新按可用区域排版. </summary>
        internal void SetWrapping(TextElement element, bool wrap)
        {
            var entry = _entries[element];

            if (entry.wrap == wrap) return;

            entry.wrap = wrap;
            entry.dirty = true;
        }

        internal void SetText(TextElement element, string source)
        {
            LocalizedBindings.UnbindText(element);
            if (!_entries.TryGetValue(element, out var entry))
            {
                throw new InvalidOperationException(Localization.Get("ui.TextDisplay.SetText"));
            }

            source ??= string.Empty;
            if (entry.source == source && MixedText.GetText(element) == entry.rendered) return;

            entry.source = source;
            entry.dirty = true;
        }

        internal void Clear(TextElement element)
        {
            SetText(element, string.Empty);
            _entries[element].rendered = string.Empty;
            MixedText.SetText(element, string.Empty);
        }

        internal void Untrack(TextElement element)
        {
            if (!_entries.TryGetValue(element, out var entry)) return;

            element.UnregisterCallback(entry.geometry);
            element.RemoveFromClassList("text-multiline");

            _entries.Remove(element);
        }

        internal void Tick()
        {
            foreach (var entry in _entries.Values)
            {
                var element = entry.element;

                if (entry.languageVersion != Localization.Version)
                {
                    var key = LocalizedBindings.TextKey(element);

                    if (key != null)
                    {
                        entry.source = Localization.Get(key);
                    }

                    entry.languageVersion = Localization.Version;
                    entry.dirty = true;
                }

                if (MixedText.GetText(element) != entry.rendered)
                {
                    entry.source = MixedText.GetText(element);
                    entry.dirty = true;
                }

                var fontKey = FontMetrics.GetKey(element);

                if (entry.fontKey != fontKey)
                {
                    entry.fontKey = fontKey;
                    entry.dirty = true;
                }

                if (!entry.dirty || element.panel == null || element.contentRect.width <= 0 || float.IsNaN(element.contentRect.width) || float.IsInfinity(element.contentRect.width) || element.resolvedStyle.display == DisplayStyle.None)
                {
                    continue;
                }

                var height = entry.wrap
                    ? element.contentRect.height
                    : float.PositiveInfinity;
                var text = entry.wrap
                    ? entry.source
                    : entry.source.Replace('\r', ' ').Replace('\n', ' ');

                entry.rendered = TextEllipsis.Fit(text, element.contentRect.width, height, candidate => TextEllipsis.Measure(element, candidate, element.contentRect.width, entry.wrap), element.enableRichText);
                MixedText.SetText(element, entry.rendered);
                if (entry.wrap)
                {
                    var singleLine = TextEllipsis.Measure(element, entry.rendered, element.contentRect.width, false);
                    var multiline = entry.rendered.Contains('\n') || singleLine.x > element.contentRect.width + .01f;

                    element.EnableInClassList("text-multiline", multiline);
                }
                else
                {
                    element.RemoveFromClassList("text-multiline");
                }

                entry.dirty = false;
            }
        }

        /// <summary> 页面释放后不保留文本控件引用. </summary>
        public void Dispose()
        {
            foreach (var entry in _entries.Values)
            {
                entry.element.UnregisterCallback(entry.geometry);
                entry.element.RemoveFromClassList("text-multiline");
            }

            _entries.Clear();
        }

        private sealed class Entry
        {
            internal TextElement element;

            internal string source;

            internal string rendered;

            internal bool wrap;

            internal bool dirty = true;

            internal EventCallback<GeometryChangedEvent> geometry;

            internal int fontKey;

            /// <summary> 相同省略结果也不能保留旧语言的完整源文. </summary>
            internal int languageVersion = -1;
        }
    }
}
