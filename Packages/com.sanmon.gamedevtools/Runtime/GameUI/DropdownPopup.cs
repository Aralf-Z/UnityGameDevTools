using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 风格选择与搜索历史共用的滚动弹层, 复用当前风格模板和悬停反馈. </summary>
    internal sealed class DropdownPopup : IDisposable
    {
        private const float ROW_HEIGHT = 30f; // 与历史按钮 USS 高度一致, 单位为面板单位.

        private const float BORDER_WIDTH = 1f;

        private const float EDGE_MARGIN = 4f;

        private const float ACTIONS_HEIGHT = 36f;

        internal bool IsOpen => _root != null;

        private readonly VisualElement _focusTarget;

        private readonly VisualElement _trigger;

        private readonly int _visibleCount;

        private readonly bool _alignToSearch; // 搜索历史从按钮左侧展开到搜索框指定位置.

        private readonly float _searchWidthRatio; // 搜索框参与弹层跨度的比例, 范围为 0-1.

        private Action<int> _select;

        private Func<int, bool> _isEnabled;

        private Action<int> _remove;

        private Action _clear;

        private readonly TemplateContainer _host;

        private readonly VisualElement _popup;

        private readonly ScrollView _scroll;

        private readonly VisualElement _actions;

        private readonly Button _btnClear;

        private readonly TextDisplay _text = new(); // 只省略展示文字, 选择回调保留完整历史词.

        private readonly IVisualElementScheduledItem _textUpdate; // 仅弹层打开时合并文字和字体的测量更新.

        private VisualElement _root;

        private int _count;

        private int _revision; // 旧行回调不能选中重开菜单中的新选项.

        private bool _disposed;

        internal DropdownPopup(VisualElement anchor, VisualElement focusTarget, int visibleCount, bool alignToSearch = false, float searchWidthRatio = 1f)
        {
            _focusTarget = focusTarget;
            _trigger = anchor;
            _visibleCount = Math.Max(1, visibleCount);
            _alignToSearch = alignToSearch;
            _searchWidthRatio = Mathf.Clamp01(searchWidthRatio);
            _host = Factory.InstantiateTemplate("SearchHistoryPopup");
            _host.AddToClassList("search-history-layer");
            _host.pickingMode = PickingMode.Position;
            _host.focusable = true;
            _popup = View.Require<VisualElement>(_host, "searchHistoryPopup");
            _scroll = View.Require<ScrollView>(_host, "searchHistoryScroll");
            _actions = View.Require<VisualElement>(_host, "historyPopupActions");
            _btnClear = View.Require<Button>(_host, "clearPopupHistory");
            _btnClear.clicked += Clear;
            _textUpdate = _host.schedule.Execute(_text.Tick)
                .Every(16);
            _textUpdate.Pause();
            _host.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _host.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _focusTarget.RegisterCallback<DetachFromPanelEvent>(OnDetached);
            _trigger.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            if (_focusTarget != _trigger)
            {
                _focusTarget.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }
        }

        /// <summary> 保留全部选项, 超出可见行数时通过原生滚动条和滚轮查看. </summary>
        internal void Show(IReadOnlyList<string> choices, Action<int> select, string emptyMessage = null, Action<int> remove = null, Action clear = null, Func<int, bool> isEnabled = null)
        {
            Close();
            if (_disposed || _trigger.panel == null) return;

            _select = select;
            _isEnabled = isEnabled;
            _remove = remove;
            _clear = clear;
            _actions.EnableInClassList("is-hidden", clear == null);
            BuildChoices(choices, emptyMessage);
            _root = View.GetOverlayRoot(_trigger);
            _root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _root.Add(_host);
            if (_trigger.ClassListContains("icon-button"))
            {
                _trigger.AddToClassList("selected");
            }
            Application.focusChanged += OnFocusChanged;
            UpdateBounds();
            _scroll.scrollOffset = Vector2.zero;
            _host.Focus();
            _textUpdate.Resume();
        }

        /// <summary> 删除或清空后原位刷新, 保留弹层和滚动位置. </summary>
        internal void Refresh(IReadOnlyList<string> choices, string emptyMessage)
        {
            if (!IsOpen) return;

            var offset = _scroll.scrollOffset;

            _host.Focus();
            BuildChoices(choices, emptyMessage);
            UpdateBounds();
            _scroll.scrollOffset = offset;
        }

        internal void Close(bool restoreFocus = false)
        {
            if (!IsOpen) return;

            _root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _root = null;
            _revision++;
            Application.focusChanged -= OnFocusChanged;
            _select = null;
            _isEnabled = null;
            _remove = null;
            _clear = null;
            _textUpdate.Pause();
            _text.Dispose();
            _host.RemoveFromHierarchy();
            if (_trigger.ClassListContains("icon-button"))
            {
                _trigger.RemoveFromClassList("selected");
            }
            _scroll.Clear();
            if (restoreFocus && _focusTarget.panel != null)
            {
                _focusTarget.Focus();
            }
        }

        public void Dispose()
        {
            Close();
            _disposed = true;
            _btnClear.clicked -= Clear;
            _host.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _host.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _focusTarget.UnregisterCallback<DetachFromPanelEvent>(OnDetached);
            _trigger.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            if (_focusTarget != _trigger)
            {
                _focusTarget.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            }
        }

        /// <summary> 按用途限制可见行数, 空间不足时上下选择可用空间并保留滚动. </summary>
        internal static Rect CalculateBounds(Rect viewport, Rect anchor, float preferredWidth, int count, int visibleCount, bool alignLeft, float actionsHeight = 0f)
        {
            var availableWidth = Mathf.Max(0, viewport.width - EDGE_MARGIN * 2);
            var width = Mathf.Min(availableWidth, Mathf.Max(0, preferredWidth));
            var desiredHeight = Math.Min(Math.Max(1, visibleCount), Math.Max(1, count)) * ROW_HEIGHT + BORDER_WIDTH * 2 + actionsHeight;
            var top = Mathf.Clamp(anchor.yMin, viewport.yMin + EDGE_MARGIN, Mathf.Max(viewport.yMin + EDGE_MARGIN, viewport.yMax - EDGE_MARGIN));
            var bottom = Mathf.Clamp(anchor.yMax, viewport.yMin + EDGE_MARGIN, Mathf.Max(viewport.yMin + EDGE_MARGIN, viewport.yMax - EDGE_MARGIN));
            var below = Mathf.Max(0, viewport.yMax - EDGE_MARGIN - bottom);
            var above = Mathf.Max(0, top - viewport.yMin - EDGE_MARGIN);
            var openBelow = desiredHeight <= below || below >= above;
            var height = Mathf.Min(desiredHeight, openBelow ? below : above);
            var minX = viewport.xMin + EDGE_MARGIN;
            var maxX = Mathf.Max(minX, viewport.xMax - EDGE_MARGIN);
            var x = alignLeft
                ? Mathf.Clamp(anchor.xMin, minX, maxX)
                : Mathf.Clamp(anchor.xMax - width, minX, Mathf.Max(minX, maxX - width));

            if (alignLeft)
            {
                width = Mathf.Min(width, Mathf.Max(0, maxX - x));
            }

            return new Rect(x, openBelow ? bottom : top - height, width, height);
        }

        // 弹层自身的明确边界决定滚动视口, 不依赖内部菜单或内容的自然高度.
        private void UpdateBounds()
        {
            if (!IsOpen) return;

            var anchor = _root.WorldToLocal(_trigger.worldBound);
            var preferredWidth = anchor.width;

            if (_alignToSearch)
            {
                var field = _root.WorldToLocal(_focusTarget.worldBound);

                preferredWidth = field.xMin + field.width * _searchWidthRatio - anchor.xMin;
            }

            var actionsHeight = _clear == null ? 0f : ACTIONS_HEIGHT;
            var bounds = CalculateBounds(_root.contentRect, anchor, preferredWidth, _count, _visibleCount, _alignToSearch, actionsHeight);

            _popup.style.left = bounds.x;
            _popup.style.top = bounds.y;
            _popup.style.width = bounds.width;
            _popup.style.height = bounds.height;
        }

        private void BuildChoices(IReadOnlyList<string> choices, string emptyMessage)
        {
            _count = choices.Count;
            _revision++;
            _text.Dispose();
            _scroll.Clear();
            _btnClear.SetEnabled(_count > 0);
            if (_count == 0)
            {
                var empty = new Label(emptyMessage ?? Localization.Get("ui.DropdownPopup.Show"));

                empty.AddToClassList("search-history-empty");
                _text.Track(empty);
                _scroll.Add(empty);
            }

            for (var index = 0; index < _count; index++)
            {
                AddChoice(choices[index], index, _revision);
            }

            _scroll.verticalScrollerVisibility = _count > _visibleCount
                ? ScrollerVisibility.AlwaysVisible
                : ScrollerVisibility.Auto;
        }

        private void AddChoice(string text, int index, int revision)
        {
            var btnChoice = new Button(() => Select(index, revision))
            { text = text, enableRichText = false, parseEscapeSequences = false };

            btnChoice.AddToClassList("search-history-entry");
            btnChoice.SetEnabled(_isEnabled?.Invoke(index) != false);
            _text.Track(btnChoice);
            btnChoice.RegisterCallback<PointerEnterEvent>(evt => btnChoice.AddToClassList("search-history-hovered"));
            btnChoice.RegisterCallback<PointerLeaveEvent>(evt => btnChoice.RemoveFromClassList("search-history-hovered"));
            if (_remove == null)
            {
                _scroll.Add(btnChoice);
                return;
            }

            var row = new VisualElement();
            var btnDelete = new Button(() => Remove(index, revision));

            row.AddToClassList("history-dropdown-row");
            btnDelete.AddToClassList("history-entry-delete");
            btnDelete.AddToClassList("icon-button");
            btnDelete.tooltip = Localization.Get("history.delete");
            MixedText.SetText(btnDelete, Localization.Get("icon.close"), MixedTextMode.Control);
            row.Add(btnChoice);
            row.Add(btnDelete);
            _scroll.Add(row);
            TextOpacity.Track(row);
        }

        private void Remove(int index, int revision)
        {
            if (!IsOpen || revision != _revision) return;

            _remove?.Invoke(index);
        }

        private void Clear()
        {
            if (!IsOpen || !_btnClear.enabledInHierarchy) return;

            _clear?.Invoke();
        }

        private void Select(int index, int revision)
        {
            if (!IsOpen || revision != _revision || _isEnabled?.Invoke(index) == false) return;

            var select = _select;

            Close();
            select?.Invoke(index);
            if (_focusTarget.panel != null)
            {
                _focusTarget.Focus();
            }
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (_popup.worldBound.Contains(evt.position)) return;

            Close(true);
            evt.StopImmediatePropagation();
            evt.PreventDefault();
        }

        // Esc 仅关闭当前弹层, 不继续传给下层窗口.
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.Escape) return;

            Close(true);
            evt.StopImmediatePropagation();
            evt.PreventDefault();
        }

        private void OnGeometryChanged(GeometryChangedEvent evt) => UpdateBounds();

        private void OnFocusChanged(bool focused)
        {
            if (!focused)
            {
                Close();
            }
        }

        private void OnDetached(DetachFromPanelEvent evt) => Close();
    }
}
