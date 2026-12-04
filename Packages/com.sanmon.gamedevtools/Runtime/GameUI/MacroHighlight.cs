using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 原生输入负责编辑, 显式 ScrollView 负责唯一有效滚动范围. </summary>
    internal sealed class MacroHighlight : IDisposable
    {
        // 仅移动保持光标可见所需距离.
        private static float RevealAxis(float offset, float start, float length, float viewport)
        {
            if (start < offset) return start;

            return start + length > offset + viewport ? start + length - viewport : offset;
        }

        private static bool Valid(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static string GetLineColor(string keyword, bool error)
        {
            if (error) return MacroSyntaxColors.ERROR;

            if (keyword == "WaitFor") return Config.MacroWaitForColor;

            if (keyword == "Repeat" || keyword == "EndRepeat") return Config.MacroRepeatColor;

            return MacroSyntaxColors.TEXT;
        }

        private readonly TextField _body;

        private readonly TextElement _text; // 仅依赖原生文字节点, 不要求内部 ScrollView 存在.

        private readonly Label _overlay;

        private readonly Label _numbers; // 固定在横向滚动范围之外.

        private readonly ScrollView _scroll;

        private readonly ScrollView _inner; // 可选原生容器, 内容完整撑开后没有有效滚动范围.

        private readonly VisualElement _numberViewport;

        private readonly StyleLength[] _originalSize;

        private readonly PickingMode _originalPicking;

        private readonly bool _originalRichText;

        private readonly bool _originalFocus;

        private readonly bool _originalMouseUp;

        private readonly ScrollerVisibility _innerVertical;

        private readonly ScrollerVisibility _innerHorizontal;

        private readonly HashSet<int> _errors = new();

        private string _source;

        private bool _dirty = true;

        private bool _composing;

        private string _composition;

        private bool _editing;

        private bool _resize = true;

        private bool _caretPending;

        private int _layoutFrame; // 避免使用尚未排版的新尺寸.

        private int _cursor = -1;

        private int _selection = -1; // 拖选同样保留原生选择.

        private int _appearance = -1;

        private float _fontSize;

        private float _lineHeight = 20;

        private bool _disposed; // 防止重复清理.

        internal MacroHighlight(TextField body, Label numbers, ScrollView scroll)
        {
            _body = body;
            _numbers = numbers;
            _scroll = scroll ?? throw new ArgumentNullException(nameof(scroll));
            var input = body.Q<VisualElement>(className: TextField.inputUssClassName);

            _text = input?.Q<TextElement>() ?? throw new InvalidOperationException(Localization.Get("ui.MacroHighlight.labels.2"));
            _inner = input.Q<ScrollView>();
            _numberViewport = numbers.parent;
            _originalSize = new[]
            { body.style.width, body.style.height, _text.style.minWidth, _text.style.minHeight };
            _originalPicking = _text.pickingMode;
            _originalRichText = _text.enableRichText;
            _originalFocus = body.selectAllOnFocus;
            _originalMouseUp = body.selectAllOnMouseUp;
            _innerVertical = _inner?.verticalScrollerVisibility ?? ScrollerVisibility.Hidden;
            _innerHorizontal = _inner?.horizontalScrollerVisibility ?? ScrollerVisibility.Hidden;
            _overlay = new Label
            { name = "macroHighlight", pickingMode = PickingMode.Ignore, enableRichText = true, focusable = false };
            try
            {
                _numbers.enableRichText = true;
                _scroll.mode = ScrollViewMode.VerticalAndHorizontal;
                _scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
                if (_inner != null)
                {
                    _inner.AddToClassList("macro-inner-scroll");
                    _inner.verticalScrollerVisibility = ScrollerVisibility.Hidden;
                    _inner.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
                }

                body.selectAllOnFocus = false;
                body.selectAllOnMouseUp = false;
                _text.pickingMode = PickingMode.Position;
                _text.enableRichText = false;
                _text.AddToClassList("macro-native-text");
                _overlay.AddToClassList("macro-highlight");
                _text.Add(_overlay);
                _text.RegisterCallback<GeometryChangedEvent>(OnGeometry);
                _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(OnViewportGeometry);
                _scroll.verticalScroller.valueChanged += OnScroll;
                Config.e_onChanged += Changed;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void SetDiagnostics(IEnumerable<MacroDiagnostic> errors)
        {
            _errors.Clear();
            foreach (var error in errors)
            {
                if (error.Line > 0)
                {
                    _errors.Add(error.Line);
                }
            }

            _dirty = true;
        }

        /// <summary> 保留原生光标和输入法, 测量仅在正文或外观变化时进行. </summary>
        internal void Tick()
        {
            var focused = _body.panel?.focusController.focusedElement as VisualElement;
            var editing = focused != null && (_body == focused || _body.Contains(focused));

            if (editing && !_editing)
            {
                _caretPending = true;
            }

            _editing = editing;
            var composition = editing
                ? Input.compositionString
                : string.Empty;

            if (_composition != composition)
            {
                _composition = composition;
                _resize = true;
                if (editing)
                {
                    _caretPending = true;
                }
            }

            var composing = !string.IsNullOrEmpty(composition);

            if (_composing != composing)
            {
                _composing = composing;
                _text.EnableInClassList("macro-composing", composing);
                _overlay.EnableInClassList("is-hidden", composing);
                _resize = true;
            }

            if (_source != _body.value)
            {
                _source = _body.value;
                _dirty = _resize = true;
                if (editing)
                {
                    _caretPending = true;
                }
                else
                {
                    _scroll.scrollOffset = Vector2.zero;
                }
            }

            if (_appearance != Factory.AppearanceVersion || _fontSize != _text.resolvedStyle.fontSize)
            {
                _appearance = Factory.AppearanceVersion;
                _fontSize = _text.resolvedStyle.fontSize;
                _resize = true;
            }

            if (_dirty)
            {
                ColorLines();
            }

            if (_resize)
            {
                if (editing)
                {
                    _caretPending = true;
                }

                Resize();
            }

            if (_inner != null && _inner.scrollOffset != Vector2.zero)
            {
                _inner.scrollOffset = Vector2.zero;
            }

            var selection = _text.selection;

            if (_cursor != selection.cursorIndex || _selection != selection.selectIndex)
            {
                _cursor = selection.cursorIndex;
                _selection = selection.selectIndex;
                if (editing)
                {
                    _caretPending = true;
                }
            }

            if (editing && _caretPending && Time.frameCount > _layoutFrame)
            {
                RevealCaret();
            }

            Align();
            SyncGutter();
        }

        /// <summary> 清理事件和覆盖, 重试不会重复注册高亮或输入监听. </summary>
        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            Config.e_onChanged -= Changed;
            _text.UnregisterCallback<GeometryChangedEvent>(OnGeometry);
            _scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(OnViewportGeometry);
            _scroll.verticalScroller.valueChanged -= OnScroll;
            _overlay.RemoveFromHierarchy();
            _body.selectAllOnFocus = _originalFocus;
            _body.selectAllOnMouseUp = _originalMouseUp;
            _body.style.width = _originalSize[0];
            _body.style.height = _originalSize[1];
            _text.style.minWidth = _originalSize[2];
            _text.style.minHeight = _originalSize[3];
            _text.pickingMode = _originalPicking;
            _text.enableRichText = _originalRichText;
            _text.RemoveFromClassList("macro-native-text");
            _text.RemoveFromClassList("macro-composing");
            if (_inner == null) return;

            _inner.RemoveFromClassList("macro-inner-scroll");
            _inner.verticalScrollerVisibility = _innerVertical;
            _inner.horizontalScrollerVisibility = _innerHorizontal;
        }

        // 使用原生字体测量, 尾部哨兵保留空正文和最后一次换行的行高.
        private void Resize()
        {
            var viewport = _scroll.contentViewport.contentRect.size;

            if (!Valid(viewport.x) || !Valid(viewport.y) || viewport.x <= 0 || viewport.y <= 0) return;

            var measured = _text.MeasureTextSize((_body.value ?? string.Empty) + (_composing ? Input.compositionString : string.Empty) + "\u200b", 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            var single = _text.MeasureTextSize("M", 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            var two = _text.MeasureTextSize("M\nM", 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);

            if (!Valid(measured.x) || !Valid(measured.y) || single.y <= 0) return;

            _lineHeight = Mathf.Max(single.y, two.y - single.y);
            var input = _body.Q<VisualElement>(className: TextField.inputUssClassName).resolvedStyle;
            var horizontal = input.paddingLeft + input.paddingRight + input.borderLeftWidth + input.borderRightWidth + 8;
            var vertical = input.paddingTop + input.paddingBottom + input.borderTopWidth + input.borderBottomWidth + 8;
            var width = Mathf.Max(viewport.x, Mathf.Ceil(measured.x + horizontal));
            var height = Mathf.Max(viewport.y, Mathf.Ceil(measured.y + vertical));

            _body.style.width = width;
            _body.style.height = height;
            _text.style.minWidth = Mathf.Max(1, width - horizontal + 8);
            _text.style.minHeight = Mathf.Max(1, height - vertical + 8);
            _layoutFrame = Time.frameCount;
            _resize = false;
        }

        private void RevealCaret()
        {
            var cursor = _text.selection.cursorPosition;
            var point = _scroll.contentContainer.WorldToLocal(_text.LocalToWorld(cursor));
            var size = _scroll.contentViewport.contentRect.size;

            if (!Valid(point.x) || !Valid(point.y)) return;

            var offset = _scroll.scrollOffset;

            offset.x = RevealAxis(offset.x, point.x, 8, size.x);
            offset.y = RevealAxis(offset.y, point.y, _lineHeight, size.y);
            offset.x = Mathf.Clamp(offset.x, 0, Mathf.Max(0, _scroll.horizontalScroller.highValue));
            offset.y = Mathf.Clamp(offset.y, 0, Mathf.Max(0, _scroll.verticalScroller.highValue));
            if ((_scroll.scrollOffset - offset).sqrMagnitude > .01f)
            {
                _scroll.scrollOffset = offset;
            }

            _caretPending = false;
        }

        private void Align()
        {
            var rect = _text.contentRect;

            _overlay.style.left = rect.x;
            _overlay.style.top = rect.y;
            _overlay.style.width = rect.width;
            _overlay.style.height = rect.height;
        }

        private void SyncGutter()
        {
            if (_scroll.panel == null || _numberViewport.parent == null) return;

            var viewport = _scroll.contentViewport;
            var origin = _numberViewport.parent.WorldToLocal(viewport.LocalToWorld(viewport.contentRect.position));
            var text = _numberViewport.parent.WorldToLocal(_text.LocalToWorld(_text.contentRect.position));

            _numberViewport.style.top = origin.y;
            _numberViewport.style.height = viewport.contentRect.height;
            _numbers.style.top = text.y - origin.y;
            _numbers.style.translate = new Translate(0, 0, 0);
        }

        private void OnGeometry(GeometryChangedEvent evt)
        {
            Align();
            SyncGutter();
        }

        private void OnViewportGeometry(GeometryChangedEvent evt)
        {
            _resize = true;
        }

        private void OnScroll(float value) => SyncGutter();

        private void Changed() => _dirty = true;

        // 色标只写入不可拾取的显示层, 字符串和剪贴板仍由原生纯文本输入层保留.
        private void ColorLines()
        {
            var body = new StringBuilder();
            var numbers = new StringBuilder();
            var lines = (_source ?? string.Empty).Replace("\r\n", "\n")
                .Split('\n');

            for (var index = 0; index < Math.Max(Config.DEFAULT_MACRO_BODY_LINES, lines.Length); index++)
            {
                if (index > 0)
                {
                    body.Append('\n');
                    numbers.Append('\n');
                }

                var error = _errors.Contains(index + 1);
                var line = index < lines.Length
                    ? lines[index]
                    : string.Empty;
                var keyword = MacroText.Keyword(line);
                var color = GetLineColor(keyword, error);

                body.Append("<color=")
                    .Append(color)
                    .Append('>')
                    .Append(line.Replace("<", "<noparse><</noparse>"))
                    .Append("</color>");
                if (error)
                {
                    numbers.Append("<color=")
                        .Append(MacroSyntaxColors.ERROR)
                        .Append('>');
                }

                numbers.Append(error ? "! " : string.Empty)
                    .Append(index + 1);
                if (error)
                {
                    numbers.Append("</color>");
                }
            }

            _overlay.text = body.ToString();
            _numbers.text = numbers.ToString();
            _dirty = false;
        }
    }
}
