using System;
using System.Linq;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    public sealed partial class OptionsPanel
    {
        private DropdownPopup _shortcutModifierMenu;

        private DropdownPopup _shortcutKeyMenu;

        private readonly DropdownPopup[] _macroShortcutKeyMenus = new DropdownPopup[Config.FLOATING_MACRO_SHORTCUT_COUNT];

        private void BindMacroShortcuts(VisualElement root)
        {
            _text.Track(View.Require<Label>(root, "floatingShortcutActionsLabel"));
            for (var index = 0; index < Config.FLOATING_MACRO_SHORTCUT_COUNT; index++)
            {
                var slot = index;
                var btnClear = View.Require<Button>(root, "floatingClearShortcut" + (slot + 1));
                Action clear = () => Config.SetFloatingMacroShortcut(slot, string.Empty);
                Action refresh = () => btnClear.SetEnabled(!string.IsNullOrEmpty(Config.GetFloatingMacroShortcutId(slot)));

                btnClear.clicked += clear;
                _unbind.Add(() => btnClear.clicked -= clear);
                _refresh.Add(refresh);
                refresh();
                BindMacroShortcutKey(root, slot);
            }
        }

        private void BindMacroShortcutKey(VisualElement root, int slot)
        {
            var btnKey = View.Require<Button>(root, "macroShortcutKey" + (slot + 1));
            var txtKey = View.Require<Label>(btnKey, "macroShortcutKeyName" + (slot + 1));

            _text.Track(btnKey.parent.Q<Label>(className: "unity-base-field__label"));
            txtKey.enableRichText = txtKey.parseEscapeSequences = false;
            _text.Track(txtKey);
            Action refresh = () => _text.SetText(txtKey, ToolShortcut.GetKeyOptionName(Config.GetMacroShortcutKey(slot)));
            Action choose = () => ChooseMacroShortcutKey(btnKey, slot);

            refresh();
            _refresh.Add(refresh);
            btnKey.clicked += choose;
            _unbind.Add(() => btnKey.clicked -= choose);
        }

        private void ChooseMacroShortcutKey(Button btnKey, int slot)
        {
            if (_appearance.IsChanging) return;

            if (_macroShortcutKeyMenus[slot]?.IsOpen == true)
            {
                _macroShortcutKeyMenus[slot].Close(true);
                return;
            }

            CloseSelectionMenus();
            _macroShortcutKeyMenus[slot] ??= new DropdownPopup(btnKey, btnKey, Config.SELECTOR_VISIBLE_ITEMS);
            _macroShortcutKeyMenus[slot].Show(ToolShortcut.Keys.Select(ToolShortcut.GetKeyOptionName).ToArray(), index =>
            {
                if (!_visible || _appearance.IsChanging) return;

                Config.SetMacroShortcutKey(slot, ToolShortcut.Keys[index]);
            }, isEnabled: index => Config.IsShortcutKeyAvailable(ToolShortcut.Keys[index], slot));
        }

        // 两个选择器构成一个开关键设置行, 不采集录制按键, 避免编辑时触发全局快捷键.
        private void BindShortcut(VisualElement root)
        {
            var modifier = View.Require<Button>(root, "shortcutModifier");
            var key = View.Require<Button>(root, "shortcutKey");
            var modifierTitle = View.Require<Label>(root, "shortcutModifierName");
            var keyTitle = View.Require<Label>(root, "shortcutKeyName");

            _text.Track(View.Require<Label>(root, "shortcutSettingLabel"));
            modifierTitle.enableRichText = keyTitle.enableRichText = false;
            modifierTitle.parseEscapeSequences = keyTitle.parseEscapeSequences = false;
            _text.Track(modifierTitle);
            _text.Track(keyTitle);
            Action refresh = () =>
            {
                _text.SetText(modifierTitle, Config.KeyModifier == ShortcutModifier.None ? Localization.Get("options.shortcut.none") : Config.KeyModifier.ToString());
                _text.SetText(keyTitle, ToolShortcut.GetKeyOptionName(Config.KeyCode));
            };

            refresh();
            _refresh.Add(refresh);
            Action chooseModifier = () =>
            {
                if (_appearance.IsChanging) return;

                if (_shortcutModifierMenu?.IsOpen == true)
                {
                    _shortcutModifierMenu.Close(true);
                    return;
                }

                CloseSelectionMenus();
                _shortcutModifierMenu ??= new DropdownPopup(modifier, modifier, Config.SELECTOR_VISIBLE_ITEMS);
                _shortcutModifierMenu.Show(new[] { Localization.Get("options.shortcut.none"), "Ctrl", "Alt", "Shift" }, index =>
                {
                    if (!_visible) return;

                    Config.KeyModifier = (ShortcutModifier)index;
                    _dirty = true;
                    Save();
                });
            };
            Action chooseKey = () =>
            {
                if (_appearance.IsChanging) return;

                if (_shortcutKeyMenu?.IsOpen == true)
                {
                    _shortcutKeyMenu.Close(true);
                    return;
                }

                CloseSelectionMenus();
                _shortcutKeyMenu ??= new DropdownPopup(key, key, Config.SELECTOR_VISIBLE_ITEMS);
                _shortcutKeyMenu.Show(ToolShortcut.Keys.Select(ToolShortcut.GetKeyOptionName).ToArray(), index =>
                {
                    if (!_visible) return;

                    Config.KeyCode = ToolShortcut.Keys[index];
                    _dirty = true;
                    Save();
                }, isEnabled: index => Config.IsShortcutKeyAvailable(ToolShortcut.Keys[index]));
            };

            modifier.clicked += chooseModifier;
            key.clicked += chooseKey;
            _unbind.Add(() => modifier.clicked -= chooseModifier);
            _unbind.Add(() => key.clicked -= chooseKey);
        }
    }
}
