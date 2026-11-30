using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Sanmon.SurvivorDemo.Tests
{
    public sealed class SurvivalDataTests
    {
        [TestCase(1, false)] [TestCase(2, false)] [TestCase(3, true)] [TestCase(4, false)]
        [TestCase(5, false)] [TestCase(6, true)] [TestCase(7, false)] [TestCase(8, false)] [TestCase(9, true)]
        [TestCase(10, false)] [TestCase(11, true)] [TestCase(12, false)] [TestCase(13, true)]
        [TestCase(14, false)] [TestCase(15, true)] [TestCase(16, true)] [TestCase(17, true)] [TestCase(100, true)]
        public void WaveCadenceChangesAtRequestedBoundaries(int wave, bool large)
        {
            var catalog = Configuration.Load().waves;
            Assert.That(catalog.IsLargeWave(wave), Is.EqualTo(large));
            Assert.That(catalog.WaveAt((wave - 1) * catalog.waveDuration), Is.EqualTo(wave));
            Assert.That(catalog.WaveAt(10000), Is.GreaterThan(20));
        }

        [Test]
        public void LeaderboardSortsAndPersistsLargeScores()
        {
            var path = Path.GetFullPath("Temp/SurvivorTests/" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                var store = new LeaderboardStore(path);
                Assert.That(store.TryRecord(10, 100, DateTime.UtcNow, out _));
                Assert.That(store.TryRecord(20, 50, DateTime.UtcNow, out _));
                Assert.That(store.TryRecord(20, 150, DateTime.UtcNow, out _));
                Assert.That(store.TryRecord(5000000000L, 3601, DateTime.UtcNow, out _));
                Assert.That(store.TryRecord(-1, 10, DateTime.UtcNow, out _), Is.False);
                Assert.That(store.TryRecord(1, double.NaN, DateTime.UtcNow, out _), Is.False);
                var loaded = new LeaderboardStore(path);
                Assert.That(loaded.Entries.Select(entry => entry.score), Is.EqualTo(new long[] { 5000000000L, 20, 20, 10 }));
                Assert.That(loaded.Entries[1].survivalSeconds, Is.EqualTo(150));
            }
            finally { if (File.Exists(path)) File.Delete(path); }
        }

        [Test]
        public void MapClampsConcaveEdgesAndHasValidFloorTriangles()
        {
            var map = new ArenaMap();
            Assert.That(map.Outline.Count, Is.GreaterThan(8));
            Assert.That(map.Triangles.Length, Is.EqualTo((map.Outline.Count - 2) * 3));
            var random = new System.Random(123);
            for (var i = 0; i < 500; i++)
            {
                var point = new Vector3((float)random.NextDouble() * 140 - 70, 0, (float)random.NextDouble() * 140 - 70);
                var clamped = map.Clamp(point, 0.7f);
                Assert.That(map.Contains(new Vector2(clamped.x, clamped.z), 0.69f), Is.True, point + " => " + clamped);
            }
            for (var i = 0; i < map.Triangles.Length; i += 3)
            {
                var center = (map.Outline[map.Triangles[i]] + map.Outline[map.Triangles[i + 1]] + map.Outline[map.Triangles[i + 2]]) / 3;
                Assert.That(map.Contains(center), Is.True, "Floor triangle outside outline: " + center);
            }
        }

        [Test]
        public void SharedNavigationReachesPlayerAroundRuins()
        {
            var map = new ArenaMap();
            var navigation = new ArenaNavigation(map, new[] { new Vector3(10, 0, -8), new Vector3(12, 0, -8), new Vector3(-10, 0, 10) });
            var target = new Vector3(22, 0, -20);
            navigation.UpdateTarget(target);
            var position = new Vector3(-20, 0, 22);
            for (var i = 0; i < 3000 && (position - target).sqrMagnitude > 4; i++) position = map.Clamp(position + navigation.Direction(position, target) * 0.25f, 0.7f);
            Assert.That((position - target).magnitude, Is.LessThan(2.1f), "Navigation stalled at " + position);
        }

        [Test]
        public void WaveAndScoreConfigurationRejectInvalidValues()
        {
            var configuration = Configuration.Load();
            configuration.waves.phases[1].startWave = 1;
            Assert.Throws<ArgumentException>(() => configuration.waves.Rebuild());
            configuration.enemies.enemies[0].score = -1;
            Assert.Throws<ArgumentException>(() => configuration.enemies.Rebuild());
        }
    }
}
