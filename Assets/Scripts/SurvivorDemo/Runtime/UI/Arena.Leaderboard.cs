using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public bool IsLeaderboardOpen => _leaderboardScreen?.IsOpen == true;
        public LeaderboardStore Leaderboard => _leaderboard;
        private LeaderboardStore _leaderboard;
        private LeaderboardScreen _leaderboardScreen;
        private bool _runRecorded;

        public void OpenLeaderboard()
        {
            if (!_initialized || IsLeaderboardOpen || IsCodexOpen || (!_isSettingsOpen && !IsPaused && !HasEnded)) return;
            _leaderboardScreen.Open(_leaderboard.Entries, Stats, _hasStartedRun);
            ApplyTimeScale();
            RefreshHud(true);
        }

        public void CloseLeaderboard()
        {
            if (!IsLeaderboardOpen) return;
            _leaderboardScreen.Hide();
            ApplyTimeScale();
            RefreshHud(true);
        }

        private void BuildLeaderboard(VisualElement root) => _leaderboardScreen = new LeaderboardScreen(root, CloseLeaderboard);

        private void RecordCurrentRun()
        {
            if (!_hasStartedRun || _runRecorded || (Stats.Elapsed <= 0 && Stats.Score <= 0)) return;
            _runRecorded = _leaderboard.TryRecord(Stats.Score, Stats.Elapsed, DateTime.UtcNow, out var error);
            if (!_runRecorded) Debug.LogWarning("[结算] 无法保存排行榜: " + error);
            else LogInfo($"[结算] 成绩已保存：{Stats.Score}分，生存{LeaderboardScreen.FormatDuration(Stats.Elapsed)}");
        }
    }
}
