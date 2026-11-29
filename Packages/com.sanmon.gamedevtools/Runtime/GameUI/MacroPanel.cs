using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 会话内保留各宏草稿的编辑页, 元数据与正文统一传入 Macro. </summary>
    internal sealed class MacroPanel : IDisposable
    {
        private readonly VisualElement _customList;

        private readonly VisualElement _builtInList;

        private readonly TextField _name;

        private readonly TextField _description;

        private readonly TextField _body;

        private readonly Label _lineNumbers;

        private readonly Label _diagnostics;

        private readonly Label _status;

        private readonly Button _create;

        private readonly Button _copy;

        private readonly Button _save;

        private readonly Button _delete;

        private readonly Button _format;

        private readonly Button _run;

        private readonly Button _stop;

        private readonly MacroHighlight _highlight;

        private readonly MacroHelp _help;

        private readonly MacroLayout _layout;

        private readonly ContextMenu _contextMenu;

        private readonly TextDisplay _listText = new(); // 按实际可用宽度显示英文省略号, 原文独立保留.

        private readonly Dictionary<string, Macro> _drafts = new(); // 改名不改变字典键.

        private readonly HashSet<string> _modified = new();

        private readonly Dictionary<string, (string name, string description, string body)> _savedSnapshots = new();

        private readonly List<Action> _rowUnbind = new();

        private readonly List<Action> _groupUnbind = new();

        private readonly List<Action> _groupRefresh = new();

        private MacroSystem _system;

        private Macro _selected;

        private List<MacroDiagnostic> _errors = new();

        private bool _visible; // 隐藏时保留表单, 暂停视图刷新.

        private bool _listDirty = true;

        private bool _validateDirty;

        internal MacroPanel(VisualElement root)
        {
            _customList = View.Require<VisualElement>(root, "customMacroList");
            _builtInList = View.Require<VisualElement>(root, "builtInMacroList");
            _name = View.Require<TextField>(root, "macroName");
            _description = View.Require<TextField>(root, "macroDescription");
            _body = View.Require<TextField>(root, "macroBody");
            _lineNumbers = View.Require<Label>(root, "macroLineNumbers");
            _diagnostics = View.Require<Label>(root, "macroDiagnostics");
            _status = View.Require<Label>(root, "macroEditorStatus");
            _create = View.Require<Button>(root, "newMacro");
            _copy = View.Require<Button>(root, "copyMacro");
            _save = View.Require<Button>(root, "saveMacro");
            _delete = View.Require<Button>(root, "deleteMacro");
            _format = View.Require<Button>(root, "formatMacro");
            _run = View.Require<Button>(root, "runMacro");
            _stop = View.Require<Button>(root, "stopMacroEditor");
            try
            {
                _highlight = new MacroHighlight(_body, _lineNumbers, View.Require<ScrollView>(root, "macroSourceScroll"));
                _help = new MacroHelp(root);
                _layout = new MacroLayout(root);
                _contextMenu = new ContextMenu(root);
                _name.RegisterValueChangedCallback(Edit);
                _description.RegisterValueChangedCallback(Edit);
                _body.RegisterValueChangedCallback(Edit);
                _diagnostics.RegisterCallback<PointerDownEvent>(LocateError);
                _create.clicked += Create;
                _copy.clicked += Copy;
                _save.clicked += Save;
                _delete.clicked += Delete;
                _format.clicked += Format;
                _run.clicked += Run;
                _stop.clicked += Stop;
                foreach (var group in View.Require<VisualElement>(root, "macroContent")
                    .Query<Foldout>()
                    .ToList())
                {
                    var title = group.text;
                    var label = group.Q<TextElement>(className: "unity-toggle__text");
                    var key = LocalizedBindings.TextKey(label);

                    _listText.Track(label);
                    Action refresh = () =>
                    {
                        var groupTitle = key == null
                            ? title
                            : Localization.Get(key);
                        var text = Localization.Get(group.value ? "icon.open" : "icon.collapsed") + " " + groupTitle;

                        MixedText.SetFoldoutText(group, text);
                        _listText.SetText(label, text);
                        label.tooltip = Icons.PlainText(groupTitle);
                    };

                    _groupRefresh.Add(refresh);
                    refresh();
                    EventCallback<ChangeEvent<bool>> change = evt =>
                    {
                        if (evt.target == group)
                        {
                            refresh();
                        }
                    };

                    group.RegisterValueChangedCallback(change);
                    _groupUnbind.Add(() => group.UnregisterValueChangedCallback(change));
                }

                Select(null);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void Bind(MacroSystem system)
        {
            _system = system;
            _contextMenu.BindMacros(system);
            system.e_onChanged += Changed;
        }

        /// <summary> 切换时保留每个宏的草稿内容. </summary>
        internal void SetVisible(bool visible)
        {
            _visible = visible;
            _layout.SetVisible(visible);
            if (!visible) _contextMenu.Close();
            if (visible)
            {
                _system?.RequestCommands();
            }
        }

        internal void RefreshLanguage()
        {
            foreach (var refresh in _groupRefresh)
            {
                refresh();
            }

            _help.RefreshLanguage();
            _validateDirty = true;
        }

        /// <summary> 仅可见时刷新列表和校验, 不执行编辑器中的命令. </summary>
        internal void Tick()
        {
            if (!_visible || _system == null) return;

            if (_listDirty)
            {
                RebuildList();
            }

            if (_validateDirty)
            {
                _errors = _selected == null
                    ? new List<MacroDiagnostic>()
                    : _system.Validate(_selected);
                _diagnostics.text = _selected == null
                    ? Localization.Get("ui.MacroPanel.Tick")
                    : _errors.Count == 0
                        ? Localization.Get("ui.MacroPanel.Tick.2")
                        : string.Join("\n", _errors);
                _diagnostics.EnableInClassList("macro-error", _errors.Count > 0);
                _highlight.SetDiagnostics(_errors);
                _name.EnableInClassList("macro-invalid-field", _errors.Any(error => error.Line == 0 && string.IsNullOrWhiteSpace(_name.value)));
                _validateDirty = false;
            }

            _layout.Tick();
            _listText.Tick();
            _highlight.Tick();
            _save.SetEnabled(_selected != null && !_selected.IsBuiltIn && _errors.Count == 0);
            _run.SetEnabled(_selected != null && _errors.Count == 0 && _system.RunningId == null);
            _stop.SetEnabled(_system.RunningId != null);
            _status.text = _system.Status + (_selected != null && _modified.Contains(_selected.Id)
                ? Localization.Get("ui.MacroPanel.Tick.3")
                : string.Empty);
        }

        public void Dispose()
        {
            if (_system != null)
            {
                _system.e_onChanged -= Changed;
            }

            _layout?.Dispose();
            _help?.Dispose();
            _highlight?.Dispose();
            foreach (var unbind in _rowUnbind)
            {
                unbind();
            }

            _listText.Dispose();
            _contextMenu?.Dispose();
            foreach (var unbind in _groupUnbind)
            {
                unbind();
            }

            _name.UnregisterValueChangedCallback(Edit);
            _description.UnregisterValueChangedCallback(Edit);
            _body.UnregisterValueChangedCallback(Edit);
            _diagnostics.UnregisterCallback<PointerDownEvent>(LocateError);
            _create.clicked -= Create;
            _copy.clicked -= Copy;
            _save.clicked -= Save;
            _delete.clicked -= Delete;
            _format.clicked -= Format;
            _run.clicked -= Run;
            _stop.clicked -= Stop;
        }

        // 库变化不会覆盖正在编辑的副本.
        private void Changed() => _listDirty = true;

        private void RebuildList()
        {
            _contextMenu.Close();
            foreach (var unbind in _rowUnbind)
            {
                unbind();
            }

            _rowUnbind.Clear();
            _customList.Clear();
            _builtInList.Clear();
            foreach (var saved in _system.Macros.Where(macro => !macro.IsBuiltIn))
            {
                if (_drafts.ContainsKey(saved.Id))
                {
                    continue;
                }

                var draft = new Macro(saved.ToSource())
                { Id = saved.Id };

                _drafts.Add(saved.Id, draft);
                _savedSnapshots[saved.Id] = Snapshot(draft);
            }

            foreach (var macro in _drafts.Values.OrderBy(macro => macro.name, StringComparer.OrdinalIgnoreCase))
            {
                AddRow(_customList, macro);
            }

            foreach (var macro in _system.Macros.Where(macro => macro.IsBuiltIn)
                .OrderBy(macro => macro.name, StringComparer.OrdinalIgnoreCase))
            {
                AddRow(_builtInList, macro);
            }

            _listDirty = false;
        }

        private void AddRow(VisualElement parent, Macro macro)
        {
            var button = new Button
            { text = (_modified.Contains(macro.Id)
                ? "*"
                : string.Empty) + macro.name, tooltip = macro.name + "\n" + macro.desc, enableRichText = false };

            button.AddToClassList("macro-library-button");
            _listText.Track(button);
            _contextMenu.AttachMacro(button, () => macro);
            button.EnableInClassList("selected", _selected?.Id == macro.Id);
            Action click = () => Select(macro);

            button.clicked += click;
            _rowUnbind.Add(() =>
            {
                button.clicked -= click;
                _contextMenu.Detach(button);
                _listText.Untrack(button);
            });
            parent.Add(button);
            TextOpacity.Track(button);
        }

        // 使用无通知赋值, 切换宏不触发脏标记.
        private void Select(Macro macro)
        {
            _selected = macro;
            _name.SetValueWithoutNotify(macro?.name ?? string.Empty);
            _description.SetValueWithoutNotify(macro?.desc ?? string.Empty);
            _body.SetValueWithoutNotify(macro?.macro ?? string.Empty);
            var readOnly = macro == null || macro.IsBuiltIn;

            _name.isReadOnly = readOnly;
            _description.isReadOnly = readOnly;
            _body.isReadOnly = readOnly;
            _format.SetEnabled(!readOnly);
            _delete.SetEnabled(!readOnly);
            _copy.SetEnabled(macro != null);
            _listDirty = true;
            _validateDirty = true;
            _save.SetEnabled(false);
            _run.SetEnabled(false);
        }

        // 立即保存草稿字段, 即使关闭窗口也不会丢失本次会话内容.
        private void Edit(ChangeEvent<string> evt)
        {
            if (_selected == null || _selected.IsBuiltIn) return;

            _selected.name = _name.value;
            _selected.desc = _description.value;
            _selected.macro = _body.value;
            UpdateModified(_selected);
            _listDirty = true;
            _validateDirty = true;
            _save.SetEnabled(false);
            _run.SetEnabled(false);
        }

        private void Create() => AddDraft(Localization.Get("ui.MacroPanel.Create"), string.Empty, string.Empty);

        private void Copy()
        {
            if (_selected != null)
            {
                AddDraft(_selected.name + Localization.Get("ui.MacroPanel.Copy"), _selected.desc, _selected.macro);
            }
        }

        private void UpdateModified(Macro macro)
        {
            var modified = !macro.IsBuiltIn && (!_savedSnapshots.TryGetValue(macro.Id, out var saved) || Snapshot(macro) != saved);

            if (modified)
            {
                _modified.Add(macro.Id);
            }
            else
            {
                _modified.Remove(macro.Id);
            }
        }

        // 保存独立的字段值, 不与可变的草稿对象共享引用状态.
        private static (string name, string description, string body) Snapshot(Macro macro) => (macro.name ?? string.Empty, macro.desc ?? string.Empty, macro.macro ?? string.Empty);

        private void AddDraft(string name, string desc, string body)
        {
            var macro = new Macro(Macro.Compose(name, desc, body))
            { Id = Guid.NewGuid()
                .ToString("N") };

            _drafts.Add(macro.Id, macro);
            _modified.Add(macro.Id);
            Select(macro);
        }

        private void Save()
        {
            if (_selected == null) return;

            if (!_system.Save(_selected, out var error))
            {
                _diagnostics.text = error;
                return;
            }

            _savedSnapshots[_selected.Id] = Snapshot(_selected);
            UpdateModified(_selected);
            _listDirty = true;
        }

        private void Delete()
        {
            if (_selected == null || _selected.IsBuiltIn) return;

            if (!_system.Delete(_selected, out var error))
            {
                _diagnostics.text = error;
                return;
            }

            _drafts.Remove(_selected.Id);
            _modified.Remove(_selected.Id);
            _savedSnapshots.Remove(_selected.Id);
            Select(null);
        }

        // 格式不完整时保留原文并显示原因.
        private void Format()
        {
            try
            {
                _body.value = _system.Format(_body.value);
            }
            catch (Exception exception)
            {
                _diagnostics.text = exception.Message;
            }
        }

        private void Run()
        {
            if (_selected != null)
            {
                _system.Run(_selected);
            }
        }

        private void Stop() => _system?.Stop(); // 仅停止后续调度.

        private void LocateError(PointerDownEvent evt)
        {
            var error = _errors.FirstOrDefault();

            if (error == null) return;

            if (error.Line <= 0)
            {
                _name.Focus();
                return;
            }

            var lines = (_body.value ?? string.Empty).Split('\n');
            var index = Math.Min(lines.Length - 1, error.Line - 1);
            var offset = lines.Take(index)
                .Sum(line => line.Length + 1);

            _body.Focus();
            _body.SelectRange(offset, offset + lines[index].Length);
        }
    }
}
