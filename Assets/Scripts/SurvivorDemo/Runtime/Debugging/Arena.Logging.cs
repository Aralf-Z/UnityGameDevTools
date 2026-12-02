using System.Collections.Generic;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private void LogInfo(string message) => DemoLog.Info(message, this);

        // 在开局, 波次结束和成长变化时记录快照, 不在每帧或每次拾取时输出.
        private void LogRunState(string message)
        {
            var experience = $"累计经验{Stats.Experience}";
            if (Stats.Level >= _levels.MaxLevel) experience += "（已满级）";
            else experience += $"/{Stats.ExperienceRequired}";
            LogInfo($"{message}，等级{Stats.Level}，{experience}，生命{Stats.Health:0.#}/{Stats.MaxHealth:0.#}，击杀{Stats.Kills}，积分{Stats.Score}");
        }

        private string DescribeLoadout()
        {
            var skills = new List<string>();
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                var skill = (SkillKind)i;
                if (HasSkill(skill)) skills.Add(DescribeSkill(skill));
            }
            if (skills.Count == 0) return "无";

            return string.Join("；", skills);
        }

        private string DescribeSkill(SkillKind skill)
        {
            var definition = _skills.Get(skill);
            var modifications = new List<string>();
            var mask = ModificationMask(skill);
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                if ((mask & (1 << i)) != 0) modifications.Add(definition.modifications[i].displayName);
            }
            if (modifications.Count == 0) return definition.displayName;

            return definition.displayName + "（" + string.Join("、", modifications) + "）";
        }

        private void LogWaveStarted()
        {
            var kind = _waves.IsLargeWave(Stats.Wave)
                ? "大波"
                : "小波";
            LogInfo($"[战斗] 第{Stats.Wave}波开始（{kind}）");
        }

        private void LogRewardChoices()
        {
            var choices = new List<string>();
            for (var i = 0; i < _rewardChoices.Count; i++)
            {
                var choice = _rewardChoices[i];
                var name = SkillName(choice.skill);
                if (choice.kind == RewardKind.Modification) name += " / " + _skills.Get(choice.skill).modifications[choice.modificationIndex].displayName;
                choices.Add($"{i + 1}. {name}");
            }
            var kind = IsChoosingSkill
                ? "技能"
                : "改造";
            LogInfo($"[成长] 选择{kind}：{string.Join("；", choices)}");
        }
    }
}
