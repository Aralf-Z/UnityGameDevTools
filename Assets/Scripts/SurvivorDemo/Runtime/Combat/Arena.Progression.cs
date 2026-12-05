using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public readonly struct RewardChoice
    {
        public readonly RewardKind kind;
        public readonly SkillKind skill;
        public readonly int modificationIndex;

        public RewardChoice(RewardKind kind, SkillKind skill, int modificationIndex = -1)
        {
            this.kind = kind;
            this.skill = skill;
            this.modificationIndex = modificationIndex;
        }
    }

    public sealed partial class Arena
    {
        private readonly Queue<RewardKind> _pendingRewards = new();
        private readonly List<RewardChoice> _rewardChoices = new();
        private int _highestRewardLevel = 1;

        public IReadOnlyList<RewardChoice> RewardChoices => _rewardChoices;
        public int SkillLevel(SkillKind skill) => HasSkill(skill) ? 1 + ModificationCount(skill) : 0;
        public bool HasSkill(SkillKind skill) => skill == SkillKind.Dash || (_skillLevels[(int)skill] > 0 && _skills.Get(skill).enabled);
        public int ModificationMask(SkillKind skill) => skill == SkillKind.Dash ? _dodgeTraits : _skillModifications[(int)skill];
        private SkillStats Parameters(SkillKind skill) => _skills.Resolve(skill, ModificationMask(skill));
        private string SkillName(SkillKind skill) => _skills.Get(skill).displayName;
        private float SkillInterval(SkillKind skill) => Parameters(skill).cooldown * CooldownMultiplier;
        public float SkillCooldown(SkillKind skill) => skill == SkillKind.Dash ? DodgeCooldown : Mathf.Max(0, _readyAt[(int)skill] - Stats.Elapsed);

        public int ModificationCount(SkillKind skill)
        {
            var mask = ModificationMask(skill);
            var count = 0;
            while (mask != 0) { count += mask & 1; mask >>= 1; }
            return count;
        }

        private void ResetProgression()
        {
            Array.Clear(_skillLevels, 0, _skillLevels.Length);
            Array.Clear(_skillModifications, 0, _skillModifications.Length);
            Array.Clear(_readyAt, 0, _readyAt.Length);
            ResetDodgeGrowth();
            _skillLevels[(int)Characters.StartingSkill(Character)] = 1;
            _pendingRewards.Clear();
            _rewardChoices.Clear();
            PendingModifications = PendingSkills = 0;
            _highestRewardLevel = 1;
            Stats.ExperienceRequired = _levels.Get(2).totalExperience;
            QueueLevelRewards(1);
            EnsureRewardChoices();
        }

        private void QueueLevelRewards(int level)
        {
            var definition = _levels.Get(level);
            // 同一等级先获取技能, 再从更新后的已拥有技能池选择改造.
            for (var i = 0; i < definition.skillRewards; i++)
            {
                _pendingRewards.Enqueue(RewardKind.Skill);
                PendingSkills++;
            }
            for (var i = 0; i < definition.modificationRewards; i++)
            {
                _pendingRewards.Enqueue(RewardKind.Modification);
                PendingModifications++;
            }
            if (Character == CharacterKind.FireMage && level % 10 == 0)
            {
                _pendingRewards.Enqueue(RewardKind.Modification);
                PendingModifications++;
            }
            QueueDodgeReward(level);
        }

        public void AddExperience(int amount)
        {
            Stats.Experience = (int)Math.Min((long)Stats.Experience + Math.Max(0, amount), int.MaxValue);
            var levelsGained = 0;
            while (Stats.Level < _levels.MaxLevel && Stats.Experience >= Stats.ExperienceRequired)
            {
                Stats.Level++;
                var definition = _levels.Get(Stats.Level);
                Stats.ExperienceRequired = _levels.Get(Stats.Level + 1).totalExperience;
                if (Stats.Level > _highestRewardLevel)
                {
                    Stats.MaxHealth += definition.maxHealthGain;
                    Stats.HealthRegenerationPerSecond += definition.healthRegenerationGain * RegenerationMultiplier;
                    Stats.BaseDamage += definition.baseDamageGain;
                    QueueLevelRewards(Stats.Level);
                    _highestRewardLevel = Stats.Level;
                }
                levelsGained++;
            }
            if (levelsGained == 0) return;
            EnsureRewardChoices();
            Burst(PlayerPosition, 4, Palette.Gold);
            Toast("LEVEL " + Stats.Level + "  /  选择技能或改造");
            PlayTone(2);
            ApplyTimeScale();
            RefreshHud(true);
            LogInfo($"[成长] 升至{Stats.Level}级，累计经验{Stats.Experience}");
        }

        private void EnsureRewardChoices()
        {
            if (_rewardChoices.Count > 0) return;
            while (_pendingRewards.Count > 0)
            {
                var kind = _pendingRewards.Peek();
                var candidates = BuildRewardCandidates(kind);
                while (candidates.Count > 0 && _rewardChoices.Count < 3)
                {
                    var index = _random.Next(candidates.Count);
                    _rewardChoices.Add(candidates[index]);
                    candidates.RemoveAt(index);
                }
                if (_rewardChoices.Count > 0)
                {
                    ResetRewardPresentation();
                    return;
                }
                ConsumeReward();
            }
        }

        private List<RewardChoice> BuildRewardCandidates(RewardKind kind)
        {
            if (kind == RewardKind.DodgeModification) return BuildDodgeCandidates();
            var candidates = new List<RewardChoice>();
            var count = Skills.COMBAT_SKILL_COUNT;
            for (var i = 0; i < count; i++)
            {
                var skill = (SkillKind)i;
                if (kind == RewardKind.Skill)
                {
                    if (_skills.Get(skill).enabled && !HasSkill(skill)) candidates.Add(new RewardChoice(kind, skill));
                    continue;
                }
                if (!HasSkill(skill)) continue;
                var available = new List<int>();
                var modifications = _skills.Get(skill).modifications;
                for (var j = 0; j < modifications.Length; j++)
                    if (modifications[j].enabled && (ModificationMask(skill) & (1 << j)) == 0) available.Add(j);
                if (available.Count == 0) continue;
                var modification = available[_random.Next(available.Count)];
                candidates.Add(new RewardChoice(kind, skill, modification));
            }
            return candidates;
        }

        public bool ChooseReward(int index)
        {
            if (!IsChoosingReward || index < 0 || index >= _rewardChoices.Count) return false;
            var choice = _rewardChoices[index];
            var rewardName = SkillName(choice.skill);
            if (choice.kind != RewardKind.Skill) rewardName += " / " + _skills.Get(choice.skill).modifications[choice.modificationIndex].displayName;
            var previousStats = SnapshotSkillStats();
            if (choice.kind == RewardKind.Skill)
            {
                if (HasSkill(choice.skill) || !_skills.Get(choice.skill).enabled) return false;
                _skillLevels[(int)choice.skill] = 1;
                Toast("获得技能 / " + SkillName(choice.skill));
            }
            else
            {
                if (!HasSkill(choice.skill) || (ModificationMask(choice.skill) & (1 << choice.modificationIndex)) != 0) return false;
                SetModificationMask(choice.skill, ModificationMask(choice.skill) | (1 << choice.modificationIndex));
                if (choice.kind == RewardKind.DodgeModification)
                    _dodgeTraitLevels[choice.modificationIndex] = _pendingDodgeLevels.Peek();
                Toast(SkillName(choice.skill) + " / " + _skills.Get(choice.skill).modifications[choice.modificationIndex].displayName);
            }
            ConsumeReward();
            _rewardChoices.Clear();
            RefreshActiveSkillEffects(previousStats);
            EnsureRewardChoices();
            ApplyTimeScale();
            RefreshHud(true);
            var kind = choice.kind == RewardKind.Skill
                ? "获得技能"
                : "获得改造";
            LogInfo($"[成长] {kind}：{rewardName}");
            return true;
        }

        private void ConsumeReward()
        {
            var kind = _pendingRewards.Dequeue();
            if (kind == RewardKind.Skill) PendingSkills--;
            else if (kind == RewardKind.Modification) PendingModifications--;
            else
            {
                _pendingDodgeLevels.Dequeue();
                PendingDodgeModifications--;
            }
        }

        /// <summary> 调试接口: 按配置顺序应用改造或闪避特性; 闪避始终保留. </summary>
        public void SetSkillLevel(SkillKind skill, int level)
        {
            var previousStats = SnapshotSkillStats();
            level = Mathf.Clamp(level, skill == SkillKind.Dash ? 1 : 0, Skills.ModificationLimit(skill) + 1);
            _skillLevels[(int)skill] = level > 0 ? 1 : 0;
            SetModificationMask(skill, 0);
            var remaining = level - 1;
            for (var i = 0; i < Skills.ModificationLimit(skill) && remaining > 0; i++)
            {
                if (!_skills.Get(skill).modifications[i].enabled) continue;
                SetModificationMask(skill, ModificationMask(skill) | (1 << i));
                remaining--;
            }
            RefreshActiveSkillEffects(previousStats);
            _rewardChoices.Clear();
            EnsureRewardChoices();
            ApplyTimeScale();
            RefreshHud(true);
            LogInfo($"[成长] 设置技能：{DescribeSkill(skill)}，等级{SkillLevel(skill)}");
        }
    }
}
