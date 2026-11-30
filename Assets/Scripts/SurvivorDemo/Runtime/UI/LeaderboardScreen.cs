using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed class LeaderboardScreen : IDisposable
    {
        public bool IsOpen => _root.style.display != DisplayStyle.None;
        private readonly VisualElement _root;
        private readonly ScrollView _rows;
        private readonly Label _empty, _current;
        private readonly Button _close;
        private readonly Action _onClose;
        private VisualElement _returnFocus;

        public LeaderboardScreen(VisualElement parent, Action close)
        {
            var template = Resources.Load<VisualTreeAsset>("SurvivorDemo/Leaderboard");
            var styles = Resources.Load<StyleSheet>("SurvivorDemo/LeaderboardStyles");
            if (template == null || styles == null) throw new InvalidOperationException("Missing SurvivorDemo/Leaderboard UI resources.");
            var tree = template.CloneTree();
            _root = tree.Q("leaderboardScreen");
            _root.RemoveFromHierarchy();
            _root.styleSheets.Add(styles);
            parent.Add(_root);
            _rows = _root.Q<ScrollView>("leaderboardRows");
            _empty = _root.Q<Label>("leaderboardEmpty");
            _current = _root.Q<Label>("leaderboardCurrent");
            _close = _root.Q<Button>("closeLeaderboard");
            _onClose = close;
            _close.clicked += _onClose;
            Hide();
        }

        public void Open(IReadOnlyList<LeaderboardEntry> entries, Stats current, bool showCurrent)
        {
            _returnFocus = _root.panel?.focusController.focusedElement as VisualElement;
            _rows.Clear();
            _current.text = showCurrent ? "本局积分 " + current.Score.ToString("N0") + "    生存时间 " + FormatDuration(current.Elapsed) : "个人最佳成绩";
            for (var i = 0; i < entries.Count; i++)
            {
                var entry = entries[i];
                var row = new VisualElement { name = "leaderboardRow" + i };
                row.AddToClassList("leaderboard-row");
                if (i < 3) row.AddToClassList("leaderboard-podium");
                AddCell(row, (i + 1).ToString("00"), "leaderboard-rank");
                AddCell(row, entry.score.ToString("N0"), "leaderboard-score");
                AddCell(row, FormatDuration(entry.survivalSeconds), "leaderboard-duration");
                DateTime.TryParse(entry.recordedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var recordedAt);
                AddCell(row, recordedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm"), "leaderboard-date");
                _rows.Add(row);
            }
            _empty.style.display = entries.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _root.style.display = DisplayStyle.Flex;
            _rows.scrollOffset = Vector2.zero;
            _close.Focus();
        }

        private static void AddCell(VisualElement row, string value, string styleClass)
        {
            var label = new Label(value);
            label.AddToClassList(styleClass);
            row.Add(label);
        }

        public static string FormatDuration(double seconds)
        {
            if (double.IsNaN(seconds) || double.IsInfinity(seconds)) return "00:00";
            var total = (long)Math.Min(long.MaxValue, Math.Floor(Math.Max(0, seconds)));
            return total >= 3600 ? (total / 3600).ToString("00") + ":" + (total / 60 % 60).ToString("00") + ":" + (total % 60).ToString("00")
                : (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        public void Hide()
        {
            _root.style.display = DisplayStyle.None;
            _returnFocus?.Focus();
            _returnFocus = null;
        }

        public void Dispose() { _close.clicked -= _onClose; _root.RemoveFromHierarchy(); }
    }
}
