using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public void SetHealth(float health)
        {
            Stats.Health = FiniteClamp(health, 0, Stats.MaxHealth);
            if (Stats.Health <= 0) EndRun(false);
            RefreshHud(true);
        }

        public void Revive()
        {
            Stats.Health = Stats.MaxHealth;
            HasEnded = HasWon = IsPaused = false;
            _invulnerableUntil = Stats.Elapsed + 3;
            ApplyTimeScale();
            Burst(PlayerPosition, 4, Palette.Player);
            Toast("复活 / 3 秒保护");
            LogInfo("[战斗] 玩家复活，保护3秒");
            RefreshHud(true);
        }

        public void HurtPlayer(float damage)
        {
            damage = FiniteClamp(damage, 0, 10000);
            if (HasEnded || Stats.GodMode || Stats.Elapsed < _invulnerableUntil) return;
            _invulnerableUntil = Stats.Elapsed + 0.65f;
            _shake = 0.22f;
            PlayTone(1);
            EmitCombatText(PlayerPosition + Vector3.up * 2.4f, Mathf.Min(damage, Stats.Health), 2);
            SetHealth(Stats.Health - damage);
        }

        public void Teleport(ArenaPoint point)
        {
            if (!IsFinite(point.x) || !IsFinite(point.z)) throw new ArgumentException("Position must be finite.");
            Burst(PlayerPosition, 2, Palette.Player);
            _player.position = Constrain(point.Position, 0.5f);
            Burst(PlayerPosition, 2, Palette.Player);
        }

        public void MoveFor(Vector2 direction, float seconds)
        {
            if (!IsFinite(direction.x) || !IsFinite(direction.y)) throw new ArgumentException("Direction must be finite.");
            _moveOverride = Vector2.ClampMagnitude(direction, 1);
            _moveOverrideRemaining = FiniteClamp(seconds, 0, 10);
        }

        public bool Dash()
        {
            if (IsInMainMenu || IsPaused || IsChoosingReward || HasEnded || Stats.Elapsed < _dashReadyAt) return false;
            var stats = Parameters(SkillKind.Dash);
            _dashDirection = _facing;
            _dashUntil = Stats.Elapsed + stats.duration;
            _dashReadyAt = Stats.Elapsed + stats.cooldown;
            _invulnerableUntil = Mathf.Max(_invulnerableUntil, Stats.Elapsed + stats.invulnerabilityDuration);
            DamageArea(PlayerPosition, stats, SkillKind.Dash);
            if (stats.healing > 0) SetHealth(Mathf.Min(Stats.MaxHealth, Stats.Health + stats.healing));
            Burst(PlayerPosition, stats.radius, stats.color);
            _nextDashGhostAt = Stats.Elapsed;
            EmitDashGhost(stats.color);
            EmitAccentParticles(PlayerPosition + Vector3.up * 0.3f, stats.color, 12, 0.4f, 2);
            PlayTone(0);
            return true;
        }

    }
}
