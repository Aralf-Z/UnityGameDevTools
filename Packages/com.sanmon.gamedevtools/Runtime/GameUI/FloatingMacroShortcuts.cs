using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 最小化浮标上方的内置宏及已保存自定义宏入口. </summary>
    internal sealed class FloatingMacroShortcuts : IDisposable
    {
        private const float ROW_HEIGHT = 30f;

        private const float GAP = 4f;

        internal event Action e_onLayoutChanged;

        internal float SpaceAbove => _count * (ROW_HEIGHT + GAP);

        private readonly VisualElement _root;

        private readonly Button[] _btnShortcuts;

        private readonly Macro[] _macros = new Macro[Config.FLOATING_MACRO_SHORTCUT_COUNT];

        private readonly Action[] _clicks = new Action[Config.FLOATING_MACRO_SHORTCUT_COUNT];

        private readonly TextDisplay _text = new();

        private MacroSystem _system;

        private Rect _icon;

        private int _count;

        private bool _visible;

        internal FloatingMacroShortcuts(VisualElement root)
        {
            _root = View.Require<VisualElement>(root, "floatingMacroShortcuts");
            _btnShortcuts = new[] { View.Require<Button>(_root, "floatingMacroShortcut1"), View.Require<Button>(_root, "floatingMacroShortcut2") };
            for (var index = 0; index < _btnShortcuts.Length; index++)
            {
                var slot = index;

                _clicks[index] = () => Run(slot);
                _btnShortcuts[index].clicked += _clicks[index];
                _btnShortcuts[index].enableRichText = false;
                _btnShortcuts[index].parseEscapeSequences = false;
                _btnShortcuts[index].style.height = ROW_HEIGHT;
                _text.Track(_btnShortcuts[index]);
            }

            Config.e_onChanged += Refresh;
            Localization.e_onChanged += Refresh;
            Refresh();
        }

        internal void Bind(MacroSystem system)
        {
            if (_system == system) return;

            Unbind();
            _system = system;
            _system.e_onChanged += Refresh;
            _system.e_onStatusChanged += RefreshState;
            Refresh();
        }

        internal void SetVisible(bool visible)
        {
            _visible = visible;

            // 内置快捷宏独立于 Cheat/Macro 页加载, 快速最小化也要启动共享命令收集.
            if (visible && _system != null && !_system.IsReady)
            {
                var hasBuiltIn = Enumerable.Range(0, _btnShortcuts.Length)
                    .Any(slot => Macro.IsBuiltInId(Config.GetFloatingMacroShortcutId(slot)));

                if (hasBuiltIn)
                {
                    _system.RequestCommands();
                }
            }

            _root.EnableInClassList("is-hidden", !_visible || _count == 0);
        }

        internal void Layout(Rect icon)
        {
            _icon = icon;
            _root.style.width = icon.width;
            _root.style.height = Mathf.Max(0f, SpaceAbove - GAP);
            _root.style.translate = new Translate(icon.x, icon.y - SpaceAbove, 0f);
        }

        internal void Tick() => _text.Tick();

        public void Dispose()
        {
            Unbind();
            Config.e_onChanged -= Refresh;
            Localization.e_onChanged -= Refresh;
            for (var index = 0; index < _btnShortcuts.Length; index++) _btnShortcuts[index].clicked -= _clicks[index];

            _text.Dispose();
            _root.AddToClassList("is-hidden");
            e_onLayoutChanged = null;
        }

        private void Unbind()
        {
            if (_system == null) return;

            _system.e_onChanged -= Refresh;
            _system.e_onStatusChanged -= RefreshState;
            _system = null;
        }

        private void Refresh()
        {
            var count = 0;
            for (var index = 0; index < _btnShortcuts.Length; index++)
            {
                var id = Config.GetFloatingMacroShortcutId(index);
                var macro = _system?.Macros.FirstOrDefault(value => value.Id == id);

                _macros[index] = macro;
                _btnShortcuts[index].EnableInClassList("is-hidden", macro == null);
                _text.SetText(_btnShortcuts[index], macro?.name ?? string.Empty);
                _btnShortcuts[index].tooltip = macro == null ? string.Empty : Localization.Format("macro.shortcut.run", ("slot", index + 1), ("name", macro.name));
                if (macro != null) count++;
            }

            var changed = _count != count;
            _count = count;
            _btnShortcuts[0].style.marginBottom = count == 2 ? GAP : 0f;
            SetVisible(_visible);
            RefreshState();
            Layout(_icon);
            if (changed) e_onLayoutChanged?.Invoke();
        }

        private void RefreshState()
        {
            for (var index = 0; index < _btnShortcuts.Length; index++)
            {
                _btnShortcuts[index].SetEnabled(_macros[index] != null && _system?.RunningId == null);
            }
        }

        private void Run(int slot)
        {
            var id = Config.GetFloatingMacroShortcutId(slot);
            var macro = _system?.Macros.FirstOrDefault(value => value.Id == id);

            if (macro != null) _system.Run(macro);
        }
    }
}
