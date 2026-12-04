using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> Options 与浮标弹窗共用的日志, 监控和快捷槽设置绑定. </summary>
    public sealed class FloatingSettingsControls : IDisposable
    {
        private readonly WindowSettings _settings;

        private readonly Toggle _togShowLogs;

        private readonly SliderInt _count;

        private readonly SliderInt _background;

        private readonly SliderInt _text;

        private readonly SliderInt _monitorBackground;

        private readonly SliderInt _frameTimeBaseline;

        private readonly Button[] _btnClearShortcuts = new Button[Config.FLOATING_MACRO_SHORTCUT_COUNT];

        private readonly string _countTitle; // 保留 UXML 中可编辑的滑动条标题.

        private readonly string _backgroundTitle;

        private readonly string _textTitle;

        private readonly string _countKey;

        private readonly string _backgroundKey;

        private readonly string _textKey;

        private readonly List<Action> _unbind = new();

        private readonly List<(Toggle toggle, FloatingFrameMetrics metric)> _frameToggles = new();

        private readonly TextDisplay _labels = new(); // 只省略字段标题, 保留设置值与标题原文.

        /// <summary> 按前缀连接 UXML 控件, 避免弹窗与 Options 控件同名. </summary>
        public FloatingSettingsControls(VisualElement root, WindowSettings settings, string prefix)
        {
            _settings = settings;
            _togShowLogs = View.Require<Toggle>(root, prefix + "ShowLogs");
            _count = View.Require<SliderInt>(root, prefix + "LogLines");
            _background = View.Require<SliderInt>(root, prefix + "BackgroundOpacity");
            _text = View.Require<SliderInt>(root, prefix + "TextOpacity");
            _count.lowValue = Config.MIN_FLOATING_LOG_COUNT;
            _count.highValue = Config.MAX_FLOATING_LOG_COUNT;
            _background.lowValue = _text.lowValue = Config.MIN_PERCENTAGE;
            _background.highValue = _text.highValue = Config.MAX_PERCENTAGE;
            _countKey = LocalizedBindings.TextKey(_count.labelElement);
            _backgroundKey = LocalizedBindings.TextKey(_background.labelElement);
            _textKey = LocalizedBindings.TextKey(_text.labelElement);
            _countTitle = SettingTitle(_count.label);
            _backgroundTitle = SettingTitle(_background.label);
            _textTitle = SettingTitle(_text.label);
            _labels.Track(_togShowLogs.labelElement);
            _labels.Track(_count.labelElement);
            _labels.Track(_background.labelElement);
            _labels.Track(_text.labelElement);
            EventCallback<ChangeEvent<bool>> changed = evt => _settings.ShowLatestLogs = evt.newValue;

            _togShowLogs.RegisterValueChangedCallback(changed);
            _unbind.Add(() => _togShowLogs.UnregisterValueChangedCallback(changed));
            var realtimeFps = root.Q<Toggle>("floatingRealtimeFps");

            if (realtimeFps != null)
            {
                BindFrameMetric(realtimeFps, FloatingFrameMetrics.RealtimeFps);
                BindFrameMetric(View.Require<Toggle>(root, "floatingAverageFps"), FloatingFrameMetrics.AverageFps);
                BindFrameMetric(View.Require<Toggle>(root, "floatingLowFps"), FloatingFrameMetrics.LowFps);
                BindFrameMetric(View.Require<Toggle>(root, "floatingFrameTimeGraphToggle"), FloatingFrameMetrics.FrameTimeGraph);
                _monitorBackground = View.Require<SliderInt>(root, "floatingMonitorBackgroundOpacity");
                _monitorBackground.lowValue = Config.MIN_PERCENTAGE;
                _monitorBackground.highValue = Config.MAX_PERCENTAGE;
                _labels.Track(_monitorBackground.labelElement);
                BindInteger(_monitorBackground, value => _settings.MonitorBackgroundOpacity = value / (float)Config.MAX_PERCENTAGE);
                _frameTimeBaseline = View.Require<SliderInt>(root, "floatingFrameTimeBaseline");
                _frameTimeBaseline.lowValue = 0;
                _frameTimeBaseline.highValue = Config.FloatingFrameTimeBaselineOptions.Count - 1;
                _labels.Track(_frameTimeBaseline.labelElement);
                BindInteger(_frameTimeBaseline, index => _settings.FrameTimeBaselineFps = Config.FloatingFrameTimeBaselineOptions[index]);
            }

            BindShortcutActions(root, prefix);
            BindInteger(_count, value => _settings.LogLineCount = value);
            BindInteger(_background, value => _settings.BackgroundOpacity = Mathf.Clamp(value, Config.MIN_PERCENTAGE, Config.MAX_PERCENTAGE) / (float)Config.MAX_PERCENTAGE);
            BindInteger(_text, value => _settings.TextOpacity = Mathf.Clamp(value, Config.MIN_PERCENTAGE, Config.MAX_PERCENTAGE) / (float)Config.MAX_PERCENTAGE);
            _settings.e_onChanged += Refresh;
            Refresh();
        }

        public void Dispose()
        {
            _settings.e_onChanged -= Refresh;
            foreach (var unbind in _unbind)
            {
                unbind();
            }

            _unbind.Clear();
            _labels.Dispose();
        }

        internal void Tick() => _labels.Tick();

        internal void RefreshLanguage() => Refresh();

        // 使用无通知同步, 不因配置刷新再次写入 JSON.
        private void Refresh()
        {
            _togShowLogs.SetValueWithoutNotify(_settings.ShowLatestLogs);
            var metrics = _settings.FrameMetrics;

            foreach (var (toggle, metric) in _frameToggles)
            {
                toggle.SetValueWithoutNotify((metrics & metric) != 0);
            }

            _count.SetValueWithoutNotify(_settings.LogLineCount);
            _background.SetValueWithoutNotify(Mathf.RoundToInt(_settings.BackgroundOpacity * Config.MAX_PERCENTAGE));
            _text.SetValueWithoutNotify(Mathf.RoundToInt(_settings.TextOpacity * Config.MAX_PERCENTAGE));
            _labels.SetText(_count.labelElement, Localization.Format("setting.value", ("name", (object)Title(_countKey, _countTitle)), ("value", (object)_count.value)));
            _labels.SetText(_background.labelElement, Localization.Format("setting.percentValue", ("name", (object)Title(_backgroundKey, _backgroundTitle)), ("value", (object)_background.value)));
            _labels.SetText(_text.labelElement, Localization.Format("setting.percentValue", ("name", (object)Title(_textKey, _textTitle)), ("value", (object)_text.value)));
            _count.SetEnabled(_settings.ShowLatestLogs);
            _background.SetEnabled(_settings.ShowLatestLogs);
            _text.SetEnabled(_settings.ShowLatestLogs);
            if (_monitorBackground != null)
            {
                var opacity = Mathf.RoundToInt(_settings.MonitorBackgroundOpacity * Config.MAX_PERCENTAGE);
                var title = Localization.Get("floating.frameMonitor.backgroundOpacity");

                _monitorBackground.SetValueWithoutNotify(opacity);
                _labels.SetText(_monitorBackground.labelElement, Localization.Format("setting.percentValue", ("name", (object)title), ("value", (object)opacity)));

                var baseline = _settings.FrameTimeBaselineFps;
                var baselineTitle = Localization.Get("floating.frameMonitor.baseline");

                _frameTimeBaseline.SetValueWithoutNotify(Config.FloatingFrameTimeBaselineOptions.IndexOf(baseline));
                _labels.SetText(_frameTimeBaseline.labelElement, Localization.Format("setting.value", ("name", (object)baselineTitle), ("value", (object)$"{baseline} FPS")));
            }
        }

        // 仅保留标题, 兼容旧范围文字与 UXML 中的初始显示值.
        private static string SettingTitle(string label)
        {
            var title = (label ?? string.Empty).Split(':', '：')[0].Trim();

            return Regex.Replace(title, @"\s*[\(（]\s*\d+\s*[-~～]\s*\d+\s*[\)）]\s*$", string.Empty)
                .TrimEnd();
        }

        private static string Title(string key, string fallback) => key == null
            ? fallback
            : SettingTitle(Localization.Get(key));

        // 两处入口复用同一清空逻辑, Config 保存后同步浮标按钮和空槽状态.
        private void BindShortcutActions(VisualElement root, string prefix)
        {
            _labels.Track(View.Require<Label>(root, prefix + "ShortcutActionsLabel"));
            for (var index = 0; index < _btnClearShortcuts.Length; index++)
            {
                var slot = index;
                var btnClearShortcut = View.Require<Button>(root, prefix + "ClearShortcut" + (slot + 1));
                Action clear = () => Config.SetFloatingMacroShortcut(slot, string.Empty);

                _btnClearShortcuts[index] = btnClearShortcut;
                btnClearShortcut.clicked += clear;
                _unbind.Add(() => btnClearShortcut.clicked -= clear);
            }

            Config.e_onChanged += RefreshShortcuts;
            _unbind.Add(() => Config.e_onChanged -= RefreshShortcuts);
            RefreshShortcuts();
        }

        private void RefreshShortcuts()
        {
            for (var index = 0; index < _btnClearShortcuts.Length; index++)
            {
                _btnClearShortcuts[index].SetEnabled(!string.IsNullOrEmpty(Config.GetFloatingMacroShortcutId(index)));
            }
        }

        private void BindFrameMetric(Toggle toggle, FloatingFrameMetrics metric)
        {
            EventCallback<ChangeEvent<bool>> changed = evt =>
            {
                var metrics = _settings.FrameMetrics;

                _settings.FrameMetrics = evt.newValue ? metrics | metric : metrics & ~metric;
            };

            _frameToggles.Add((toggle, metric));
            _labels.Track(toggle.labelElement);
            toggle.RegisterValueChangedCallback(changed);
            _unbind.Add(() => toggle.UnregisterValueChangedCallback(changed));
        }

        private void BindInteger(SliderInt field, Action<int> setter)
        {
            EventCallback<ChangeEvent<int>> changed = evt =>
            {
                setter(evt.newValue);
                Refresh();
            };

            field.RegisterValueChangedCallback(changed);
            _unbind.Add(() => field.UnregisterValueChangedCallback(changed));
        }
    }
}
