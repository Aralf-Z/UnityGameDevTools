using Newtonsoft.Json;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo.Tests
{
    public sealed class CodexTests
    {
        private Arena _arena;
        private VisualElement _root;
        private CodexScreen _codex;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("SurvivorDemo");
            yield return null;
            for (var i = 0; i < 120 && (Arena.Instance == null || Arena.Instance.SkillCatalog == null); i++) yield return null;
            _arena = Arena.Instance;
            Assert.That(_arena, Is.Not.Null, "Demo scene must retain its launcher script reference.");
            _root = _arena.GetComponentInChildren<UIDocument>().rootVisualElement;
            _codex = (CodexScreen)typeof(Arena).GetField("_codex", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(_arena);
            Directory.CreateDirectory("Temp/UIReview/Codex");
            yield return null;
        }

        [UnityTest]
        public IEnumerator MenuNavigationAndPausedRunRemainIntact()
        {
            Assert.That(_root.Q<Button>("openCodex"), Is.Not.Null);
            Assert.That(_root.Q<Button>("openPauseCodex"), Is.Not.Null);
            _arena.OpenCodex();
            yield return new WaitForSecondsRealtime(0.15f);
            Assert.That(_arena.IsCodexOpen && _arena.IsInMainMenu);
            Assert.That(_root.Q("mainMenu").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Time.timeScale, Is.Zero);
            ScreenCapture.CaptureScreenshot("Temp/UIReview/Codex/main-menu-character.png");
            yield return null;
            _arena.CloseCodex();
            Assert.That(_arena.IsInMainMenu && !_arena.IsCodexOpen);
            _arena.RestartRun();
            _arena.AutoSpawn = false;
            _arena.AutoAttack = false;
            _arena.ClearEnemies(false);
            _arena.SetPaused(true);
            var position = _arena.PlayerPosition;
            var elapsed = _arena.Stats.Elapsed;
            var health = _arena.Stats.Health;
            var count = _arena.EnemyCount;
            var stats = _arena.Stats;
            _arena.OpenCodex();
            _codex.SelectCategory(CodexCategory.Enemy);
            _arena.TickSimulation(0.1f, Vector2.one);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(_arena.Stats, Is.SameAs(stats));
            Assert.That(_arena.Stats.Elapsed, Is.EqualTo(elapsed));
            Assert.That(_arena.PlayerPosition, Is.EqualTo(position));
            Assert.That(_arena.Stats.Health, Is.EqualTo(health));
            Assert.That(_arena.EnemyCount, Is.EqualTo(count));
            _arena.CloseCodex();
            yield return null;
            Assert.That(_arena.IsPaused && !_arena.IsCodexOpen);
            Assert.That(Time.timeScale, Is.Zero);
            Assert.That(_root.Q("pauseOrEndScreen").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            _arena.SetPaused(false);
            _arena.TickSimulation(0.1f, Vector2.right);
            Assert.That(_arena.Stats.Elapsed, Is.GreaterThan(elapsed));
        }

        [UnityTest]
        public IEnumerator EveryCategoryAndPreviewCanBeBrowsed()
        {
            _arena.OpenCodex();
            for (var category = 0; category < 4; category++)
            {
                var kind = (CodexCategory)category;
                var entries = CodexCatalog.Build(_arena, kind);
                Assert.That(entries, Is.Not.Empty);
                _codex.SelectCategory(kind);
                yield return new WaitForSecondsRealtime(0.2f);
                _codex.SelectEntry(0);
                _codex.MoveSelection(-1);
                Assert.That(_codex.SelectedIndex, Is.EqualTo(entries.Count - 1));
                _codex.MoveSelection(1);
                Assert.That(_codex.SelectedIndex, Is.Zero);
                for (var i = 0; i < entries.Count; i++)
                {
                    _codex.SelectEntry(i);
                    yield return null;
                    Assert.That(_root.Q<Label>("codexTitle").text, Is.EqualTo(entries[i].title));
                    var preview = _root.Q<Image>("codexPreview");
                    Assert.That(preview.image, Is.Not.Null, "Preview=" + preview.worldBound + " Screen=" + _root.Q("codexScreen").worldBound + " Content=" + _root.Q("codexContent").worldBound);
                    Assert.That(_root.Q("codexValues").childCount, Is.EqualTo(entries[i].values.Count));
                }
                _codex.SelectEntry(0);
                yield return new WaitForSecondsRealtime(0.2f);
                CheckLayout();
                ScreenCapture.CaptureScreenshot("Temp/UIReview/Codex/category-" + category + ".png");
                yield return null;
            }
            Assert.That(_codex.Category, Is.EqualTo(CodexCategory.EnemySkill));
            _codex.MoveSelection(1);
            Assert.That(_codex.SelectedIndex, Is.EqualTo(1));
            _codex.MoveSelection(-1);
            Assert.That(_codex.SelectedIndex, Is.Zero);
            var panel = _arena.GetComponentInChildren<UIDocument>().panelSettings;
            var reference = panel.referenceResolution;
            panel.referenceResolution = new Vector2Int(1024, 576);
            yield return new WaitForSecondsRealtime(0.25f);
            CheckLayout();
            ScreenCapture.CaptureScreenshot("Temp/UIReview/Codex/compact.png");
            yield return new WaitForSecondsRealtime(0.1f);
            panel.referenceResolution = reference;
        }

        [UnityTest]
        public IEnumerator BaseDataAndPreviewLifetimeAreIndependentOfTheRun()
        {
            _arena.RestartRun();
            _arena.SetPaused(true);
            _arena.GiveSkill(SkillKind.Bolt);
            _arena.Stats.BaseDamage = 999;
            var before = JsonConvert.SerializeObject(_arena.SkillCatalog);
            var entries = CodexCatalog.Build(_arena, CodexCategory.Skill);
            Assert.That(entries.Count, Is.EqualTo(Skills.COMBAT_SKILL_COUNT));
            Assert.That(entries[0].skillStats.damageMultiplier, Is.EqualTo(_arena.SkillCatalog.Resolve(SkillKind.Bolt, 0).damageMultiplier));
            Assert.That(JsonConvert.SerializeObject(_arena.SkillCatalog), Is.EqualTo(before));
            _arena.OpenCodex();
            yield return null;
            var sceneCount = SceneManager.sceneCount;
            _arena.CloseCodex();
            _arena.OpenCodex();
            yield return null;
            Assert.That(SceneManager.sceneCount, Is.EqualTo(sceneCount));
            _arena.CloseCodex();
            _codex.Dispose();
            yield return null;
            yield return null;
            Assert.That(SceneManager.sceneCount, Is.EqualTo(sceneCount - 1));
        }

        private void CheckLayout()
        {
            var image = _root.Q<Image>("codexPreview");
            var title = _root.Q<Label>("codexTitle");
            var panel = _root.Q("codexScreen");
            Assert.That(image.contentRect.width, Is.GreaterThan(80));
            Assert.That(image.contentRect.height, Is.GreaterThan(80));
            Assert.That(title.worldBound.xMin, Is.GreaterThanOrEqualTo(image.worldBound.xMax));
            Assert.That(title.worldBound.xMax, Is.LessThanOrEqualTo(panel.worldBound.xMax));
            Assert.That(_root.Q<Button>("codexNext").worldBound.xMax, Is.LessThanOrEqualTo(panel.worldBound.xMax));
        }
    }
}
