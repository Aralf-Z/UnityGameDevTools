using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private void TryAutoCast(SkillKind skill, float radius)
        {
            if (SkillLevel(skill) == 0 || SkillCooldown(skill) > 0) return;
            foreach (var enemy in _enemies)
            {
                if ((enemy.root.position - PlayerPosition).sqrMagnitude > radius * radius) continue;
                if (skill == SkillKind.Bolt)
                {
                    FireBolts(false);
                    _readyAt[(int)skill] = Stats.Elapsed + SkillInterval(skill);
                }
                else TryCast(skill);
                return;
            }
        }

        public bool TryCast(SkillKind skill, bool force = false)
        {
            if (skill == SkillKind.Dash) return Dash();
            var level = SkillLevel(skill);
            if (level == 0 || (!force && (IsInMainMenu || IsPaused || IsChoosingReward || HasEnded || SkillCooldown(skill) > 0))) return false;
            if (skill == SkillKind.Bolt) FireBolts(true);
            else if (skill == SkillKind.Orbit) Burst(PlayerPosition, Parameters(skill).radius, Parameters(skill).color);
            else if (skill == SkillKind.Nova) CastShockwave();
            else if (skill == SkillKind.Frost && !CastFrostZone()) return false;
            else if (skill == SkillKind.Lightning && !CastLightning()) return false;
            else if (skill == SkillKind.Flame && !CastDamageZone(skill, true)) return false;
            else if (skill == SkillKind.Missile && !FireMissiles()) return false;
            else if (skill == SkillKind.Venom && !CastDamageZone(skill, false)) return false;
            _readyAt[(int)skill] = Stats.Elapsed + SkillInterval(skill);
            return true;
        }

        private void CastShockwave()
        {
            var stats = Parameters(SkillKind.Nova);
            var origin = PlayerPosition;
            var radius = stats.radius;
            for (var i = _enemies.Count - 1; i >= 0; i--)
            {
                var enemy = _enemies[i];
                var away = enemy.root.position - origin;
                if (away.sqrMagnitude > radius * radius) continue;
                var direction = away.sqrMagnitude > 0.001f ? away.normalized : _facing;
                enemy.knockbackVelocity = direction * stats.knockback * (_enemyCatalog.Get(enemy.id).heavy ? stats.heavyKnockbackMultiplier : 1);
                enemy.knockbackDecay = stats.knockbackDecay;
                ApplyDebuffs(enemy, stats.debuffs, SkillKind.Nova);
                DamageEnemy(i, stats.damageMultiplier * Stats.BaseDamage);
            }
            Burst(origin, radius, stats.color, 0.5f);
            Burst(origin, radius * 0.75f, Palette.Alpha(stats.color, 0.6f), 0.65f);
            EmitNovaVisual(origin, radius, stats.color);
            EmitAccentParticles(origin + Vector3.up * 0.15f, stats.color, 28, radius * 0.2f, 6);
            _shake = Mathf.Max(_shake, 0.13f);
            PlayTone(3);
        }

        private bool CastFrostZone()
        {
            if (_frostZones.Count >= 8) return false;
            var stats = Parameters(SkillKind.Frost);
            var origin = PlayerPosition;
            var radius = stats.radius;
            var duration = stats.duration;
            var zone = new FrostZone
            {
                position = origin, radius = radius, createdAt = Stats.Elapsed, expiresAt = Stats.Elapsed + duration,
                nextDamageAt = Stats.Elapsed, damageMultiplier = stats.damageMultiplier,
                tickInterval = stats.tickInterval, debuffs = stats.debuffs, color = stats.color, visual = GetFrostVisual()
            };
            Burst(origin, radius, stats.color, 0.55f);
            zone.outer = Burst(origin, radius, Palette.Alpha(stats.color, 0.8f), duration, true);
            zone.middle = Burst(origin, radius * 0.66f, Palette.Alpha(stats.color, 0.3f), duration, true);
            zone.inner = Burst(origin, radius * 0.33f, Palette.Alpha(stats.color, 0.2f), duration, true);
            _frostZones.Add(zone);
            UpdateFrostVisual(zone);
            EmitAccentParticles(origin + Vector3.up * 0.25f, stats.color, 24, radius * 0.8f, 0.8f);
            _shake = Mathf.Max(_shake, 0.05f);
            PlayTone(0);
            return true;
        }

        private void TickFrostZones()
        {
            for (var i = _frostZones.Count - 1; i >= 0; i--)
            {
                var zone = _frostZones[i];
                if (Stats.Elapsed >= zone.expiresAt) { ReleaseFrostVisual(zone); _frostZones.RemoveAt(i); continue; }
                UpdateFrostVisual(zone);
                var dealDamage = Stats.Elapsed >= zone.nextDamageAt;
                if (dealDamage) { zone.nextDamageAt = Stats.Elapsed + zone.tickInterval; _frostZones[i] = zone; }
                for (var j = _enemies.Count - 1; j >= 0; j--)
                {
                    var enemy = _enemies[j];
                    if ((enemy.root.position - zone.position).sqrMagnitude > zone.radius * zone.radius) continue;
                    ApplyDebuffs(enemy, zone.debuffs, SkillKind.Frost, zone.expiresAt);
                    if (dealDamage) DamageEnemy(j, zone.damageMultiplier * Stats.BaseDamage);
                }
            }
        }

    }
}
