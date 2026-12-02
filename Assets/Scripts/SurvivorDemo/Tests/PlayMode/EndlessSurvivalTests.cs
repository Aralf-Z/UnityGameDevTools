using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo.Tests
{
    public sealed class EndlessSurvivalTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private Arena _arena;
        private VisualElement _root;
        private string _scoreFile;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("SurvivorDemo");
            yield return null;
            for (var i = 0; i < 120 && (Arena.Instance == null || Arena.Instance.SkillCatalog == null); i++) yield return null;
            _arena = Arena.Instance;
            Assert.That(_arena, Is.Not.Null);
            _root = _arena.GetComponentInChildren<UIDocument>().rootVisualElement;
            _scoreFile = Path.GetFullPath("Temp/SurvivorTests/" + Guid.NewGuid().ToString("N") + ".json");
            typeof(Arena).GetField("_leaderboard", Private).SetValue(_arena, new LeaderboardStore(_scoreFile));
            yield return null;
        }

        [TearDown]
        public void TearDown() { if (File.Exists(_scoreFile)) File.Delete(_scoreFile); }

        [UnityTest]
        public IEnumerator EndlessRunAndDifferentEnemyScores()
        {
            StartQuietRun();
            var grunt = _arena.EnemyCatalog.Get("Grunt");
            var tank = _arena.EnemyCatalog.Get("Tank");
            _arena.Spawn("Grunt", 2); _arena.Spawn("Tank", 1);
            _arena.ClearEnemies(true);
            Assert.That(_arena.Stats.Score, Is.EqualTo(grunt.score * 2L + tank.score));
            Assert.That(_arena.Stats.Kills, Is.EqualTo(3));
            var score = _arena.Stats.Score;
            _arena.Spawn("Grunt", 1); _arena.ClearEnemies(false);
            Assert.That(_arena.Stats.Score, Is.EqualTo(score));
            grunt.score = 321;
            _arena.Spawn("Grunt", 1); _arena.ClearEnemies(true);
            Assert.That(_arena.Stats.Score, Is.EqualTo(score + 321));
            _arena.Stats.Elapsed = 10000;
            _arena.TickSimulation(0.1f, Vector2.zero);
            yield return null;
            Assert.That(_arena.HasEnded, Is.False);
            Assert.That(_arena.Stats.Wave, Is.GreaterThan(20));
            Assert.That(_root.Q<Label>("survivalTime").text, Does.StartWith("02:46:"));
            Assert.That(_root.Q<Label>("survivalScore").text, Does.Contain(_arena.Stats.Score.ToString("N0")));
            Assert.That(LeaderboardScreen.FormatDuration(90061), Is.EqualTo("25:01:01"));
        }

        [UnityTest]
        public IEnumerator LeaderboardMenusPreservePauseAndSaveEachRunOnce()
        {
            StartQuietRun();
            _arena.Stats.Score = 1234; _arena.Stats.Elapsed = 125;
            _arena.SetPaused(true);
            yield return null;
            Click(_root.Q<Button>("openPauseLeaderboard"));
            yield return null;
            Assert.That(_arena.IsLeaderboardOpen && _arena.IsPaused);
            _arena.TickSimulation(0.1f, Vector2.one);
            Assert.That(_arena.Stats.Elapsed, Is.EqualTo(125));
            Click(_root.Q<Button>("closeLeaderboard"));
            Assert.That(!_arena.IsLeaderboardOpen && _arena.IsPaused);
            _arena.EndRun(false); _arena.EndRun(false);
            Assert.That(_arena.Leaderboard.Entries.Count, Is.EqualTo(1));
            Assert.That(new LeaderboardStore(_scoreFile).Entries[0].score, Is.EqualTo(1234));
            Assert.That(_arena.Leaderboard.Entries[0].survivalSeconds, Is.EqualTo(125));
            _arena.ReturnToMainMenu(); yield return null;
            Click(_root.Q<Button>("openSettings")); yield return null;
            Click(_root.Q<Button>("openSettingsLeaderboard")); yield return null;
            Assert.That(_arena.IsLeaderboardOpen);
            Assert.That(_root.Q("leaderboardRow0"), Is.Not.Null);
            Click(_root.Q<Button>("closeLeaderboard"));
            Assert.That(_root.Q("settingsMenu").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
        }

        [UnityTest]
        public IEnumerator FailedRunButtonsRemainStableAndReturnFromSubmenus()
        {
            StartQuietRun();
            _arena.Stats.Score = long.MaxValue;
            _arena.Stats.Elapsed = 90061;
            _arena.SetHealth(0);
            for (var i = 0; i < 5; i++) yield return null;

            var modal = _root.Q("pauseOrEndScreen");
            var buttons = new[] { "openPauseCodex", "openPauseLeaderboard", "restartGame", "returnToMainMenu" }
                .Select(name => modal.Q<Button>(name)).ToArray();
            var bounds = buttons.Select(button => button.worldBound).ToArray();
            for (var frame = 0; frame < 60; frame++)
            {
                yield return null;
                Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(_root.Q("mainMenu").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(_root.Q("survivorRewardScreen").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(modal.Q("resumeGame").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                Assert.That(modal.Q("openPauseGameDevTools").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
                for (var i = 0; i < buttons.Length; i++)
                {
                    Assert.That(buttons[i].resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
                    Assert.That(buttons[i].worldBound, Is.EqualTo(bounds[i]), buttons[i].name + " moved on frame " + frame);
                    Assert.That(bounds[i].height, Is.GreaterThan(0));
                }
            }

            Click(modal.Q<Button>("openPauseCodex"));
            yield return null;
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            _arena.CloseCodex();
            yield return null;
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Click(modal.Q<Button>("openPauseLeaderboard"));
            yield return null;
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            _arena.CloseLeaderboard();
            yield return null;
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Click(modal.Q<Button>("restartGame"));
            yield return null;
            Assert.That(_arena.HasEnded, Is.False);
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        [UnityTest]
        public IEnumerator ReviveImmediatelyClosesEndMenuAndRestoresPauseButtons()
        {
            StartQuietRun();
            _arena.SetHealth(0);
            yield return null;
            var modal = _root.Q("pauseOrEndScreen");
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));

            _arena.Revive();
            Assert.That(modal.style.display.value, Is.EqualTo(DisplayStyle.None));
            Assert.That(_arena.Stats.Health, Is.EqualTo(_arena.Stats.MaxHealth));
            Assert.That(Time.timeScale, Is.GreaterThan(0));
            _arena.SetPaused(true);
            yield return null;
            Assert.That(modal.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(modal.Q("resumeGame").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(modal.Q("openPauseGameDevTools").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
        }

        [UnityTest]
        public IEnumerator CombatTextMergesHitsAndReusesBoundedPool()
        {
            StartQuietRun();
            _arena.Spawn("Tank", 1);
            var damage = typeof(Arena).GetMethod("DamageEnemy", Private);
            for (var i = 0; i < 5; i++) damage.Invoke(_arena, new object[] { 0, 1f });
            yield return null;
            var layer = _root.Q("combatTextLayer");
            Assert.That(layer.childCount, Is.EqualTo(Arena.CombatTextCapacity));
            Assert.That(layer.Children().Count(element => element.resolvedStyle.display != DisplayStyle.None), Is.EqualTo(1));
            Assert.That(layer.Q<Label>("combatText0").text, Is.EqualTo("5"));
            var emit = typeof(Arena).GetMethod("EmitCombatText", Private);
            for (var i = 0; i < 500; i++) emit.Invoke(_arena, new object[] { Vector3.up * 2, 1d, 1, null });
            yield return null;
            Assert.That(layer.childCount, Is.EqualTo(Arena.CombatTextCapacity));
            Assert.That(_root.Q("minimap").pickingMode, Is.EqualTo(PickingMode.Ignore));
            Assert.That(_root.Q("minimap").worldBound.width, Is.GreaterThan(100));
        }

        private void StartQuietRun()
        {
            _arena.RestartRun(); _arena.AutoSpawn = _arena.AutoAttack = false; _arena.Stats.GodMode = true; _arena.ClearEnemies(false);
        }

        private static void Click(VisualElement target)
        {
            Assert.That(target, Is.Not.Null);
            var point = target.worldBound.center;
            using (var evt = PointerDownEvent.GetPooled(new Event { type = EventType.MouseDown, button = 0, mousePosition = point })) { evt.target = target; target.SendEvent(evt); }
            using (var evt = PointerUpEvent.GetPooled(new Event { type = EventType.MouseUp, button = 0, mousePosition = point })) { evt.target = target; target.SendEvent(evt); }
        }
    }
}
