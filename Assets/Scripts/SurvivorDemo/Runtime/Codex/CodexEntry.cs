using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public enum CodexCategory { Character = 0, Enemy = 1, Skill = 2, EnemySkill = 3 }

    /// <summary> 图鉴只展示基础配置, 不受当前对局等级和改造影响. </summary>
    public sealed class CodexEntry
    {
        public string id;
        public string title;
        public string description;
        public Color color;
        public CodexCategory category;
        public CharacterKind character;
        public EnemyDefinition enemy;
        public SkillKind skill;
        public SkillStats skillStats;
        public EnemySkillDefinition enemySkill;
        public readonly List<KeyValuePair<string, string>> values = new();

        public void Add(string label, string value) => values.Add(new KeyValuePair<string, string>(label, value));
    }
}
