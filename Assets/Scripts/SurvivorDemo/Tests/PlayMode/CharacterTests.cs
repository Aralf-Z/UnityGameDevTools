using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo.Tests
{
    public sealed class CharacterTests
    {
        private Arena _arena;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            SceneManager.LoadScene("SurvivorDemo");
            yield return null;
            for (var i = 0; i < 120 && Arena.Instance == null; i++) yield return null;
            _arena = Arena.Instance;
            Assert.That(_arena, Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator HeroesStartWithTheirOwnSkillAndDistinctMeshes()
        {
            var meshes = new Mesh[3];
            for (var i = 0; i < 3; i++)
            {
                StartQuietRun((CharacterKind)i);
                var expected = Characters.StartingSkill((CharacterKind)i);
                for (var skill = 0; skill < Skills.COMBAT_SKILL_COUNT; skill++)
                    Assert.That(_arena.HasSkill((SkillKind)skill), Is.EqualTo((SkillKind)skill == expected));
                var playerBody = (Transform)typeof(Arena).GetField("_playerBody", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_arena);
                var body = playerBody.GetComponent<MeshFilter>();
                meshes[i] = body.sharedMesh;
                Assert.That(body.GetComponent<Renderer>().sharedMaterial.color, Is.EqualTo(Characters.Color((CharacterKind)i)));
                Assert.That(_arena.HasSkill(SkillKind.Dash), Is.True);
            }
            Assert.That(meshes.Distinct().Count(), Is.EqualTo(3));
            Assert.That(CodexCatalog.Build(_arena, CodexCategory.Character).Count, Is.EqualTo(3));
            Assert.That(CodexCatalog.Build(_arena, CodexCategory.Skill).Count, Is.EqualTo(8));
            yield return null;
        }

        [UnityTest]
        public IEnumerator RangerChoosesEightDistinctDodgeTraitsAtFiveLevelIntervals()
        {
            StartQuietRun(CharacterKind.Ranger);
            Assert.That(_arena.DodgeTraitCount, Is.Zero);
            for (var level = 2; level <= 45; level++)
            {
                var experience = _arena.LevelCatalog.Get(level).totalExperience - _arena.Stats.Experience;
                _arena.AddExperience(experience);
                Assert.That(_arena.DodgeTraitCount, Is.EqualTo(Mathf.Min((level - 1) / 5, 8)), "No automatic trait at level " + level);
                ChoosePendingRewards();
                Assert.That(_arena.DodgeTraitCount, Is.EqualTo(Mathf.Min(level / 5, 8)), "Level " + level);
                Assert.That(_arena.PendingDodgeModifications, Is.Zero);
            }
            var dash = _arena.SkillCatalog.Resolve(SkillKind.Dash, _arena.ModificationMask(SkillKind.Dash));
            Assert.That(dash.damageMultiplier, Is.EqualTo(6));
            Assert.That(dash.debuffs.Select(debuff => debuff.type), Is.EquivalentTo(new[] { "Freeze", "Bleed" }));
            _arena.SetPlayerLevel(4);
            Assert.That(_arena.DodgeTraitCount, Is.EqualTo(8), "Changing debug level preserves chosen traits.");
            var levels = (int[])typeof(Arena).GetField("_dodgeTraitLevels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_arena);
            Assert.That(levels.OrderBy(level => level), Is.EqualTo(new[] { 5, 10, 15, 20, 25, 30, 35, 40 }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator MageReducesCooldownsAndGetsOneExtraModificationEveryTenLevels()
        {
            StartQuietRun(CharacterKind.FireMage);
            var baseCooldown = _arena.SkillCatalog.Resolve(SkillKind.Flame, 0).cooldown;
            Assert.That(_arena.TryCast(SkillKind.Flame, true), Is.True);
            Assert.That(_arena.SkillCooldown(SkillKind.Flame), Is.EqualTo(baseCooldown * 0.7f).Within(0.001f));
            Assert.That(_arena.Dash(), Is.True);
            Assert.That(_arena.DodgeCooldown, Is.EqualTo(_arena.SkillCatalog.dash.baseStats.cooldown * 0.7f).Within(0.001f));
            _arena.AddExperience(_arena.LevelCatalog.Get(30).totalExperience);
            var normalRewards = Enumerable.Range(2, 29).Sum(level => _arena.LevelCatalog.Get(level).modificationRewards);
            Assert.That(_arena.PendingModifications, Is.EqualTo(normalRewards + 3));
            Assert.That(_arena.DodgeTraitCount, Is.Zero);
            Assert.That(_arena.SkillCatalog.Resolve(SkillKind.Flame, 0).cooldown, Is.EqualTo(baseCooldown));
            var snapshotMethod = typeof(Arena).GetMethod("SnapshotSkillStats", BindingFlags.Instance | BindingFlags.NonPublic);
            var snapshot = (SkillStats[])snapshotMethod.Invoke(_arena, null);
            for (var i = 0; i < snapshot.Length; i++)
                Assert.That(snapshot[i].cooldown, Is.EqualTo(_arena.SkillCatalog.Resolve((SkillKind)i, 0).cooldown * 0.7f).Within(0.001f));
            Assert.That(snapshot[(int)SkillKind.Orbit].hitInterval, Is.EqualTo(_arena.SkillCatalog.Resolve(SkillKind.Orbit, 0).hitInterval * 0.7f).Within(0.001f));
            var pending = _arena.PendingModifications;
            _arena.AddExperience(0);
            Assert.That(_arena.PendingModifications, Is.EqualTo(pending));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FighterAbsorbsReducedDamageAndShieldExpiresWithoutStacking()
        {
            StartQuietRun(CharacterKind.Fighter);
            _arena.Stats.HealthRegenerationPerSecond = 0;
            _arena.Stats.Elapsed = 9.8f;
            _arena.TickSimulation(0.1f, Vector2.zero);
            Assert.That(_arena.Stats.Shield, Is.Zero);
            _arena.Stats.Elapsed = 10;
            _arena.TickSimulation(0.01f, Vector2.zero);
            var shield = _arena.Stats.MaxHealth * 0.2f;
            Assert.That(_arena.Stats.Shield, Is.EqualTo(shield));
            var health = _arena.Stats.Health;
            _arena.HurtPlayer(10);
            Assert.That(_arena.Stats.Shield, Is.EqualTo(shield - 7).Within(0.001f));
            Assert.That(_arena.Stats.Health, Is.EqualTo(health));
            _arena.Stats.Elapsed = 11;
            _arena.HurtPlayer(100);
            Assert.That(_arena.Stats.Shield, Is.Zero);
            Assert.That(_arena.Stats.Health, Is.EqualTo(health - (70 - (shield - 7))).Within(0.001f));
            _arena.Stats.Elapsed = 20;
            _arena.TickSimulation(0.01f, Vector2.zero);
            Assert.That(_arena.Stats.Shield, Is.EqualTo(shield));
            _arena.SetPaused(true);
            var elapsed = _arena.Stats.Elapsed;
            _arena.TickSimulation(0.1f, Vector2.one);
            Assert.That(_arena.Stats.Elapsed, Is.EqualTo(elapsed));
            Assert.That(_arena.Stats.Shield, Is.EqualTo(shield));
            _arena.SetPaused(false);
            _arena.Stats.Elapsed = 25;
            _arena.TickSimulation(0.01f, Vector2.zero);
            Assert.That(_arena.Stats.Shield, Is.Zero);
            _arena.Stats.Elapsed = 30;
            _arena.TickSimulation(0.01f, Vector2.zero);
            Assert.That(_arena.Stats.Shield, Is.EqualTo(shield));
            yield return null;
        }

        [UnityTest]
        public IEnumerator FighterRegenerationIncludesLevelGainsAndConfigurationRefresh()
        {
            StartQuietRun(CharacterKind.Fighter);
            Assert.That(_arena.Stats.HealthRegenerationPerSecond, Is.EqualTo(_arena.LevelCatalog.HealthRegenerationAtLevel(1) * 2));
            _arena.AddExperience(_arena.LevelCatalog.Get(10).totalExperience);
            _arena.ClearPendingRewards();
            Assert.That(_arena.Stats.HealthRegenerationPerSecond, Is.EqualTo(_arena.LevelCatalog.HealthRegenerationAtLevel(10) * 2).Within(0.001f));
            _arena.SetPlayerLevel(20);
            var configuration = Configuration.Load().levels;
            configuration.healthRegenerationPerSecond += 1;
            _arena.ApplyLevelConfiguration(JsonConvert.SerializeObject(configuration));
            Assert.That(_arena.Stats.HealthRegenerationPerSecond, Is.EqualTo(configuration.HealthRegenerationAtLevel(20) * 2).Within(0.001f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SelectingNextHeroPreservesContinuedRunAndRestartClearsTraits()
        {
            StartQuietRun(CharacterKind.Ranger);
            _arena.SetSkillLevel(SkillKind.Dash, 9);
            _arena.SetPlayerLevel(40);
            Assert.That(_arena.DodgeTraitCount, Is.EqualTo(8));
            _arena.ReturnToMainMenu();
            Assert.That(_arena.SelectCharacter(CharacterKind.FireMage), Is.True);
            _arena.ContinueGame();
            Assert.That(_arena.Character, Is.EqualTo(CharacterKind.Ranger));
            Assert.That(_arena.DodgeTraitCount, Is.EqualTo(8));
            _arena.RestartRun();
            Assert.That(_arena.Character, Is.EqualTo(CharacterKind.FireMage));
            Assert.That(_arena.DodgeTraitCount, Is.Zero);
            Assert.That(_arena.Stats.Shield, Is.Zero);
            Assert.That(_arena.HasSkill(SkillKind.Flame), Is.True);
            Assert.That(_arena.HasSkill(SkillKind.Bolt), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator IndependentDodgeNeverAppearsInModificationCandidates()
        {
            StartQuietRun(CharacterKind.Ranger);
            _arena.GiveAllSkills();
            var build = typeof(Arena).GetMethod("BuildRewardCandidates", BindingFlags.Instance | BindingFlags.NonPublic);
            var candidates = (System.Collections.Generic.List<RewardChoice>)build.Invoke(_arena, new object[] { RewardKind.Modification });
            Assert.That(candidates.Count, Is.EqualTo(8));
            Assert.That(candidates.All(choice => choice.skill != SkillKind.Dash), Is.True);
            _arena.SetPaused(true);
            Assert.That(_arena.Dash(), Is.False);
            _arena.OpenCodex();
            Assert.That(_arena.IsCodexOpen, Is.True);
            Assert.That(_arena.Dash(), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AgilityPoolAndLevelIntervalAreConfigurableAndHistorySurvivesReload()
        {
            StartQuietRun(CharacterKind.Ranger);
            var skills = Configuration.Load().skills;
            skills.dodgeGrowth.passiveName = "迅捷";
            skills.dodgeGrowth.levelInterval = 3;
            for (var i = 0; i < skills.dash.modifications.Length; i++) skills.dash.modifications[i].enabled = i == 0 || i == 7;
            _arena.ApplySkillConfiguration(JsonConvert.SerializeObject(skills));
            Assert.That(_arena.DodgeTraitLimit, Is.EqualTo(2));
            _arena.AddExperience(_arena.LevelCatalog.Get(9).totalExperience);
            Assert.That(_arena.PendingDodgeModifications, Is.EqualTo(2));
            var candidateCounts = new System.Collections.Generic.List<int>();
            ChoosePendingRewards(choice =>
            {
                if (choice.kind == RewardKind.DodgeModification) candidateCounts.Add(_arena.RewardChoices.Count);
            });
            Assert.That(candidateCounts, Is.EqualTo(new[] { 2, 1 }));
            Assert.That(_arena.DodgeTraitCount, Is.EqualTo(2));
            var chosen = _arena.SkillCatalog.Resolve(SkillKind.Dash, _arena.ModificationMask(SkillKind.Dash));
            Assert.That(chosen.damageMultiplier, Is.GreaterThan(0), "Mastery must work before the impact trait is chosen.");
            var before = DodgeHistory();
            var first = skills.dash.modifications[0];
            skills.dash.modifications[0] = skills.dash.modifications[7];
            skills.dash.modifications[7] = first;
            _arena.ApplySkillConfiguration(JsonConvert.SerializeObject(skills));
            Assert.That(DodgeHistory(), Is.EquivalentTo(before));
            Assert.That(before, Has.Some.EndsWith("=3"));
            Assert.That(before, Has.Some.EndsWith("=6"));
            skills.dodgeGrowth.levelInterval = 0;
            Assert.Throws<ArgumentException>(() => Skills.Parse(JsonConvert.SerializeObject(skills)));
            yield return null;
        }

        private string[] DodgeHistory()
        {
            var levels = (int[])typeof(Arena).GetField("_dodgeTraitLevels", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_arena);
            return Enumerable.Range(0, levels.Length).Where(index => levels[index] > 0)
                .Select(index => _arena.SkillCatalog.dash.modifications[index].id + "=" + levels[index]).ToArray();
        }

        private void ChoosePendingRewards(Action<RewardChoice> beforeChoice = null)
        {
            var guard = 0;
            while (_arena.RewardChoices.Count > 0)
            {
                Assert.That(guard++, Is.LessThan(200));
                var choice = _arena.RewardChoices[0];
                if (choice.kind == RewardKind.DodgeModification)
                {
                    Assert.That(_arena.RewardChoices.Count, Is.InRange(1, 3));
                    Assert.That(_arena.RewardChoices.Select(item => item.modificationIndex).Distinct().Count(), Is.EqualTo(_arena.RewardChoices.Count));
                }
                beforeChoice?.Invoke(choice);
                typeof(Arena).GetField("_rewardWindowOpen", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_arena, true);
                Assert.That(_arena.ChooseReward(0), Is.True);
            }
        }

        private void StartQuietRun(CharacterKind character)
        {
            _arena.ReturnToMainMenu();
            Assert.That(_arena.SelectCharacter(character), Is.True);
            _arena.RestartRun();
            _arena.AutoSpawn = _arena.AutoAttack = false;
            _arena.ClearEnemies(false);
            _arena.ClearPendingRewards();
        }

        [UnityTest]
        public IEnumerator ArrowsMoveAtConfiguredSpeedAndReuseTheMissilePoolCorrectly()
        {
            StartQuietRun(CharacterKind.Ranger);
            Assert.That(_arena.SkillCatalog.Get(SkillKind.Bolt).displayName, Is.EqualTo("箭矢"));
            Assert.That(_arena.TryCast(SkillKind.Bolt, true), Is.True);
            var arrow = FirstProjectileRoot();
            Assert.That(arrow.GetComponent<MeshFilter>().sharedMesh.name, Does.Contain("Hero Arrow"));
            Assert.That(arrow.GetComponent<Renderer>().sharedMaterial.shader.name, Is.EqualTo("Sanmon/Enemy Facets"));
            var position = arrow.position;
            _arena.TickSimulation(0.1f, Vector2.zero);
            Assert.That(Vector3.Distance(arrow.position, position), Is.EqualTo(_arena.SkillCatalog.Resolve(SkillKind.Bolt, 0).projectileSpeed * 0.1f).Within(0.001f));
            for (var i = 0; i < 20; i++) _arena.TickSimulation(0.1f, Vector2.zero);
            Assert.That(_arena.ProjectileCount, Is.Zero);
            _arena.GiveSkill(SkillKind.Missile);
            _arena.TryCast(SkillKind.Missile, true);
            Assert.That(FirstProjectileRoot(), Is.SameAs(arrow));
            Assert.That(arrow.GetComponent<Renderer>().enabled, Is.False);
            _arena.RemoveSkill(SkillKind.Missile);
            _arena.ResetSkillCooldowns(SkillKind.Bolt);
            _arena.TryCast(SkillKind.Bolt, true);
            Assert.That(FirstProjectileRoot(), Is.SameAs(arrow));
            Assert.That(arrow.GetComponent<Renderer>().enabled, Is.True);
            Assert.That(arrow.GetComponent<Renderer>().sharedMaterial.shader.name, Is.EqualTo("Sanmon/Enemy Facets"));
            yield return null;
        }

        private Transform FirstProjectileRoot()
        {
            var field = typeof(Arena).GetField("_projectiles", BindingFlags.Instance | BindingFlags.NonPublic);
            var projectiles = (IEnumerable)field.GetValue(_arena);
            foreach (var projectile in projectiles)
                return (Transform)projectile.GetType().GetField("root").GetValue(projectile);
            Assert.Fail("Expected a live projectile.");
            return null;
        }
    }
}
