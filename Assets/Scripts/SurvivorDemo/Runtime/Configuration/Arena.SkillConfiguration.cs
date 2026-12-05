using Newtonsoft.Json;
using System;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public bool ApplySkillConfiguration(string json)
        {
            if (!_initialized) return false;
            var next = Skills.Parse(json);
            var canonicalJson = JsonConvert.SerializeObject(next);
            if (canonicalJson == _skillConfigurationJson) return false;
            var previousStats = SnapshotSkillStats();
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                var oldDefinition = _skills.Get((SkillKind)i);
                var nextDefinition = next.Get((SkillKind)i);
                if ((SkillKind)i == SkillKind.Dash) RemapDodgeHistory(oldDefinition, nextDefinition);
                var mask = 0;
                for (var oldIndex = 0; oldIndex < oldDefinition.modifications.Length; oldIndex++)
                {
                    if ((ModificationMask((SkillKind)i) & (1 << oldIndex)) == 0) continue;
                    var id = oldDefinition.modifications[oldIndex].id;
                    var nextIndex = Array.FindIndex(nextDefinition.modifications, item => item.id == id);
                    if (nextIndex >= 0) mask |= 1 << nextIndex;
                }
                SetModificationMask((SkillKind)i, mask);
            }
            _skills = next;
            RefreshActiveSkillEffects(previousStats);
            _rewardChoices.Clear();
            EnsureRewardChoices();
            _skillConfigurationJson = canonicalJson;
            ApplyTimeScale();
            RefreshHud(true);
            LogInfo("[配置] 技能配置已更新");
            return true;
        }

        public bool ApplyLevelConfiguration(string json)
        {
            if (!_initialized) return false;
            var next = Levels.Parse(json);
            var canonicalJson = JsonConvert.SerializeObject(next);
            if (canonicalJson == _levelConfigurationJson) return false;
            _levels = next;
            Stats.MaxHealth = next.MaxHealthAtLevel(_highestRewardLevel);
            Stats.Health = Mathf.Min(Stats.Health, Stats.MaxHealth);
            Stats.HealthRegenerationPerSecond = next.HealthRegenerationAtLevel(_highestRewardLevel) * RegenerationMultiplier;
            Stats.BaseDamage = next.BaseDamageAtLevel(_highestRewardLevel);
            Stats.Level = Mathf.Min(Stats.Level, _levels.LevelAtTotalExperience(Stats.Experience));
            Stats.ExperienceRequired = _levels.Get(Stats.Level + 1).totalExperience;
            _levelConfigurationJson = canonicalJson;
            // 已发放的选择次数保留, 修改后的奖励配置从后续升级开始使用.
            AddExperience(0);
            RefreshHud(true);
            LogInfo("[配置] 等级配置已更新");
            return true;
        }

        private SkillStats[] SnapshotSkillStats()
        {
            var result = new SkillStats[Skills.SKILL_COUNT];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = Parameters((SkillKind)i).Copy();
                result[i].cooldown = SkillInterval((SkillKind)i);
                if ((SkillKind)i == SkillKind.Orbit) result[i].hitInterval *= CooldownMultiplier;
            }
            return result;
        }

        private void RefreshActiveSkillEffects(SkillStats[] previous)
        {
            var next = SnapshotSkillStats();
            for (var i = 0; i < next.Length; i++)
                _readyAt[i] = RescaleDeadline(_readyAt[i], previous[i].cooldown, next[i].cooldown);
            var dash = (int)SkillKind.Dash;
            _dashReadyAt = RescaleDeadline(_dashReadyAt, previous[dash].cooldown, next[dash].cooldown);
            if (_dashUntil > Stats.Elapsed) _dashUntil = RescaleDeadline(_dashUntil, previous[dash].duration, next[dash].duration);
            RefreshBoltVolleys(previous[(int)SkillKind.Bolt], next[(int)SkillKind.Bolt]);
            if (!HasSkill(SkillKind.Missile)) ClearMissileLaunches();
            RefreshProjectiles(next);
            RefreshFrostConfiguration(next[(int)SkillKind.Frost]);
            RefreshDamageZoneConfiguration(next);
            foreach (var enemy in _enemies)
            {
                enemy.orbitAt = RescaleDeadline(enemy.orbitAt, previous[(int)SkillKind.Orbit].hitInterval, next[(int)SkillKind.Orbit].hitInterval);
                enemy.knockbackDecay = next[(int)SkillKind.Nova].knockbackDecay;
                RefreshEnemyDebuffs(enemy, previous, next);
            }
            foreach (var zone in _frostZones)
                foreach (var enemy in _enemies)
                    if ((enemy.root.position - zone.position).sqrMagnitude <= zone.radius * zone.radius)
                        ApplyDebuffs(enemy, zone.debuffs, SkillKind.Frost, zone.expiresAt);
            ConfigureOrbiters();
            RefreshPresetIconColors();
        }

        private void RefreshBoltVolleys(SkillStats previous, SkillStats next)
        {
            if (_boltFollowUpAt < 0) return;
            var fired = previous.volleyCount - _boltVolleysRemaining;
            _boltVolleysRemaining = Mathf.Max(0, next.volleyCount - fired);
            _boltFollowUpAt = !HasSkill(SkillKind.Bolt) || _boltVolleysRemaining == 0
                ? -1
                : RescaleDeadline(_boltFollowUpAt, previous.volleyInterval, next.volleyInterval);
        }

        private void RefreshProjectiles(SkillStats[] next)
        {
            for (var i = _projectiles.Count - 1; i >= 0; i--)
            {
                var projectile = _projectiles[i];
                var stats = next[(int)projectile.source];
                projectile.life = stats.projectileLifetime - (Stats.Elapsed - projectile.createdAt);
                if (!HasSkill(projectile.source) || projectile.life <= 0)
                {
                    ReleaseProjectileVisuals(projectile);
                    projectile.root.gameObject.SetActive(false);
                    _projectilePool.Push(projectile);
                    _projectiles.RemoveAt(i);
                    continue;
                }
                projectile.damageMultiplier = stats.damageMultiplier;
                projectile.speed = stats.projectileSpeed;
                projectile.homingRange = stats.homingRange;
                projectile.debuffs = stats.debuffs;
                projectile.explosionRadius = projectile.source == SkillKind.Missile ? stats.radius : 0;
                if (projectile.source == SkillKind.Bolt) _enemyVisuals.TintArrow(projectile.body, stats.color);
                else projectile.body.sharedMaterial = MaterialFor(stats.color);
                if (projectile.visual != null) TintMissileVisual(projectile.visual, stats.color);
                if (projectile.boltVisual != null) TintBoltVisual(projectile.boltVisual, stats.color);
            }
        }

        private void RefreshDamageZoneConfiguration(SkillStats[] next)
        {
            for (var i = _damageZones.Count - 1; i >= 0; i--)
            {
                var zone = _damageZones[i];
                var stats = next[(int)zone.source];
                zone.expiresAt = zone.createdAt + stats.duration;
                if (!HasSkill(zone.source) || zone.expiresAt <= Stats.Elapsed)
                {
                    RecycleRing(zone.ring);
                    ReleaseZoneVisual(zone);
                    _damageZones.RemoveAt(i);
                    continue;
                }
                zone.nextDamageAt = RescaleDeadline(zone.nextDamageAt, zone.stats.tickInterval, stats.tickInterval);
                zone.stats = stats;
                if (zone.ring == null) continue;
                zone.ring.radius = stats.radius;
                zone.ring.duration = stats.duration;
                zone.ring.expiresAt = zone.expiresAt;
                zone.ring.life = zone.expiresAt - Stats.Elapsed;
                zone.ring.color = Palette.Alpha(stats.color, 0.65f);
                zone.ring.line.transform.localScale = new Vector3(stats.radius, 1, stats.radius);
            }
        }
    }
}
