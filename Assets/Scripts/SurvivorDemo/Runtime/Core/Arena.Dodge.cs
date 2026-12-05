using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public int DodgeTraitCount
        {
            get
            {
                var count = 0;
                var traits = _skills.dash.modifications;
                for (var i = 0; i < traits.Length; i++)
                    if (traits[i].enabled && (_dodgeTraits & (1 << i)) != 0) count++;
                return count;
            }
        }
        public float DodgeCooldown => Mathf.Max(0, _dashReadyAt - Stats.Elapsed);
        public int DodgeTraitLimit
        {
            get
            {
                var count = 0;
                foreach (var trait in _skills.dash.modifications)
                    if (trait.enabled) count++;
                return count;
            }
        }
        public int PendingDodgeModifications { get; private set; }

        private int _dodgeTraits; // 独立闪避特性, 不占战斗技能和改造奖励.
        private readonly int[] _dodgeTraitLevels = new int[Skills.DODGE_TRAIT_COUNT];
        private readonly Queue<int> _pendingDodgeLevels = new();

        public bool Dash()
        {
            if (!CanSimulate || DodgeCooldown > 0) return false;
            var stats = Parameters(SkillKind.Dash);
            _dashDirection = _facing;
            _dashUntil = Stats.Elapsed + stats.duration;
            _dashReadyAt = Stats.Elapsed + SkillInterval(SkillKind.Dash);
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

        private void QueueDodgeReward(int level)
        {
            if (Character != CharacterKind.Ranger) return;
            var interval = _skills.dodgeGrowth.levelInterval;
            if (level % interval != 0 || DodgeTraitCount + PendingDodgeModifications >= DodgeTraitLimit) return;
            _pendingRewards.Enqueue(RewardKind.DodgeModification);
            _pendingDodgeLevels.Enqueue(level);
            PendingDodgeModifications++;
        }

        private List<RewardChoice> BuildDodgeCandidates()
        {
            var candidates = new List<RewardChoice>();
            var traits = _skills.dash.modifications;
            for (var i = 0; i < traits.Length; i++)
                if (traits[i].enabled && (_dodgeTraits & (1 << i)) == 0)
                    candidates.Add(new RewardChoice(RewardKind.DodgeModification, SkillKind.Dash, i));
            return candidates;
        }

        private void ResetDodgeGrowth()
        {
            _dodgeTraits = 0;
            Array.Clear(_dodgeTraitLevels, 0, _dodgeTraitLevels.Length);
            ClearPendingDodgeRewards();
        }

        private void ClearPendingDodgeRewards()
        {
            _pendingDodgeLevels.Clear();
            PendingDodgeModifications = 0;
        }

        private void RemapDodgeHistory(SkillDefinition previous, SkillDefinition next)
        {
            var levels = (int[])_dodgeTraitLevels.Clone();
            Array.Clear(_dodgeTraitLevels, 0, _dodgeTraitLevels.Length);
            for (var i = 0; i < next.modifications.Length; i++)
            {
                var oldIndex = Array.FindIndex(previous.modifications, item => item.id == next.modifications[i].id);
                if (oldIndex >= 0) _dodgeTraitLevels[i] = levels[oldIndex];
            }
        }

        private void SetModificationMask(SkillKind skill, int mask)
        {
            if (skill == SkillKind.Dash)
            {
                _dodgeTraits = mask;
                for (var i = 0; i < _dodgeTraitLevels.Length; i++)
                    if ((mask & (1 << i)) == 0) _dodgeTraitLevels[i] = 0;
            }
            else _skillModifications[(int)skill] = mask;
        }
    }
}
