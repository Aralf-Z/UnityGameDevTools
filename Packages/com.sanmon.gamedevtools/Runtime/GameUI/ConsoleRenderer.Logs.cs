using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using RedSaw.CommandLineInterface;

namespace Sanmon.GameDevTools.GameUI
{
    public sealed partial class ConsoleRenderer
    {
        public IReadOnlyList<string> LatestLines => _buffer.Store.LatestLines;

        public int LogVersion => _buffer.Store.Version;

        public bool AcceptsStructuredLogs => true;

        /// <summary> 详情文本中的复制操作应保留原生行为. </summary>
        public bool IsLogDetailFocused => IsVisible && _details.IsTextFocused;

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

        private void BindLogControls(VisualElement root)
        {
            BindLogFilters(root);
            _configuredCollapse = Config.ConsoleCollapseLogs;
            SyncCollapse();
            _btnCollapse.clicked += ToggleCollapse;
            _togIcons.RegisterValueChangedCallback(OnIcons);
            _togTimestamps.RegisterValueChangedCallback(OnTimestamps);
            SyncPresentation();
            _btnNewLogs.clicked += ResetRange;
            Config.e_onChanged += OnSettingsChanged;
        }

        // 筛选按钮的顺序与 ConsoleLogFilter 中的位对应.
        private void BindLogFilters(VisualElement root)
        {
            var names = new[]
            { "Log", "Warning", "Error", "Dev" };

            for (var index = 0; index < names.Length; index++)
            {
                var filter = (ConsoleLogFilter)(1 << index);
                var button = _btnFilters[index] = View.Require<Button>(root, "consoleFilter" + names[index]);
                Action click = () =>
                {
                    _filter ^= filter;
                    ResetRange();
                };

                button.clicked += click;
                _unbind.Add(() => button.clicked -= click);
            }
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
            for (var index = 0; index < _btnFilters.Length; index++)
            {
                _btnFilters[index].EnableInClassList("selected", ((int)_filter & (1 << index)) != 0);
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
                _btnNewLogs.EnableInClassList("is-hidden", pending == 0);
                _btnNewLogs.text = Localization.Format("console.newLogs", ("count", (object)(pending)));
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

        // 仅更新类型图标, 保留筛选和历史范围.
        private void OnIcons(ChangeEvent<bool> evt)
        {
            Config.ConsoleShowLogIcons = evt.newValue;
            Config.Save();
        }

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

            if (_togIcons.value != icons)
            {
                _togIcons.SetValueWithoutNotify(icons);
            }

            if (_togTimestamps.value != timestamps)
            {
                _togTimestamps.SetValueWithoutNotify(timestamps);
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
    }
}
