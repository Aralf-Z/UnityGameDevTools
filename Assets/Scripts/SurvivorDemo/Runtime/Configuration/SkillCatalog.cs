using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    [Serializable]
    public sealed class DodgeGrowthConfig
    {
        public string passiveName = "敏捷";
        public int levelInterval = 5;
    }

    [Serializable]
    public sealed class SkillModification
    {
        public string id;
        public bool enabled = true;
        public string displayName = "新改造";
        [TextArea] public string additionalDescription = "";
        public string effectColor = "";
        public SkillValueOverride[] overrides = Array.Empty<SkillValueOverride>();
        public DebuffConfig[] debuffOverrides = Array.Empty<DebuffConfig>();
    }

    [Serializable]
    public sealed class SkillDefinition
    {
        public string id;
        public bool enabled = true;
        public string displayName;
        [TextArea] public string description;
        public SkillStats baseStats = new();
        public SkillModification[] modifications = new SkillModification[Skills.MODIFICATION_COUNT];
    }

    [Serializable]
    public sealed class SkillCatalog
    {
        public int version = 3;
        public SkillDefinition[] skills;
        public SkillDefinition dash;
        public DodgeGrowthConfig dodgeGrowth = new();
        [NonSerialized] private SkillDefinition[] _ordered;
        [NonSerialized] private SkillStats[][] _resolved;

        public SkillDefinition Get(SkillKind skill)
        {
            if (_ordered == null) Rebuild();
            return _ordered[(int)skill];
        }

        /// <summary> 每位表示一项已获得改造, 多项改造按配置顺序叠加, 不要求逐阶解锁. </summary>
        public SkillStats Resolve(SkillKind skill, int modificationMask)
        {
            if (_resolved == null) Rebuild();
            return _resolved[(int)skill][modificationMask & Skills.ModificationBits(skill)];
        }

        public string Description(SkillKind skill, int modificationMask)
        {
            var definition = Get(skill);
            var text = new StringBuilder(definition.description ?? "");
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                var modification = definition.modifications[i];
                if ((modificationMask & (1 << i)) == 0 || !modification.enabled) continue;
                text.Append("\n").Append(modification.displayName).Append(": ").Append(modification.additionalDescription);
            }
            return text.ToString();
        }

        public void Rebuild()
        {
            if (dodgeGrowth == null || string.IsNullOrWhiteSpace(dodgeGrowth.passiveName) || dodgeGrowth.levelInterval < 1)
                throw new ArgumentException("闪避成长必须配置被动名称和正整数等级间隔。");
            if (version != 3 || skills == null || skills.Length != Skills.COMBAT_SKILL_COUNT || dash == null)
                throw new ArgumentException("技能配置版本必须为 3, 包含 8 个战斗技能以及独立的 Dash 配置。");
            var ordered = new SkillDefinition[Skills.SKILL_COUNT];
            foreach (var definition in skills)
            {
                var kind = ParseKind(definition);
                if (kind == SkillKind.Dash) throw new ArgumentException("Dash 必须放在独立的 dash 配置中。");
                AddDefinition(ordered, kind, definition);
            }
            if (ParseKind(dash) != SkillKind.Dash) throw new ArgumentException("闪避配置的 id 必须为 Dash。");
            if (!dash.enabled) throw new ArgumentException("闪避必须保持启用。");
            AddDefinition(ordered, SkillKind.Dash, dash);
            var resolved = new SkillStats[Skills.SKILL_COUNT][];
            for (var i = 0; i < ordered.Length; i++)
            {
                var definition = ordered[i];
                ValidateDefinition(definition, (SkillKind)i);
                var allModifications = Skills.ModificationBits((SkillKind)i);
                resolved[i] = new SkillStats[allModifications + 1];
                for (var mask = 0; mask <= allModifications; mask++)
                    resolved[i][mask] = ResolveDefinition(definition, (SkillKind)i, mask);
            }
            _ordered = ordered;
            _resolved = resolved;
        }

        private static SkillKind ParseKind(SkillDefinition definition)
        {
            if (definition == null || !Enum.TryParse(definition.id, false, out SkillKind kind) || !Enum.IsDefined(typeof(SkillKind), kind))
                throw new ArgumentException("技能 id 无效。");
            return kind;
        }

        private static void AddDefinition(SkillDefinition[] ordered, SkillKind kind, SkillDefinition definition)
        {
            if (ordered[(int)kind] != null) throw new ArgumentException("重复的技能 id: " + definition.id);
            ordered[(int)kind] = definition;
        }

        private static void ValidateDefinition(SkillDefinition definition, SkillKind kind)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.displayName) || definition.baseStats == null)
                throw new ArgumentException(kind + " 缺少名称或基础数值。");
            var modificationCount = Skills.ModificationLimit(kind);
            if (definition.modifications == null || definition.modifications.Length != modificationCount)
                throw new ArgumentException(kind + " 必须配置 " + modificationCount + " 项改造或闪避特性。");
            var ids = new HashSet<string>();
            foreach (var modification in definition.modifications)
            {
                if (modification == null || string.IsNullOrWhiteSpace(modification.id) || !ids.Add(modification.id))
                    throw new ArgumentException(kind + " 的改造 id 必须非空且唯一。");
                if (string.IsNullOrWhiteSpace(modification.displayName)) throw new ArgumentException(kind + " 的改造缺少名称。");
                Skills.ValidateDebuffs(modification.debuffOverrides);
            }
            Skills.ValidateDebuffs(definition.baseStats.debuffs);
        }

        private static SkillStats ResolveDefinition(SkillDefinition definition, SkillKind kind, int mask)
        {
            var stats = definition.baseStats.Copy();
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                var modification = definition.modifications[i];
                if ((mask & (1 << i)) == 0 || !modification.enabled) continue;
                ApplyModification(stats, kind, modification);
            }
            Skills.ValidateStats(kind, stats);
            return stats;
        }

        private static void ApplyModification(SkillStats stats, SkillKind kind, SkillModification modification)
        {
            var seen = new HashSet<SkillParameter>();
            foreach (var change in modification.overrides ?? Array.Empty<SkillValueOverride>())
            {
                if (change == null || !Enum.TryParse(change.parameter, false, out SkillParameter parameter) || Array.IndexOf(Skills.Parameters(kind), parameter) < 0)
                    throw new ArgumentException(kind + " 的改造包含无效参数。");
                if (!seen.Add(parameter)) throw new ArgumentException(modification.displayName + " 重复覆盖 " + parameter);
                if (!Arena.IsFinite(change.value)) throw new ArgumentException("改造数值必须是有限数字。");
                var value = change.operation switch
                {
                    "Set" => change.value,
                    "Add" => stats.Get(parameter) + change.value,
                    "Multiply" => stats.Get(parameter) * change.value,
                    _ => throw new ArgumentException("改造方式必须为 Set、Add 或 Multiply。")
                };
                Skills.ValidateValue(parameter, value);
                stats.Set(parameter, value);
            }
            if (!string.IsNullOrWhiteSpace(modification.effectColor)) stats.effectColor = modification.effectColor;
            var debuffs = new List<DebuffConfig>(stats.debuffs);
            foreach (var debuff in modification.debuffOverrides ?? Array.Empty<DebuffConfig>())
            {
                debuffs.RemoveAll(item => item.type == debuff.type);
                if (debuff.enabled) debuffs.Add(debuff);
            }
            stats.debuffs = debuffs.ToArray();
        }
    }
}
