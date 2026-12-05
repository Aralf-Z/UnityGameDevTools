using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 搜索和命令输入共用的历史下拉列表, 选择回填与删除互不触发. </summary>
    internal sealed class SearchHistoryPopup : IDisposable
    {
        private const int INPUT_HISTORY_VISIBLE_ITEMS = 5;

        internal bool IsOpen => _popup.IsOpen;

        private readonly DropdownPopup _popup;

        private readonly Action<string> _select; // 仅填入搜索词, 不执行命令.

        private readonly bool _showInputHistory;

        private List<string> _shown = new(); // 输入历史按最新在前展示, 删除时映射原始索引.

        internal SearchHistoryPopup(TextField field, Button trigger, Action<string> select, float widthRatio = 1f, bool showInputHistory = false)
        {
            var visibleItems = showInputHistory ? INPUT_HISTORY_VISIBLE_ITEMS : Config.SEARCH_HISTORY_VISIBLE_ITEMS;

            _popup = new DropdownPopup(trigger, field, visibleItems, true, widthRatio);
            _select = select;
            _showInputHistory = showInputHistory;
            Config.e_onChanged += Refresh;
            Config.e_onInputHistoryChanged += Refresh;
            Localization.e_onChanged += RefreshLanguage;
        }

        internal void Show()
        {
            _shown = GetChoices();
            _popup.Show(_shown, Select, EmptyMessage(), Remove, Clear);
        }

        internal void Close(bool restoreFocus = false) => _popup.Close(restoreFocus);

        public void Dispose()
        {
            Config.e_onChanged -= Refresh;
            Config.e_onInputHistoryChanged -= Refresh;
            Localization.e_onChanged -= RefreshLanguage;
            _popup.Dispose();
        }

        private List<string> GetChoices() => _showInputHistory
            ? Config.InputHistoryEntries.Reverse().ToList()
            : Config.CheatSearchHistory.ToList();

        private string EmptyMessage() => Localization.Get(_showInputHistory ? "history.input.empty" : "ui.SearchHistoryPopup.Show");

        private void Select(int index) => _select(_shown[index]);

        private void Remove(int index)
        {
            if (index < 0 || index >= _shown.Count) return;

            if (_showInputHistory)
            {
                Config.RemoveInputHistory(_shown.Count - 1 - index);
            }
            else
            {
                Config.RemoveCheatSearch(_shown[index]);
            }
        }

        private void Clear()
        {
            if (_showInputHistory)
            {
                Config.ClearInputHistory();
            }
            else
            {
                Config.ClearCheatSearchHistory();
            }
        }

        private void Refresh()
        {
            if (!IsOpen) return;

            var choices = GetChoices();

            if (_shown.SequenceEqual(choices)) return;

            _shown = choices;
            _popup.Refresh(_shown, EmptyMessage());
        }

        private void RefreshLanguage()
        {
            if (IsOpen)
            {
                _popup.Refresh(_shown, EmptyMessage());
            }
        }

        /// <summary> 搜索历史从按钮左侧向右展开, 空间不足时裁减宽度并保留十项视口. </summary>
        internal static Rect CalculateBounds(Rect viewport, Rect anchor, float preferredWidth, int count) => DropdownPopup.CalculateBounds(viewport, anchor, preferredWidth, count, Config.SEARCH_HISTORY_VISIBLE_ITEMS, true, 36f);
    }
}
