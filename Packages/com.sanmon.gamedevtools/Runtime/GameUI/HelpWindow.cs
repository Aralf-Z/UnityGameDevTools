using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 带树形导航的共用分页帮助窗口, 隔离底层交互并保留原区域焦点. </summary>
    internal sealed partial class HelpWindow : IDisposable
    {
        internal event Action<bool> e_onVisibilityChanged;

        internal bool IsOpen { get; private set; }

        internal bool BlocksInputThisFrame => IsOpen || _closedFrame == Time.frameCount;

        private readonly VisualElement _root;

        private readonly VisualElement _host;

        private readonly VisualElement _backdrop;

        private readonly VisualElement _dialog;

        private readonly VisualElement _viewport;

        private readonly Label _areaTitle;

        private readonly Label _featureTitle;

        private readonly Label _body;

        private readonly Pager _pager;

        private readonly VisualElement _pagerRoot;

        private readonly Button _btnClose;

        private readonly Button _btnBack;

        private readonly HelpNavigation _navigation;

        private readonly HelpPlacement _placement;

        private readonly List<Action> _unbind = new();

        private readonly Dictionary<VisualElement, bool> _background = new(); // 保留底层根节点原有的启用状态.

        private readonly List<HelpFeature> _features = new();

        private List<HelpPage> _pages = new();

        private FocusSnapshot _returnFocus;

        private int _pageIndex;

        private int _closedFrame = -1; // 关闭帮助的帧号, 防止同帧输入继续作用到底层设置.

        private int _focusVersion; // 避免排队的旧焦点恢复覆盖新弹窗.

        private bool _disposed; // 防止销毁后执行延迟回调.

        private HelpTopic _topic;

        private int _requestedFeature = -1;

        private int SelectedFeature => _pages.Count > 0 ? _pages[_pageIndex].FeatureIndex : 0;

        internal HelpWindow(VisualElement root, Func<HelpTopic> cheatTopic)
        {
            _root = root;
            _host = View.Require<VisualElement>(root, "helpWindowHost");
            _backdrop = View.Require<VisualElement>(_host, "helpBackdrop");
            _dialog = View.Require<VisualElement>(_host, "helpDialog");
            _viewport = View.Require<VisualElement>(_host, "helpBodyViewport");
            _areaTitle = View.Require<Label>(_host, "helpAreaTitle");
            _featureTitle = View.Require<Label>(_host, "helpFeatureTitle");
            _body = View.Require<Label>(_host, "helpBody");
            _pagerRoot = View.Require<VisualElement>(_host, "helpPager");
            _pager = new Pager(_pagerRoot, ChangePage, submitWithEnter: false);
            _btnClose = View.Require<Button>(_host, "closeHelp");
            _btnBack = View.Require<Button>(_host, "helpBack");
            _navigation = new HelpNavigation(View.Require<ScrollView>(_host, "helpNavigation"), NavigateTopic);
            _placement = new HelpPlacement(_backdrop, _dialog, View.Require<VisualElement>(_host, "helpHeader"));
            _body.enableRichText = true;
            _body.parseEscapeSequences = false;
            _body.selection.isSelectable = true;
            _btnClose.clicked += CloseFromButton;
            _btnBack.clicked += GoBack;
            InitializeLinks();
            _viewport.RegisterCallback<GeometryChangedEvent>(Geometry);
            _backdrop.RegisterCallback<PointerDownEvent>(Outside, TrickleDown.TrickleDown);
            _root.RegisterCallback<FocusInEvent>(FocusIn, TrickleDown.TrickleDown);
            Bind("helpWindow", () => HelpTopic.Window);
            Bind("helpConsole", () => HelpTopic.Console);
            Bind("helpStack", () => HelpTopic.Stack);
            Bind("helpCheatCommands", () => HelpTopic.CheatCommands);
            Bind("helpCheatDetails", cheatTopic);
            Bind("helpMacroLibrary", () => HelpTopic.MacroLibrary);
            Bind("helpMacroEditor", () => HelpTopic.MacroEditor);
            Bind("helpMacroSyntax", () => HelpTopic.MacroSyntax);
            Bind("helpConsoleSettings", () => HelpTopic.ConsoleSettings);
            Bind("helpInterfaceSettings", () => HelpTopic.InterfaceSettings);
            Bind("helpToolSettings", () => HelpTopic.ToolSettings);
            Bind("helpCheatSettings", () => HelpTopic.CheatSettings);
            Bind("helpFloatingOptions", () => HelpTopic.FloatingSettings);
            Bind("helpFloatingSettings", () => HelpTopic.FloatingSettings);
        }

        /// <summary> 生命周期关闭时不恢复已隐藏页面的焦点. </summary>
        internal void Close(bool restoreFocus = false)
        {
            if (!IsOpen) return;

            IsOpen = false;
            _closedFrame = Time.frameCount;
            var version = ++_focusVersion;
            var focus = _returnFocus;

            _returnFocus = null;
            _host.AddToClassList("is-hidden");
            _placement.Cancel();
            CancelPagination();
            foreach (var pair in _background)
            {
                pair.Key.SetEnabled(pair.Value);
            }

            _background.Clear();
            e_onVisibilityChanged?.Invoke(false);
            if (restoreFocus && focus != null)
            {
                _root.schedule.Execute(() =>
                {
                    if (!_disposed && !IsOpen && _focusVersion == version)
                    {
                        focus.Restore();
                    }
                });
            }
        }

        /// <summary> 刷新语言并保留当前条目和条目内页码. </summary>
        internal void RefreshLanguage()
        {
            _navigation.RefreshLanguage();
            if (!IsOpen) return;

            var position = CurrentPosition();

            CancelPagination();
            ShowPosition(position);
        }

        public void Dispose()
        {
            _disposed = true;
            Close();
            foreach (var unbind in _unbind)
            {
                unbind();
            }

            _unbind.Clear();
            _btnClose.clicked -= CloseFromButton;
            _btnBack.clicked -= GoBack;
            _pager.Dispose();
            _navigation.Dispose();
            _placement.Dispose();
            _viewport.UnregisterCallback<GeometryChangedEvent>(Geometry);
            _backdrop.UnregisterCallback<PointerDownEvent>(Outside, TrickleDown.TrickleDown);
            _root.UnregisterCallback<FocusInEvent>(FocusIn, TrickleDown.TrickleDown);
            e_onVisibilityChanged = null;
        }

        // 在按钮取得焦点之前保存输入框的光标, 点击后再读取动态主题.
        private void Bind(string name, Func<HelpTopic> topic)
        {
            var button = View.Require<Button>(_root, name);
            FocusSnapshot focus = null;
            EventCallback<PointerDownEvent> down = evt =>
            {
                if (evt.button == 0)
                {
                    focus = new FocusSnapshot(_root);
                }
            };
            EventCallback<PointerCancelEvent> cancel = evt => focus = null;
            Action click = () =>
            {
                Open(topic(), focus ?? new FocusSnapshot(_root));
                focus = null;
            };

            button.RegisterCallback(down, TrickleDown.TrickleDown);
            button.RegisterCallback(cancel);
            button.clicked += click;
            _unbind.Add(() =>
            {
                button.UnregisterCallback(down, TrickleDown.TrickleDown);
                button.UnregisterCallback(cancel);
                button.clicked -= click;
            });
        }

        private void Open(HelpTopic topic, FocusSnapshot focus)
        {
            if (_disposed) return;

            if (!IsOpen)
            {
                _returnFocus = focus;
                _focusVersion++;
                IsOpen = true;
                foreach (var child in _host.parent.Children())
                {
                    if (child == _host)
                    {
                        continue;
                    }

                    _background[child] = child.enabledSelf;
                    child.SetEnabled(false);
                }

                e_onVisibilityChanged?.Invoke(true);
            }

            _host.RemoveFromClassList("is-hidden");
            _host.BringToFront();
            _placement.Reset();
            ClearHistory();
            CancelPagination();
            _pages = new List<HelpPage>();
            SelectTopic(topic, 0);
            _btnClose.Focus();
        }

        private void SelectTopic(HelpTopic topic, int featureIndex)
        {
            if (_topic != topic || _pagination != null)
            {
                CancelPagination();
            }

            _topic = topic;
            _requestedFeature = featureIndex;
            _navigation.Select(topic, featureIndex);
            if (!_pageKey.HasValue || _pages.Count == 0)
            {
                var section = HelpContents.Get(topic);

                _pages = new List<HelpPage>();
                _pageIndex = 0;
                _areaTitle.text = HelpContents.GetPath(topic);
                _areaTitle.tooltip = _areaTitle.text;
                _featureTitle.text = section.Features.Count > 0 ? section.Features[featureIndex].Title : section.Title;
                _body.text = string.Empty;
                SetLoading(true);
            }
        }

        private void ShowPage()
        {
            if (_pages.Count == 0)
            {
                _body.text = HelpLinks.Escape(Localization.Get("ui.HelpWindow.ShowPage"));
                return;
            }

            var page = _pages[_pageIndex];
            var title = _features[page.FeatureIndex].Title;

            _featureTitle.text = page.PartCount > 1
                ? $"{title} {page.PartIndex}"
                : title;
            ShowBody(page);
            _body.selection.cursorIndex = 0;
            _body.selection.selectIndex = 0;
            _pager.SetPage(_pageIndex, _pages.Count);
            _navigation.Select(_topic, page.FeatureIndex);
            if (!(_root.panel?.focusController.focusedElement is VisualElement focus) || !focus.enabledInHierarchy)
            {
                _dialog.Focus();
            }
        }

        private void ChangePage(int page)
        {
            if (!IsOpen || _pagerRoot.ClassListContains("help-pager-loading") || page < 0 || page >= _pages.Count) return;

            _pageIndex = page;
            ShowPage();
        }

        private void CloseFromButton() => Close(true);

        private void Geometry(GeometryChangedEvent evt)
        {
            if (evt.oldRect.size != evt.newRect.size)
            {
                _layoutFrame = Time.frameCount + 1;
            }
        }

        private void Outside(PointerDownEvent evt)
        {
            if (!IsOpen || evt.target != _backdrop || evt.button != 0) return;

            Close(true);
            evt.StopImmediatePropagation();
        }

        // 底层的延迟聚焦也不能抢占帮助窗口的键盘输入.
        private void FocusIn(FocusInEvent evt)
        {
            if (!IsOpen || evt.target is VisualElement element && _host.Contains(element)) return;

            _root.schedule.Execute(() =>
            {
                if (IsOpen && !_disposed)
                {
                    _btnClose.Focus();
                }
            });
        }

        private sealed class FocusSnapshot
        {
            private readonly VisualElement _focus;

            private readonly TextField _field;

            private readonly int _cursor;

            private readonly int _selection;

            private readonly Vector2 _scroll;

            internal FocusSnapshot(VisualElement root)
            {
                _focus = root.panel?.focusController.focusedElement as VisualElement;
                for (var element = _focus; element != null; element = element.parent)
                {
                    if (element is TextField field)
                    {
                        _field = field;
                        break;
                    }
                }

                if (_field == null) return;

                _cursor = _field.cursorIndex;
                _selection = _field.selectIndex;
                _scroll = _field.Q<ScrollView>()?.scrollOffset ?? Vector2.zero;
            }

            /// <summary> 恢复原光标和选区, 避免原生首次聚焦全选改变编辑状态. </summary>
            internal void Restore()
            {
                if (_focus?.panel == null || !_focus.enabledInHierarchy || _focus.resolvedStyle.display == DisplayStyle.None) return;

                if (_field == null)
                {
                    _focus.Focus();
                    return;
                }

                _field.Focus();
                _field.SelectRange(_cursor, _selection);
                var scroll = _field.Q<ScrollView>();

                if (scroll != null)
                {
                    scroll.scrollOffset = _scroll;
                }
            }
        }
    }
}
