using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using RedSaw.CommandLineInterface;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 用 UI Toolkit 实现现有命令控制台的显示接口. </summary>
    public sealed partial class ConsoleRenderer : IConsoleRenderer, IStructuredConsoleRenderer, IDisposable
    {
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
            get => WindowVisible && ConsoleSelected;
            set => ConsoleSelected = value;
        }

        internal bool InputSuppressed { get; set; }

        private readonly TextField _input;

        private readonly Button _btnInputHistory;

        private readonly SearchHistoryPopup _inputHistory;

        private readonly ScrollView _output; // 直接布局日志行, 首屏不经过动态高度虚拟化的延迟填充.

        private readonly ListView _suggestions;

        private readonly Label _title;

        private readonly Button _btnCollapse;

        private readonly Toggle _togIcons; // 仅控制日志类型图标的展示.

        private readonly Toggle _togTimestamps; // 接收时间由显示层生成, 不改变缓存正文.

        private readonly Button _btnNewLogs;

        private readonly Button[] _btnFilters = new Button[4];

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
            _togIcons = View.Require<Toggle>(root, "consoleIconsToggle");
            _togTimestamps = View.Require<Toggle>(root, "consoleTimestampsToggle");
            _btnNewLogs = View.Require<Button>(root, "consoleNewLogs");
            _text.Track(_title);
            _text.Track(View.Require<Label>(root, "consoleInputHint"));
            var itemTemplate = Factory.RequireTemplate("ListItem");

            _viewport = new ConsoleViewport(_output, _buffer, itemTemplate, SelectLog);
            _details = new ConsoleDetails(root);
            _fontSize = new ConsoleFontSize(root, _viewport);
            BindLogControls(root);
            BindSuggestions(itemTemplate);
            RegisterInputCallbacks();
            IsAlternativeOptionsActive = false;
        }

        public void Tick()
        {
            if (_disposed || !IsVisible) return;

            UpdateInputFocus();
            _fontSize.Tick();
            LoadOutputBatch();
            _details.Tick();
            _text.Tick();
        }

        public void Dispose()
        {
            _disposed = true;
            _btnInputHistory.clicked -= OpenInputHistory;
            _inputHistory.Dispose();
            _viewport.Dispose();
            _details.Dispose();
            _btnCollapse.clicked -= ToggleCollapse;
            _togIcons.UnregisterValueChangedCallback(OnIcons);
            _togTimestamps.UnregisterValueChangedCallback(OnTimestamps);
            _btnNewLogs.clicked -= ResetRange;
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
    }
}
