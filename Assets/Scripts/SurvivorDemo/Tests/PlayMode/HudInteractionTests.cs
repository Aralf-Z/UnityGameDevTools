using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo.Tests
{
    public sealed class HudInteractionTests
    {
        private const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
        private Arena _arena;
        private VisualElement _root;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("SurvivorDemo");
            yield return null;
            for (var i = 0; i < 120 && Arena.Instance == null; i++) yield return null;
            _arena = Arena.Instance;
            Assert.That(_arena, Is.Not.Null);
            _root = _arena.GetComponentInChildren<UIDocument>().rootVisualElement;
            Start(CharacterKind.Ranger);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SkillNamesShareTwoPerLineAndHoverShowsDescriptionsAboveCard()
        {
            _arena.GiveSkill(SkillKind.Lightning);
            _arena.GiveModification(SkillKind.Lightning, 0);
            _arena.GiveModification(SkillKind.Lightning, 1);
            _arena.GiveModification(SkillKind.Lightning, 2);
            var definition = _arena.SkillCatalog.Get(SkillKind.Lightning);
            var card = _root.Q("skillCard4");
            var names = card.Q<Label>("skillModifications4");
            Assert.That(names.text, Is.EqualTo(definition.modifications[0].displayName + " · " + definition.modifications[1].displayName + "\n" + definition.modifications[2].displayName));
            Assert.That(names.style.unityTextAlign.value, Is.EqualTo(TextAnchor.MiddleCenter));
            Assert.That(card.Query<Label>().ToList().Any(label => label.text == "就绪" || label.text.StartsWith("冷却")), Is.False);
            Enter(card);
            yield return new WaitForSecondsRealtime(0.2f);
            var panel = _root.Q("hudDetailPanel");
            Assert.That(panel.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(panel.resolvedStyle.opacity, Is.GreaterThan(0.99f));
            Assert.That(panel.worldBound.yMax, Is.LessThan(card.worldBound.yMin));
            Assert.That(panel.worldBound.xMin, Is.GreaterThanOrEqualTo(0));
            Assert.That(panel.worldBound.xMax, Is.LessThanOrEqualTo(_root.worldBound.xMax));
            var text = DetailText();
            Assert.That(text, Does.Contain(definition.description));
            Assert.That(text, Does.Contain(definition.modifications[0].displayName));
            Assert.That(text, Does.Contain(definition.modifications[1].additionalDescription));
            Leave(card);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(panel.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        [UnityTest]
        public IEnumerator AgilityBadgeShowsProgressAndChosenMilestoneHistory()
        {
            _arena.AddExperience(_arena.LevelCatalog.Get(5).totalExperience);
            while (_arena.RewardChoices.Count > 0)
            {
                typeof(Arena).GetField("_rewardWindowOpen", PRIVATE).SetValue(_arena, true);
                Assert.That(_arena.ChooseReward(0), Is.True);
            }
            var badge = _root.Q<Label>("characterTraits");
            Assert.That(badge.text, Is.EqualTo("敏捷 1/8"));
            Enter(badge);
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(DetailText(), Does.Contain("每 5 级"));
            Assert.That(DetailText(), Does.Contain("第 5 级获得"));
            Assert.That(DetailText(), Does.Contain("已获得 1/8"));
            _arena.SetPaused(true);
            Assert.That(_root.Q("hudDetailPanel").style.display.value, Is.EqualTo(DisplayStyle.None));
        }

        [UnityTest]
        public IEnumerator FighterShieldAppearsOnHealthAndItsCooldownFollowsThePlayer()
        {
            Start(CharacterKind.Fighter);
            _arena.Stats.Elapsed = 10;
            _arena.TickSimulation(0.01f, Vector2.zero);
            yield return null;
            Assert.That(_root.Q<Label>("characterTraits").text, Is.EqualTo("坚韧"));
            Assert.That(_root.Q<Label>("shieldPassive").text, Is.EqualTo("铁壁"));
            Assert.That(_root.Q("healthShieldFill").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(_root.Q<Label>("healthBarText").text, Does.Contain("护盾"));
            var dodge = _root.Q("dodgeChargeHud");
            var shield = _root.Q("shieldChargeHud");
            Assert.That(shield.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(shield.worldBound.center.x, Is.GreaterThan(dodge.worldBound.center.x));
            Assert.That(_root.Q<Label>("shieldChargeStatus").text, Does.StartWith("盾 "));
            Enter(_root.Q("shieldPassive"));
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.That(DetailText(), Does.Contain("每 10 秒"));
            Assert.That(DetailText(), Does.Contain("20%"));
        }

        private void Start(CharacterKind kind)
        {
            _arena.ReturnToMainMenu();
            _arena.SelectCharacter(kind);
            _arena.RestartRun();
            _arena.AutoAttack = _arena.AutoSpawn = false;
            _arena.ClearEnemies(false);
            _arena.ClearPendingRewards();
        }

        private string DetailText() => string.Join("\n", _root.Q("hudDetailContent").Query<Label>().ToList().Select(label => label.text));

        private static void Enter(VisualElement source)
        {
            using var evt = PointerEnterEvent.GetPooled();
            evt.target = source;
            source.SendEvent(evt);
        }

        private static void Leave(VisualElement source)
        {
            using var evt = PointerLeaveEvent.GetPooled();
            evt.target = source;
            source.SendEvent(evt);
        }
    }
}
