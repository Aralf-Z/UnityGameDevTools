using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using RedSaw.CommandLineInterface;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 用 UI Toolkit 实现现有命令控制台的显示接口. </summary>
    public sealed class ConsoleRenderer : IConsoleRenderer, IStructuredConsoleRenderer, IDisposable
    {
        public IReadOnlyList<string> LatestLines => _buffer.Store.LatestLines;

        public int LogVersion => _buffer.Store.Version;

        public bool AcceptsStructuredLogs => true;

        public bool WindowVisible
        {
            get => _windowVisible;
            set
            {
                var wasVisible = IsVisible;

                _windowVisible = value;
                UpdateVisibility(wasVisible);
            }
        }

        public bool ConsoleSelected
        {
            get => _consoleSelected;
            set
            {
                var wasVisible = IsVisible;

                _consoleSelected = value;
                UpdateVisibility(wasVisible);
            }
        }

        public bool IsVisible
        {
            get => WindowVisible && ConsoleSelected; set => ConsoleSelected = value;
        }

        public bool IsInputFieldFocus => IsVisible && !InputSuppressed && _input.panel?.focusController.focusedElement is VisualElement focus && (focus == _input || _input.Contains(focus));

        internal bool InputSuppressed { get; set; }

        /// <summary> 详情文本中的复制操作应保留原生行为. </summary>
        public bool IsLogDetailFocused => IsVisible && _details.IsTextFocused;

        /// <summary> 通过普通 ChangeEvent 保留控制器的补全和历史处理. </summary>
        public string InputText
        {
            get => _input.value ?? string.Empty;
            set
            {
                value ??= string.Empty;
                if (_input.value == value)
                {
                    _textChanged?.Invoke(value);
                }
                else
                {
                    _input.value = value;
                }
            }
        }

        /// <summary> 光标左侧文本, 补全时保留右侧文本. </summary>
        public string InputTextToCursor
        {
            get => InputText[..Mathf.Clamp(_requestedCursor >= 0 ? _requestedCursor : _input.cursorIndex, 0, InputText.Length)];
            set
            {
                var cursor = InputTextToCursor.Length;

                InputText = value + InputText[cursor..];
            }
        }

        public bool IsAlternativeOptionsActive
        {
            get => _suggestionsVisible;
            set
            {
                _suggestionsVisible = value;
                _suggestions.EnableInClassList("is-hidden", !value);
            }
        }

        public List<string> AlternativeOptions
        {
            set
            {
                _alternatives.Clear();
                if (value != null)
                {
                    _alternatives.AddRange(value);
                }

                _suggestions.Rebuild();
            }
        }

        public int AlternativeOptionsIndex
        {
            set
            {
                _alternativeIndex = value;
                _suggestions.RefreshItems();
                if (value >= 0 && value < _alternatives.Count)
                {
                    _suggestions.ScrollToItem(value);
                }
            }
        }

        private readonly TextField _input;

        private readonly Button _btnInputHistory;

        private readonly SearchHistoryPopup _inputHistory;

        private readonly ScrollView _output; // 直接布局日志行, 首屏不经过动态高度虚拟化的延迟填充.

        private readonly ListView _suggestions;

        private readonly Label _title;

        private readonly Button _btnCollapse;

        private readonly Toggle _icons; // 仅控制日志类型图标的展示.

        private readonly Toggle _timestamps; // 接收时间由显示层生成, 不改变缓存正文.

        private readonly Button _newLogs;

        private readonly Button[] _filters = new Button[4];

        private readonly List<Action> _unbind = new();

        private readonly ConsoleDetails _details; // 右边界箭头和固定宽度的堆栈侧栏.

        private readonly TextDisplay _text = new(); // 仅省略补全与固定提示, 完整日志保持自动换行.

        private readonly ConsoleLogBuffer _buffer = new(); // 完整缓存与已加载范围独立, 重复日志仍按编号区分.

        private readonly ConsoleViewport _viewport;

        private readonly ConsoleFontSize _fontSize;

        private readonly List<string> _alternatives = new();

        private Action<string> _textChanged;

        private Action<string> _submit;

        private int _alternativeIndex;

        private int _requestedCursor = -1; // TextCore 布局前暂存控制器请求的逻辑光标.

        private bool _suggestionsVisible;

        private int _visibleFrame; // 输入聚焦延迟至进入后的下一帧.

        private int _lastLoadFrame = -1; // 一帧合并一次逻辑范围变更.

        private bool _windowVisible;

        private bool _consoleSelected;

        private bool _focusRequested; // 延后聚焦, 避免切页同时初始化文本布局.

        private bool _disposed;

        private ConsoleLogFilter _filter = ConsoleLogFilter.All;

        private int _seenVersion = -1;

        private int _generation;

        private bool _configuredCollapse; // 折叠方式变化才重建显示范围.

        private long _selectedId;

        private int _reportedTotal = -1; // 纯滚动不重复拼接标题文本.

        private int _reportedPending = -1;

        public ConsoleRenderer(VisualElement root)
        {
            _input = View.Require<TextField>(root, "commandInput");
            _btnInputHistory = View.Require<Button>(root, "consoleInputHistory");
            _inputHistory = new SearchHistoryPopup(_input, _btnInputHistory, SelectInputHistory, showInputHistory: true);
            _btnInputHistory.clicked += OpenInputHistory;
            _output = View.Require<ScrollView>(root, "outputList");
            _suggestions = View.Require<ListView>(root, "suggestionList");
            _title = View.Require<Label>(root, "consoleTitle");
            _btnCollapse = View.Require<Button>(root, "consoleCollapse");
            LocalizedBindings.UnbindText(_btnCollapse);
            _icons = View.Require<Toggle>(root, "consoleIconsToggle");
            _timestamps = View.Require<Toggle>(root, "consoleTimestampsToggle");
            _newLogs = View.Require<Button>(root, "consoleNewLogs");
            _text.Track(_title);
            _text.Track(View.Require<Label>(root, "consoleInputHint"));
            var itemTemplate = Factory.RequireTemplate("ListItem");

            _viewport = new ConsoleViewport(_output, _buffer, itemTemplate, SelectLog);
            _details = new ConsoleDetails(root);
            _fontSize = new ConsoleFontSize(root, _viewport);
            var names = new[]
            { "Log", "Warning", "Error", "Dev" };

            for (var index = 0; index < names.Length; index++)
            {
                var filter = (ConsoleLogFilter)(1 << index);
                var button = _filters[index] = View.Require<Button>(root, "consoleFilter" + names[index]);
                Action click = () =>
                {
                    _filter ^= filter;
                    ResetRange();
                };

                button.clicked += click;
                _unbind.Add(() => button.clicked -= click);
            }

            _configuredCollapse = Config.ConsoleCollapseLogs;
            SyncCollapse();
            _btnCollapse.clicked += ToggleCollapse;
            _icons.RegisterValueChangedCallback(OnIcons);
            _timestamps.RegisterValueChangedCallback(OnTimestamps);
            SyncPresentation();
            _newLogs.clicked += ResetRange;
            Config.e_onChanged += OnSettingsChanged;
            _suggestions.itemsSource = _alternatives;
            _suggestions.makeItem = () =>
            {
                var item = Factory.InstantiateTemplate(itemTemplate);

                _text.Track(View.Require<Label>(item, "itemText"));
                return item;
            };
            _suggestions.destroyItem = element => _text.Untrack(View.Require<Label>(element, "itemText"));
            _suggestions.bindItem = (element, index) =>
            {
                _text.SetText(View.Require<Label>(element, "itemText"), _alternatives[index]);
                element.EnableInClassList("suggestion-selected", index == _alternativeIndex);
            };
            _input.RegisterValueChangedCallback(OnTextChanged);
            _input.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            IsAlternativeOptionsActive = false;
        }

        public void Tick()
        {
            if (_disposed || !IsVisible) return;

            if (!InputSuppressed && _focusRequested && Time.frameCount > _visibleFrame)
            {
                _focusRequested = false;
                _input.Focus();
                SetInputCursorPosition(InputText.Length);
            }

            if (_requestedCursor >= 0)
            {
                _input.SelectRange(_requestedCursor, _requestedCursor);
                if (_input.cursorIndex == _requestedCursor)
                {
                    _requestedCursor = -1;
                }
            }

            _fontSize.Tick();
            LoadOutputBatch();
            _details.Tick();
            _text.Tick();
        }

        /// <summary> 仅 Console 可见时允许命令提交重新聚焦. </summary>
        public void ActivateInput()
        {
            if (!IsVisible || _disposed || InputSuppressed) return;

            _focusRequested = true;
        }

        public void Focus() => ActivateInput();

        public void QuitFocus()
        {
            _requestedCursor = -1;
            _focusRequested = false;
            _input.panel?.focusController.focusedElement?.Blur();
        }

        /// <summary> 同步光标和选择末端, 不保留历史文本选区. </summary>
        public void SetInputCursorPosition(int pos)
        {
            _requestedCursor = Mathf.Clamp(pos, 0, InputText.Length);
            _input.SelectRange(_requestedCursor, _requestedCursor);
        }

        /// <summary> 下次可见刷新后滚动, 避免隐藏页的布局访问. </summary>
        public void MoveScrollBarToEnd()
        {
            if (IsVisible)
            {
                ResetRange();
            }
        }

        public void BindLogs(ConsoleLogStore store)
        {
            _buffer.Bind(store);
            ResetRange();
        }

        public void BindOnSubmit(Action<string> callback) => _submit += callback;

        public void BindOnTextChanged(Action<string> callback) => _textChanged += callback;

        public void Clear()
        {
            _buffer.Store.Clear();
            ResetLogView();
        }

        public void Output(string msg)
        {
            if (_disposed) return;

            OutputLog(new ConsoleLogRecord(msg, msg, null));
        }

        public void Output(string[] msgs)
        {
            foreach (var msg in msgs)
            {
                Output(msg);
            }
        }

        /// <summary> 保留控制器传入的富文本颜色. </summary>
        public void Output(string msg, string color = "#ffffff") => OutputLog(new ConsoleLogRecord(msg, msg, color));

        public void OutputLog(ConsoleLogRecord record)
        {
            if (_disposed) return;

            if (ReferenceEquals(_buffer.Store, DevelopmentLogSystem.Logs))
            {
                DevelopmentLogSystem.Append(record);
            }
            else
            {
                _buffer.Store.Append(record);
            }
        }

        public void Output(string[] msgs, string color = "#ffffff")
        {
            foreach (var msg in msgs)
            {
                Output(msg, color);
            }
        }

        /// <summary> 不清空历史范围或筛选, 仅刷新标题, 图标和选中详情. </summary>
        internal void RefreshLanguage()
        {
            SyncCollapse();
            _reportedTotal = -1;
            _reportedPending = -1;
            UpdateLoadStatus();
            _details.RefreshLanguage();
        }

        internal void ResetLogView()
        {
            _selectedId = 0;
            _viewport.ReleaseRows();
            ResetRange();
        }

        public void Dispose()
        {
            _disposed = true;
            _btnInputHistory.clicked -= OpenInputHistory;
            _inputHistory.Dispose();
            _viewport.Dispose();
            _details.Dispose();
            _btnCollapse.clicked -= ToggleCollapse;
            _icons.UnregisterValueChangedCallback(OnIcons);
            _timestamps.UnregisterValueChangedCallback(OnTimestamps);
            _newLogs.clicked -= ResetRange;
            Config.e_onChanged -= OnSettingsChanged;
            _fontSize.Dispose();
            foreach (var unbind in _unbind)
            {
                unbind();
            }

            _unbind.Clear();
            QuitFocus();
            _input.UnregisterValueChangedCallback(OnTextChanged);
            _input.UnregisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _input.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _input.UnregisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _input.UnregisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
            _input.UnregisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
            _textChanged = null;
            _submit = null;
            _suggestions.itemsSource = null;
            _text.Dispose();
            _alternatives.Clear();
        }

        // 每次重新显示最近范围, 复用相同宽度下已有的节点和行高.
        private void UpdateVisibility(bool wasVisible)
        {
            if (_disposed || wasVisible == IsVisible) return;

            _focusRequested = false;
            _viewport.SetVisible(IsVisible);
            _details.SetVisible(IsVisible);
            if (!IsVisible)
            {
                _inputHistory.Close();
                _fontSize.Save();
                return;
            }

            _visibleFrame = Time.frameCount;
            ResetRange();
        }

        // 先提交逻辑范围, 再由视口按预算一次准备并定位可见行.
        private void LoadOutputBatch()
        {
            OnSettingsChanged();
            if (_generation != _buffer.Store.Generation)
            {
                _selectedId = 0;
                ResetRange();
            }

            if (_lastLoadFrame != Time.frameCount)
            {
                _lastLoadFrame = Time.frameCount;
                var anchor = _viewport.CaptureAnchor();
                var first = _buffer.First;
                var end = _buffer.End;
                var changed = _seenVersion != _buffer.Store.Version;

                if (!_viewport.IsUserScrolling)
                {
                    if (changed || _viewport.Following && (_buffer.Pending > 0 || _buffer.End != _buffer.Store.GetCount(_buffer.Filter, _buffer.Collapsed)))
                    {
                        _buffer.Observe(_viewport.Following);
                    }

                    if (_viewport.TakeHistoryRequest())
                    {
                        _buffer.LoadOlder();
                    }
                }

                var rangeChanged = first != _buffer.First || end != _buffer.End;

                if (changed || rangeChanged)
                {
                    _viewport.Refresh(rangeChanged, anchor);
                    UpdateSelection();
                }

                _seenVersion = _buffer.Store.Version;
                UpdateLoadStatus();
            }

            _viewport.Tick();
        }

        // 一次确定最近 100 条逻辑范围, 保留现有的渐进准备和按需历史加载.
        private void ResetRange()
        {
            _configuredCollapse = Config.ConsoleCollapseLogs;
            SyncCollapse();
            _buffer.Reset(_filter, _configuredCollapse);
            _generation = _buffer.Store.Generation;
            _seenVersion = _buffer.Store.Version;
            _lastLoadFrame = Time.frameCount;
            for (var index = 0; index < _filters.Length; index++)
            {
                _filters[index].EnableInClassList("selected", ((int)_filter & (1 << index)) != 0);
            }

            UpdateSelection();
            if (IsVisible)
            {
                _viewport.Reset();
            }

            UpdateLoadStatus();
        }

        // 标题只显示接收总数, 新日志提示仍保留历史阅读时的累计数量.
        private void UpdateLoadStatus()
        {
            var total = _buffer.Store.Count;
            var pending = _buffer.Pending;

            if (_reportedTotal != total)
            {
                _text.SetText(_title, Localization.Format("console.received", ("count", (object)(total))));
            }

            if (_reportedPending != pending)
            {
                _newLogs.EnableInClassList("is-hidden", pending == 0);
                _newLogs.text = Localization.Format("console.newLogs", ("count", (object)(pending)));
            }

            _reportedTotal = total;
            _reportedPending = pending;
        }

        private void OnSettingsChanged()
        {
            SyncPresentation();
            if (_configuredCollapse == Config.ConsoleCollapseLogs) return;

            ResetRange();
        }

        // 双图标表达下一次操作, 不使用开关型的勾选背景.
        private void SyncCollapse()
        {
            var collapsed = Config.ConsoleCollapseLogs;
            var icon = collapsed
                ? "icon.expand"
                : "icon.collapse";
            var tooltip = collapsed
                ? "console.logs.expand"
                : "console.logs.collapse";

            MixedText.SetText(_btnCollapse, Localization.Get(icon), MixedTextMode.Control);
            _btnCollapse.tooltip = Localization.Get(tooltip);
        }

        private void ToggleCollapse()
        {
            Config.ConsoleCollapseLogs = !Config.ConsoleCollapseLogs;
            Config.Save();
        }

        private void OnIcons(ChangeEvent<bool> evt)
        {
            Config.ConsoleShowLogIcons = evt.newValue;
            Config.Save();
        } // 不改变筛选或历史范围.

        private void OnTimestamps(ChangeEvent<bool> evt)
        {
            Config.ConsoleShowTimestamps = evt.newValue;
            Config.Save();
        }

        // 仅更新显示条件, 保留阅读位置, 选中项和当前筛选范围.
        private void SyncPresentation()
        {
            var icons = Config.ConsoleShowLogIcons;
            var timestamps = Config.ConsoleShowTimestamps;

            if (_icons.value != icons)
            {
                _icons.SetValueWithoutNotify(icons);
            }

            if (_timestamps.value != timestamps)
            {
                _timestamps.SetValueWithoutNotify(timestamps);
            }

            _viewport.SetPresentation(icons, timestamps);
        }

        private void SelectLog(long id)
        {
            _selectedId = id;
            UpdateSelection();
            _viewport.Refresh(false, _viewport.CaptureAnchor());
        }

        private void UpdateSelection()
        {
            var index = _selectedId == 0
                ? -1
                : _buffer.Store.Find(_filter, _configuredCollapse, _selectedId);

            if (index < 0)
            {
                _selectedId = 0;
            }

            _viewport.SelectedId = _selectedId;
            _details.Show(index < 0 ? null : _buffer.Store.GetItem(_filter, _configuredCollapse, index));
        }

        private void OpenInputHistory()
        {
            _focusRequested = false;
            IsAlternativeOptionsActive = false;
            if (_inputHistory.IsOpen)
            {
                _inputHistory.Close(true);
            }
            else
            {
                _inputHistory.Show();
            }
        }

        private void SelectInputHistory(string command)
        {
            InputText = command;
            IsAlternativeOptionsActive = false;
            SetInputCursorPosition(command.Length);
        }

        private void OnTextChanged(ChangeEvent<string> evt)
        {
            _requestedCursor = -1;
            _textChanged?.Invoke(evt.newValue);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            _requestedCursor = -1;
            _focusRequested = false;
        }

        // 在 TextField 内部默认处理之前截获控制台快捷键.
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (InputSuppressed)
            {
                evt.StopImmediatePropagation();
                return;
            }

            if (!IsVisible) return;

            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                evt.StopImmediatePropagation();
                if (string.IsNullOrEmpty(UnityEngine.Input.compositionString))
                {
                    _submit?.Invoke(InputText);
                }
            }
            else if (evt.keyCode == KeyCode.Escape)
            {
                // TextField 的默认取消动作会撤销编辑并释放焦点.
                evt.PreventDefault();
                evt.StopImmediatePropagation();
            }
            else if (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.DownArrow || ToolShortcut.Matches(evt.keyCode, evt.ctrlKey, evt.altKey, evt.shiftKey, evt.commandKey))
            {
                evt.StopImmediatePropagation();
            }
            else if (evt.keyCode == KeyCode.LeftArrow || evt.keyCode == KeyCode.RightArrow || evt.keyCode == KeyCode.Home || evt.keyCode == KeyCode.End)
            {
                _requestedCursor = -1;
            }
        }

        private void OnNavigationMove(NavigationMoveEvent evt) => evt.StopImmediatePropagation();

        // 回车提交由 KeyDownEvent 处理, 不重复消费导航提交事件.
        private void OnNavigationSubmit(NavigationSubmitEvent evt) => evt.StopImmediatePropagation();

        private void OnNavigationCancel(NavigationCancelEvent evt) => evt.StopImmediatePropagation();
    }
}
