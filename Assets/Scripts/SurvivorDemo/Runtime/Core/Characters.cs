using System;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public enum CharacterKind { Ranger = 0, FireMage = 1, Fighter = 2 }

    public static class Characters
    {
        public static string Name(CharacterKind kind) => kind switch
        {
            CharacterKind.Ranger => "游侠", CharacterKind.FireMage => "火焰法师", CharacterKind.Fighter => "斗士",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public static SkillKind StartingSkill(CharacterKind kind) => kind switch
        {
            CharacterKind.Ranger => SkillKind.Bolt, CharacterKind.FireMage => SkillKind.Flame, CharacterKind.Fighter => SkillKind.Nova,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public static string Description(CharacterKind kind, SkillCatalog skills = null) => kind switch
        {
            CharacterKind.Ranger => (skills?.dodgeGrowth.passiveName ?? "敏捷") + "：每 " + (skills?.dodgeGrowth.levelInterval ?? 5) + " 级获得一次闪避改造三选一，每项只能选择一次。",
            CharacterKind.FireMage => "所有技能和闪避冷却减少 30%；每 10 级额外获得一次技能改造。",
            CharacterKind.Fighter => "受到伤害减少 30%，生命恢复 ×2。每 10 秒获得最大生命值 20% 的护盾，持续 5 秒。",
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public static string PassiveName(CharacterKind kind) => kind switch
        {
            CharacterKind.FireMage => "法术精通", CharacterKind.Fighter => "坚韧", _ => "敏捷"
        };

        public static Color Color(CharacterKind kind) => kind switch
        {
            CharacterKind.FireMage => Palette.Enemy, CharacterKind.Fighter => Palette.Gold, _ => Palette.Player
        };
    }
}
