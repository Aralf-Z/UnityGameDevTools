using UnityEngine;

namespace Sanmon.GameDevTools.GameUI
{
    public sealed partial class View
    {
        private (KeyCode key, ShortcutModifier modifier, bool minimize)? _shortcutSettings; // 无关配置保存不重复更新帮助.

        // 所有显示订阅随窗口解除, 不延长旧窗口的生命周期.
        private void InitializeLocalization()
        {
            Localization.e_onChanged += RefreshLanguage;
            _unbind.Add(() => Localization.e_onChanged -= RefreshLanguage);
            Config.e_onChanged += RefreshShortcutSettings;
            _unbind.Add(() => Config.e_onChanged -= RefreshShortcutSettings);
            RefreshShortcutSettings();
        }

        private void RefreshLanguage()
        {
            _renderer.RefreshLanguage();
            _cheats.RefreshLanguage();
            _macros?.RefreshLanguage();
            RefreshMacroFailure();
            _options.RefreshLanguage();
            _cheatLogs.RefreshLanguage();
            _windowController.RefreshLanguage();
            _help.RefreshLanguage();
        }

        private void RefreshShortcutSettings()
        {
            if (_disposed) return;

            var snapshot = (Config.KeyCode, Config.KeyModifier, Config.MinimizeOnShortcut);

            if (_shortcutSettings.HasValue && _shortcutSettings.Value == snapshot) return;

            var refreshHelp = _shortcutSettings.HasValue;

            _shortcutSettings = snapshot;
            if (refreshHelp)
            {
                _help.RefreshLanguage();
            }
        }
    }
}
