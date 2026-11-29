using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 分帧准备外观资源, 就绪后原位提交, 不重建控件或业务状态. </summary>
    public sealed class AppearanceController : IDisposable
    {
        public bool IsChanging { get; private set; }

        /// <summary> 切换开始, 完成或失败时通知选择控件. </summary>
        public event Action<bool> e_onChanging;

        private readonly VisualElement _root;

        private readonly PanelSettings _panel; // 当前窗口独占的主题设置, 不创建新面板.

        private IEnumerator _preparation; // 只在主线程逐帧推进资源请求.

        private object _waiting; // 等待当前异步请求完成, 不阻塞主线程.

        private AppearanceResources _prepared;

        private LanguagePack _preparedLanguage;

        private string _fontToSave;

        private string _registeredFontToRestore;

        private int _settleFrame = -1;

        private bool _disposed;

        internal AppearanceController(VisualElement root, PanelSettings panel)
        {
            _root = root;
            _panel = panel;
        }

        internal bool RequestUIStyle(string path) => Request(path, Factory.ActiveFont);

        internal bool RequestFont(string path)
        {
            if (_disposed || IsChanging) return false;

            var selected = Factory.ResolveFontPath(path);
            if (Config.IsExternalFont(path) && selected != path) return false;

            if (selected != Factory.ActiveFont) return Request(Factory.ActiveUIStyle, selected, selected);

            if (Config.UIFont == selected) return false;

            Config.UIFont = selected;
            Config.Save();
            return true;
        }

        internal void RestoreRegisteredFont(string key)
        {
            if (Config.UIFont == key && Factory.ActiveFont != key)
            {
                _registeredFontToRestore = key;
            }
        }

        internal bool RequestLanguage(string code)
        {
            if (_disposed || IsChanging) return false;

            code = Localization.Resolve(code);
            if (code == Localization.ActiveLanguage) return false;

            _preparedLanguage = null;
            _preparation = Localization.PrepareAsync(code, pack => _preparedLanguage = pack);
            IsChanging = true;
            e_onChanging?.Invoke(true);
            return true;
        }

        internal void Tick()
        {
            if (_disposed) return;

            if (!IsChanging && _registeredFontToRestore != null)
            {
                var key = _registeredFontToRestore;

                _registeredFontToRestore = null;
                if (Config.UIFont == key)
                {
                    Request(Factory.ActiveUIStyle, key);
                }
            }

            if (!IsChanging) return;

            if (_settleFrame >= 0)
            {
                if (Time.frameCount >= _settleFrame)
                {
                    Finish();
                }

                return;
            }

            var committed = false;

            try
            {
                if (_waiting is AsyncOperation operation && !operation.isDone) return;

                if (_preparation.MoveNext())
                {
                    _waiting = _preparation.Current;
                    return;
                }

                (_preparation as IDisposable)?.Dispose();
                _preparation = null;
                _waiting = null;
                if (_preparedLanguage != null)
                {
                    Localization.Commit(_preparedLanguage);
                    Config.UILanguage = Localization.ActiveLanguage;
                }
                else
                {
                    if (_prepared == null)
                    {
                        throw new InvalidOperationException(Localization.Get("ui.AppearanceController.Tick"));
                    }

                    Factory.CommitAppearance(_prepared, _root, _panel);
                }

                committed = true;
                _prepared = null;
                _preparedLanguage = null;
                Config.UIStyle = Factory.ActiveUIStyle;
                if (_fontToSave == Factory.ActiveFont || !Config.IsExternalFont(Config.UIFont))
                {
                    Config.UIFont = Factory.ActiveFont;
                }

                Config.Save();
                _settleFrame = Time.frameCount + 2;
            }
            catch (Exception exception)
            {
                Finish();
                var message = committed
                    ? Localization.Get("localization.switch.saved_failed")
                    : Localization.Get("localization.switch.failed");

                Debug.LogWarning($"[GameDevTools] {message} {exception.GetBaseException().Message}");
            }
        }

        /// <summary> 丢弃未提交结果, 不允许异步请求在界面销毁后修改外观. </summary>
        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            Finish();
            e_onChanging = null;
        }

        private bool Request(string style, string font, string fontToSave = null)
        {
            if (_disposed || IsChanging) return false;

            style = Factory.ResolveUIStylePath(style);
            font = Factory.ResolveFontPath(font);
            if (style == Factory.ActiveUIStyle && font == Factory.ActiveFont) return false;

            _prepared = null;
            _preparedLanguage = null;
            _waiting = null;
            _fontToSave = fontToSave;
            _settleFrame = -1;
            _preparation = Factory.PrepareAppearance(style, font, resources => _prepared = resources);
            IsChanging = true;
            e_onChanging?.Invoke(true);
            return true;
        }

        // 成功, 取消和失败都对称释放准备状态与按钮锁.
        private void Finish()
        {
            (_preparation as IDisposable)?.Dispose();
            _preparation = null;
            _prepared = null;
            _preparedLanguage = null;
            _waiting = null;
            _fontToSave = null;
            _settleFrame = -1;
            var notify = IsChanging;

            IsChanging = false;
            if (notify)
            {
                e_onChanging?.Invoke(false);
            }
        }
    }
}
