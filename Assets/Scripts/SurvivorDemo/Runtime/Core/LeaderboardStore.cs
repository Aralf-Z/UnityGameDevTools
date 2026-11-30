using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace Sanmon.SurvivorDemo
{
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public long score;
        public double survivalSeconds;
        public string recordedAtUtc;
    }

    public sealed class LeaderboardStore
    {
        public const int Capacity = 100;
        public string FilePath { get; }
        public IReadOnlyList<LeaderboardEntry> Entries { get; }
        private readonly List<LeaderboardEntry> _entries = new();

        public LeaderboardStore(string filePath)
        {
            FilePath = filePath;
            Entries = new ReadOnlyCollection<LeaderboardEntry>(_entries);
            if (!File.Exists(filePath)) return;
            try
            {
                var loaded = JsonConvert.DeserializeObject<List<LeaderboardEntry>>(File.ReadAllText(filePath));
                _entries.AddRange(Sorted((loaded ?? new List<LeaderboardEntry>()).Where(IsValid)));
            }
            catch (Exception error) { UnityEngine.Debug.LogWarning("[Survivor] 无法读取排行榜: " + error.Message); }
        }

        public bool TryRecord(long score, double survivalSeconds, DateTime recordedAt, out string error)
        {
            var entry = new LeaderboardEntry { score = score, survivalSeconds = survivalSeconds, recordedAtUtc = recordedAt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture) };
            if (!IsValid(entry)) { error = "无效的对局成绩。"; return false; }
            var next = Sorted(_entries.Append(entry)).ToList();
            try
            {
                var folder = Path.GetDirectoryName(Path.GetFullPath(FilePath));
                Directory.CreateDirectory(folder);
                var temporary = FilePath + ".tmp";
                File.WriteAllText(temporary, JsonConvert.SerializeObject(next, Formatting.Indented));
                if (File.Exists(FilePath)) File.Replace(temporary, FilePath, null);
                else File.Move(temporary, FilePath);
                _entries.Clear();
                _entries.AddRange(next);
                error = null;
                return true;
            }
            catch (Exception exception) { error = exception.Message; return false; }
        }

        private static IEnumerable<LeaderboardEntry> Sorted(IEnumerable<LeaderboardEntry> entries) => entries.OrderByDescending(entry => entry.score)
            .ThenByDescending(entry => entry.survivalSeconds).ThenByDescending(entry => entry.recordedAtUtc, StringComparer.Ordinal).Take(Capacity);

        private static bool IsValid(LeaderboardEntry entry) => entry != null && entry.score >= 0 && entry.survivalSeconds >= 0 &&
            !double.IsNaN(entry.survivalSeconds) && !double.IsInfinity(entry.survivalSeconds) &&
            DateTime.TryParse(entry.recordedAtUtc, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out _);
    }
}
