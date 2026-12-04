using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using RedSaw.CommandLineInterface;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 复用命令缓存和分帧加载, 管理 P2 双栏中的命令选择与参数表单. </summary>
    public sealed partial class CheatPanel : IDisposable
    {
        internal HelpTopic HelpTopic
        {
            get
            {
                if (_showingMacros) return HelpTopic.CheatMacros;

                return _selected?.ParameterDefines?.Count > 0
                    ? HelpTopic.CheatPresets
                    : HelpTopic.CheatParameters;
            }
        }

        private readonly ConsoleRenderer _renderer;

        private readonly TagFilterBar _tagFilter;

        private readonly VisualTreeAsset _parameterTemplate;

        private readonly VisualTreeAsset _commandTemplate;

        private readonly TextField _search;

        private readonly SearchField _searchField;

        private readonly SearchIndex<CommandWrapper> _searchIndex = new(wrapper => new[] { wrapper.Command.name, wrapper.Alias, wrapper.Command.tag, wrapper.Command.description }); // 仅索引命令允许的四个字段.

        private readonly ListView _commandsView;

        private readonly Label _count;

        private readonly Label _description;

        private readonly Label _status;

        private string _lastSubmittedCommand; // 仅用于重新格式化最后一次提交提示, 不执行命令.

        private readonly VisualElement _parameters;

        private readonly VisualElement _form;

        private readonly Button _btnExecute; // 普通或零参数命令的执行入口.

        private readonly CommandDetails _details; // 外侧共享的悬停详情.

        private readonly PresetPanel _presets;

        private readonly ContextMenu _contextMenu;

        private readonly MacroGrid _macroGrid;

        private readonly PinnedDrag _pinnedDrag;

        private readonly Button _btnMacroEntry;

        private MacroSystem _macroSystem; // 与编辑页共享命令包装缓存.

        private bool _showingMacros = true;

        private string _pinsSnapshot;

        private readonly Dictionary<string, int> _pinRanks = new(StringComparer.Ordinal); // 保留命令名的大小写规则, 避免排序时重复扫描置顶列表.

        private readonly TextDisplay _text = new(); // 统一命令与状态的展示省略, 保留原始字符串.

        private readonly List<CommandWrapper> _commands = new(); // 仅首次收集的有效命令.

        private readonly List<CommandWrapper> _filtered = new();

        private readonly List<CommandWrapper> _displayCommands = new();

        private readonly SortedSet<string> _commandTags = new(StringComparer.Ordinal);

        private readonly List<TextField> _fields = new();

        private readonly Dictionary<VisualElement, Action> _rowUnbind = new();

        private ConsoleController<LogType> _console;

        private CommandWrapper _selected; // 点击后选中, 悬停不会改变此值.

        private Command[] _commandSource;

        private string _tag;

        private int _commandIndex; // 共享命令快照中下一条待归类的命令, 不重新构造包装.

        private int _displayIndex;

        private int _failed; // 单条命令初始化失败数量.

        private int _parameterIndex;

        private int _visibleFrame;

        private int _lastLoadFrame = -1; // 每帧仅推进一次.

        private bool _loaded;

        private bool _visible;

        private bool _restoreSelectionPending;

        public CheatPanel(VisualElement root, ConsoleRenderer renderer)
        {
            _renderer = renderer;
            _tagFilter = new TagFilterBar(View.Require<VisualElement>(root, "commandTags"), View.Require<VisualElement>(root, "commandTagToolbar"), View.Require<VisualElement>(root, "commandSearchGroup"));
            _tagFilter.e_onChanged += OnTag;
            _parameterTemplate = Factory.RequireTemplate("CommandParameter");
            _commandTemplate = Factory.RequireTemplate("CommandButton");
            _search = View.Require<TextField>(root, "commandSearch");
            _searchField = new SearchField(_search, View.Require<Button>(root, "commandSearchHistory"));
            _commandsView = View.Require<ListView>(root, "commandList");
            _count = View.Require<Label>(root, "commandCount");
            _description = View.Require<Label>(root, "commandDescription");
            _status = View.Require<Label>(root, "cheatStatus");
            _parameters = View.Require<VisualElement>(root, "parameterFields");
            _form = View.Require<VisualElement>(root, "parameterForm");
            _btnExecute = View.Require<Button>(root, "executeCommand");
            _details = new CommandDetails(root);
            _contextMenu = new ContextMenu(root);
            _presets = new PresetPanel(root, _details, Submit, _contextMenu);
            _macroGrid = new MacroGrid(root, _details, _contextMenu);
            _pinnedDrag = new PinnedDrag(_commandsView, false);
            _btnMacroEntry = View.Require<Button>(root, "showMacros");
            _btnMacroEntry.clicked += ShowMacros;
            Config.e_onChanged += OnPinsChanged;
            _text.Track(_description);
            _text.Track(_count);
            _text.Track(_status, maxHeight: 42f);
            _commandsView.selectionType = SelectionType.None;
            var commandScroll = _commandsView.Q<ScrollView>();

            if (commandScroll != null)
            {
                commandScroll.verticalScrollerVisibility = ScrollerVisibility.AlwaysVisible;
            }

            _commandsView.itemsSource = _displayCommands;
            _commandsView.makeItem = MakeCommandItem;
            _commandsView.bindItem = BindCommandItem;
            _commandsView.unbindItem = UnbindCommandItem;
            _commandsView.destroyItem = DestroyCommandItem;
            _search.RegisterValueChangedCallback(OnSearch);
            _btnExecute.clicked += Execute;
            _btnExecute.SetEnabled(false);
            ShowMacros();
        }

        public void BindConsole(ConsoleController<LogType> console, MacroSystem macros, Func<string, Sprite> iconLoader = null)
        {
            _console = console;
            _macroSystem = macros ?? throw new ArgumentNullException(nameof(macros));
            _contextMenu.BindMacros(_macroSystem);
            _details.SetIconLoader(iconLoader);
            _macroGrid.Bind(_macroSystem);
            var pins = Config.GetPins(false);

            _pinsSnapshot = string.Join("\n", pins);
            UpdatePinRanks(pins);
        }

        /// <summary> 共享缓存就绪后先准备最终显示顺序, 按钮在 Tick 中分批追加. </summary>
        public void EnsureCommands()
        {
            if (_loaded || _commandSource != null || _console == null) return;

            _macroSystem.RequestCommands();
            if (!_macroSystem.IsReady) return;

            _commandSource = _macroSystem.Commands.Select(wrapper => wrapper.Command)
                .ToArray();
            while (_commandIndex < _commandSource.Length)
            {
                LoadCommand();
            }

            _searchIndex.Rebuild(_commands);
            Filter(true);
        }

        /// <summary> 保留编辑内容, 隐藏时取消置顶项拖动及悬停详情. </summary>
        public void SetVisible(bool visible)
        {
            if (_visible == visible) return;

            _visible = visible;
            _details.SetVisible(visible);
            _macroGrid.SetVisible(visible && _showingMacros);
            if (!visible)
            {
                _searchField.Hide();
                _tagFilter.Close();
                _presets.HideSearch();
                _contextMenu.Close();
                _pinnedDrag.Cancel();
                return;
            }

            _visibleFrame = Time.frameCount;
            _displayIndex = 0;
            _restoreSelectionPending = true;
            _displayCommands.Clear();
            _commandsView.RefreshItems();
        }

        public void Tick()
        {
            RefreshCommandAppearance();
            if (!_visible || Time.frameCount <= _visibleFrame || _lastLoadFrame == Time.frameCount) return;

            _lastLoadFrame = Time.frameCount;
            _macroGrid.Tick();
            EnsureCommands();
            if (_commandSource == null) return;

            var loadedBefore = _loaded;

            if (!_loaded)
            {
                LoadCategories();
            }

            var previousCount = _displayCommands.Count;

            for (var added = 0; added < Config.CHEAT_COMMANDS_PER_FRAME && _displayIndex < _filtered.Count; added++)
            {
                _displayCommands.Add(_filtered[_displayIndex++]);
            }

            if (_displayCommands.Count != previousCount)
            {
                _commandsView.RefreshItems();
            }

            if (loadedBefore != _loaded || _displayCommands.Count != previousCount)
            {
                _count.text = _displayIndex < _filtered.Count
                    ? Localization.Format("ui.CheatPanel.Tick", ("p0", (object)(_displayIndex)), ("p1", (object)(_filtered.Count)))
                    : Localization.Format("ui.CheatPanel.Tick.2", ("p0", (object)(_filtered.Count)));
            }

            if (_restoreSelectionPending && _loaded && _displayIndex == _filtered.Count)
            {
                _restoreSelectionPending = false;
                if (!_showingMacros && _selected == null && _displayCommands.Count > 0)
                {
                    ShowCommand(_displayCommands[0]);
                }
            }

            LoadParameters();
            _presets.Tick();
            _details.Tick();
            _text.Tick();
        }

        internal void RefreshLanguage()
        {
            _tagFilter.RefreshLanguage();

            _description.text = _showingMacros
                ? Localization.Get("ui.CheatPanel.ShowMacros")
                : _selected?.Alias ?? Localization.Get("ui.CheatPanel.ShowCommand");
            _count.text = Localization.Format("ui.CheatPanel.Filter", ("p0", (object)_filtered.Count));
            _details.RefreshLanguage();
            _presets.RefreshLanguage();
            _macroGrid.RefreshLanguage();
            _contextMenu.Close();
            if (_lastSubmittedCommand != null)
            {
                _status.text = Localization.Format("ui.CheatPanel.Submit", ("p0", (object)_lastSubmittedCommand));
                return;
            }

            _status.text = _failed == 0
                ? Localization.Get("ui.CheatPanel.LoadCategories")
                : Localization.Format("ui.CheatPanel.LoadCategories.2", ("p0", (object)_failed));
        }

        public void Dispose()
        {
            SetVisible(false);
            _search.UnregisterValueChangedCallback(OnSearch);
            _searchField.Dispose();
            _tagFilter.e_onChanged -= OnTag;
            _tagFilter.Dispose();
            _btnExecute.clicked -= Execute;
            _presets.Dispose();
            _macroGrid.Dispose();
            _pinnedDrag.Dispose();
            _contextMenu.Dispose();
            _btnMacroEntry.clicked -= ShowMacros;
            Config.e_onChanged -= OnPinsChanged;
            _commandsView.itemsSource = null;
            foreach (var unbind in _rowUnbind.Values)
            {
                unbind();
            }

            _rowUnbind.Clear();
            _details.Clear();
            _text.Dispose();
            _console = null;
            _commandSource = null;
        }

        private void LoadCommand()
        {
            var wrapper = _macroSystem.Commands[_commandIndex++];
            var command = wrapper.Command;

            try
            {
                if (wrapper.IsCheatIgnore) return;

                _commands.Add(wrapper);
                if (!string.IsNullOrWhiteSpace(command.tag))
                {
                    _commandTags.Add(command.tag);
                }
            }
            catch (Exception exception)
            {
                _failed++;
                _renderer.Output(Localization.Format("ui.CheatPanel.LoadCommand", ("p0", (object)(command.name)), ("p1", (object)(exception.GetBaseException().Message))), "#f27a5f");
            }
        }

        private void LoadCategories()
        {
            _tagFilter.SetTags(_commandTags);
            _loaded = true;
            _status.text = _failed == 0
                ? Localization.Get("ui.CheatPanel.LoadCategories")
                : Localization.Format("ui.CheatPanel.LoadCategories.2", ("p0", (object)(_failed)));
        }

        // 虚拟化行读取当前 userData, 避免闭包保存过期索引.
        private VisualElement MakeCommandItem()
        {
            var item = Factory.InstantiateTemplate(_commandTemplate);
            var button = View.Require<Button>(item, "commandButton");
            var row = View.Require<VisualElement>(item, "commandRow");
            var handle = View.Require<Label>(item, "commandDragHandle");

            _pinnedDrag.Attach(row, handle, () => (button.userData as CommandWrapper)?.Command.name, () => (button.userData as CommandWrapper)?.Alias);
            _contextMenu.AttachCommand(row, () => button.userData as CommandWrapper, _pinnedDrag.Cancel);
            _text.Track(button);
            Action click = () => ShowCommand(button.userData as CommandWrapper);
            EventCallback<PointerEnterEvent> enter = evt => _details.Hover(button.userData as CommandWrapper);
            EventCallback<PointerLeaveEvent> leave = evt => _details.Restore(button.userData);

            button.clicked += click;
            button.RegisterCallback(enter);
            button.RegisterCallback(leave);
            _rowUnbind[item] = () =>
            {
                button.clicked -= click;
                button.UnregisterCallback(enter);
                button.UnregisterCallback(leave);
            };
            return item;
        }

        private void BindCommandItem(VisualElement item, int index)
        {
            _contextMenu.Recycle(View.Require<VisualElement>(item, "commandRow"));
            var button = View.Require<Button>(item, "commandButton");
            var command = _displayCommands[index];

            button.userData = command;
            _text.SetText(button, command.Alias);
            button.EnableInClassList("selected", ReferenceEquals(command, _selected));
            var pinned = _pinRanks.ContainsKey(command.Command.name);

            View.Require<Label>(item, "commandDragHandle")
                .EnableInClassList("is-hidden", !pinned);
            View.Require<Label>(item, "commandPinned")
                .EnableInClassList("is-hidden", !pinned);
        }

        private void UnbindCommandItem(VisualElement item, int index)
        {
            _pinnedDrag.Recycle(View.Require<VisualElement>(item, "commandRow"));
            _contextMenu.Recycle(View.Require<VisualElement>(item, "commandRow"));
            var button = View.Require<Button>(item, "commandButton");

            _details.Restore(button.userData);
            button.userData = null;
        }

        // 销毁虚拟化行时解除仅注册一次的回调.
        private void DestroyCommandItem(VisualElement item)
        {
            _pinnedDrag.Detach(View.Require<VisualElement>(item, "commandRow"));
            _contextMenu.Detach(View.Require<VisualElement>(item, "commandRow"));
            var button = View.Require<Button>(item, "commandButton");

            _details.Restore(button.userData);
            _text.Untrack(button);
            if (_rowUnbind.TryGetValue(item, out var unbind))
            {
                unbind();
            }

            _rowUnbind.Remove(item);
        }

        private void OnSearch(ChangeEvent<string> evt) => Filter();

        private void OnTag(string tag)
        {
            _tag = tag;
            Filter();
        }

        private void Filter(bool preserveSelection = false)
        {
            _contextMenu.Close();
            _pinnedDrag.Cancel();
            _searchIndex.Search(_search.value, _filtered, IncludeCategory);
            var ordered = _filtered.OrderBy(wrapper => _pinRanks.TryGetValue(wrapper.Command.name, out var rank) ? rank : int.MaxValue)
                .ThenBy(wrapper => wrapper.Command.name, StringComparer.OrdinalIgnoreCase)
                .ToArray();

            _filtered.Clear();
            _filtered.AddRange(ordered);
            _displayCommands.Clear();
            _displayIndex = 0;
            _restoreSelectionPending = true;
            _commandsView.RefreshItems();
            _count.text = Localization.Format("ui.CheatPanel.Filter", ("p0", (object)(_filtered.Count)));
            if (!preserveSelection && !_showingMacros && (_selected == null || !_filtered.Contains(_selected)))
            {
                ShowCommand(null);
            }
        }

        private bool IncludeCategory(CommandWrapper wrapper) => _tag == null || wrapper.Command.tag == _tag;

        private void ShowCommand(CommandWrapper wrapper)
        {
            if (!_showingMacros && wrapper != null && ReferenceEquals(_selected, wrapper)) return;

            _tagFilter.Close();
            _contextMenu.Close();
            _showingMacros = false;
            _btnMacroEntry.RemoveFromClassList("selected");
            _macroGrid.SetVisible(false);
            _selected = wrapper;
            foreach (var field in _fields)
            {
                _text.Untrack(field.labelElement);
            }

            _fields.Clear();
            _parameters.Clear();
            _parameterIndex = 0;
            _btnExecute.SetEnabled(false);
            _details.Select(wrapper);
            _presets.SetCommand(wrapper);
            var hasPresets = wrapper?.ParameterDefines?.Count > 0;

            _form.EnableInClassList("is-hidden", wrapper == null || hasPresets);
            _description.text = wrapper?.Alias ?? Localization.Get("ui.CheatPanel.ShowCommand");
            _commandsView.RefreshItems();
        }

        // 固定入口不属于可排序命令数据, 搜索和分类不会将其移除.
        private void ShowMacros()
        {
            _tagFilter.Close();
            _contextMenu.Close();
            _showingMacros = true;
            _selected = null;
            _details.Select(null);
            _presets.SetCommand(null);
            _form.AddToClassList("is-hidden");
            _description.text = Localization.Get("ui.CheatPanel.ShowMacros");
            _btnMacroEntry.AddToClassList("selected");
            _macroGrid.SetVisible(_visible);
            _commandsView.RefreshItems();
        }

        // 仅置顶列表实际变化时重排, 保留右侧正在编辑的参数和当前选择.
        private void OnPinsChanged()
        {
            var pins = Config.GetPins(false);
            var snapshot = string.Join("\n", pins);

            if (snapshot == _pinsSnapshot) return;

            _pinsSnapshot = snapshot;
            UpdatePinRanks(pins);
            Filter(true);
        }

        private void UpdatePinRanks(IReadOnlyList<string> pins)
        {
            _pinRanks.Clear();
            for (var i = 0; i < pins.Count; i++)
            {
                if (!_pinRanks.ContainsKey(pins[i]))
                {
                    _pinRanks.Add(pins[i], i);
                }
            }
        }

        // 预设与手动参数表单互斥, 零参数命令可以直接执行.
        private void LoadParameters()
        {
            if (_selected == null || _selected.ParameterDefines?.Count > 0) return;

            for (var added = 0; added < Config.CHEAT_PARAMETERS_PER_FRAME && _parameterIndex < _selected.ParameterInfos.Count; added++)
            {
                var info = _selected.ParameterInfos[_parameterIndex++];
                var item = Factory.InstantiateTemplate(_parameterTemplate);
                var field = View.Require<TextField>(item, "parameterInput");
                var parameterName = string.IsNullOrWhiteSpace(info.alias)
                    ? info.name
                    : info.alias;

                field.label = parameterName;
                _text.Track(field.labelElement);
                // 动态参数名解除模板的本地化绑定, 避免首次刷新或切换语言时被占位文本覆盖.
                _text.SetText(field.labelElement, parameterName);
                field.SetValueWithoutNotify(info.defaultValue ?? string.Empty);
                _fields.Add(field);
                _parameters.Add(item);
            }

            _btnExecute.SetEnabled(_parameterIndex == _selected.ParameterInfos.Count);
        }

        private void Submit(string parameters)
        {
            if (!_visible || _selected == null || _console == null) return;

            var command = _selected.BuildCommandInput(parameters);

            _renderer.IsAlternativeOptionsActive = false;
            _console.OnSubmit(command);
            _renderer.IsAlternativeOptionsActive = false;
            _lastSubmittedCommand = command;
            _status.text = Localization.Format("ui.CheatPanel.Submit", ("p0", (object)(command)));
        }

        private void Execute()
        {
            if (_btnExecute.enabledSelf)
            {
                Submit(string.Join(" ", _fields.Select(field => field.value)));
            }
        }
    }
}
