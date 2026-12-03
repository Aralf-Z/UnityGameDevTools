using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 三处搜索共用的历史入口, 从历史按钮向搜索框展开并保留十项视口. </summary>
    internal sealed class SearchHistoryPopup : IDisposable
    {
        internal bool IsOpen => _popup.IsOpen;

        private readonly DropdownPopup _popup;

        private readonly Action<string> _select; // 仅填入搜索词, 不执行命令.

        internal SearchHistoryPopup(TextField field, Button trigger, Action<string> select, float widthRatio = 1f)
        {
            _popup = new DropdownPopup(trigger, field, Config.SEARCH_HISTORY_VISIBLE_ITEMS, true, widthRatio);
            _select = select;
        }

        internal void Show(IReadOnlyList<string> history)
        {
            var choices = new List<string>(history);

            _popup.Show(choices, index => _select(choices[index]), Localization.Get("ui.SearchHistoryPopup.Show"));
        }

        internal void Close(bool restoreFocus = false) => _popup.Close(restoreFocus);

        public void Dispose() => _popup.Dispose();

        /// <summary> 搜索历史从按钮左侧向右展开, 空间不足时裁减宽度并保留十项视口. </summary>
        internal static Rect CalculateBounds(Rect viewport, Rect anchor, float preferredWidth, int count) => DropdownPopup.CalculateBounds(viewport, anchor, preferredWidth, count, 10, true);
    }
}
