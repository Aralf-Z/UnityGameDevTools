using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    public sealed partial class View
    {
        private MacroSystem _macroSystem;

        private bool _macroAttempted;

        private Label _macroFailure; // 错误仅显示在 Macro 页, 不阻塞其他页签.

        private string _macroFailureReason; // 完整异常交给日志, 面板仅显示简短原因.

        /// <summary> 工具打开或最小化时执行快捷宏, 输入文字和显示帮助时暂停响应. </summary>
        internal void HandleMacroShortcuts()
        {
            if (_disposed || !_isOpen || _appearance.IsChanging || _help.BlocksInputThisFrame || _macroSystem == null || _macroSystem.RunningId != null) return;

            if (!IsMinimized)
            {
                for (var focus = _desktop.panel?.focusController.focusedElement as VisualElement; focus != null; focus = focus.parent)
                {
                    if (focus.ClassListContains(TextInputBaseField<string>.ussClassName)) return;
                }
            }

            for (var slot = 0; slot < Config.FLOATING_MACRO_SHORTCUT_COUNT; slot++)
            {
                var id = Config.GetFloatingMacroShortcutId(slot);

                if (Macro.IsBuiltInId(id) && !_macroSystem.IsReady) _macroSystem.RequestCommands();

                if (!ToolShortcut.WasPressed(Config.GetMacroShortcutKey(slot))) continue;

                var macro = _macroSystem.Macros.FirstOrDefault(value => value.Id == id);

                if (macro == null) continue;

                _macroSystem.Run(macro);
                return;
            }
        }

        // 原生编辑器仅在首次进入 Macro 时建立, 失败的构造由面板自身清理.
        private void InitializeMacroPanel()
        {
            _macroAttempted = true;
            var page = _pages["macro"];
            var content = page.Q<VisualElement>("macroContent");
            MacroPanel candidate = null;

            try
            {
                candidate = new MacroPanel(page);
                candidate.Bind(_macroSystem);
                _macros = candidate;
                _macroFailureReason = null;
                _macroFailure?.AddToClassList("is-hidden");
                content?.RemoveFromClassList("is-hidden");
                TextOpacity.Track(page);
            }
            catch (Exception exception)
            {
                try
                {
                    candidate?.Dispose();
                }
                catch (Exception cleanup)
                {
                    Debug.Log($"[GameDevTools] Macro 初始化清理失败.\n{cleanup}");
                }

                _macros = null;
                _macroFailureReason = exception.Message;
                content?.AddToClassList("is-hidden");
                if (_macroFailure == null)
                {
                    _macroFailure = new Label
                    { enableRichText = false };
                    _macroFailure.AddToClassList("macro-initialization-error");
                    _macroFailure.AddToClassList("macro-error");
                    page.Add(_macroFailure);
                    TextOpacity.Track(_macroFailure);
                }

                RefreshMacroFailure();
                _macroFailure.RemoveFromClassList("is-hidden");
                Debug.Log($"[GameDevTools] Macro 页面初始化失败, 阶段: 编辑器控件与服务绑定. 其他页面继续可用, 再次进入 Macro 将重试.\n{exception}");
            }
        }

        private void RefreshMacroFailure()
        {
            if (_macroFailureReason != null && _macroFailure != null)
            {
                _macroFailure.text = Localization.Format("macro.editor.initializationFailed", ("reason", (object)_macroFailureReason));
            }
        }
    }
}
