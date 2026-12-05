using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public enum SkillParameter
    {
        Cooldown = 0, Radius = 1, DamageMultiplier = 2, ProjectileCount = 3, VolleyCount = 4, VolleyInterval = 5,
        ProjectileSpeed = 6, ProjectileLifetime = 7, ProjectileSpread = 8, OrbiterCount = 9,
        OrbitSpeed = 10, BladeRotationSpeed = 11, OrbitHeight = 12, HitInterval = 13, Duration = 14,
        TickInterval = 15, Knockback = 16, KnockbackDecay = 17, HeavyKnockbackMultiplier = 18,
        DashSpeedMultiplier = 19, InvulnerabilityDuration = 20, Healing = 21, TargetRange = 22, HomingRange = 23
    }

    [Serializable]
    public sealed class DebuffConfig
    {
        public string type = "Freeze";
        public bool enabled = true;
        public float duration = 3;
        public float tickInterval = 1;
        public float currentHealthPercent = 0.05f;
        public float moveSpeedMultiplier = 0.25f;
    }

    [Serializable]
    public sealed class SkillStats
    {
        public float cooldown = 1, radius = 1, damageMultiplier;
        public int projectileCount = 1, volleyCount = 1, orbiterCount = 3;
        public float volleyInterval = 0.12f, projectileSpeed = 18, projectileLifetime = 1.6f, projectileSpread = 11;
        public float orbitSpeed = 2.7f, bladeRotationSpeed = 140, orbitHeight = 0.85f, hitInterval = 0.4f;
        public float duration = 2, tickInterval = 0.5f, knockback, knockbackDecay = 6, heavyKnockbackMultiplier = 0.55f;
        public float dashSpeedMultiplier = 3.8f, invulnerabilityDuration = 0.24f, healing;
        public float targetRange = 18;
        public float homingRange = 12;
        public string effectColor = "#FFFFFF";
        public DebuffConfig[] debuffs = Array.Empty<DebuffConfig>();
        [NonSerialized] public Color color;

        public SkillStats Copy()
        {
            var copy = (SkillStats)MemberwiseClone();
            copy.debuffs = (DebuffConfig[])(debuffs ?? Array.Empty<DebuffConfig>()).Clone();
            return copy;
        }

        public float Get(SkillParameter parameter) => parameter switch
        {
            SkillParameter.Cooldown => cooldown, SkillParameter.Radius => radius,
            SkillParameter.DamageMultiplier => damageMultiplier, SkillParameter.ProjectileCount => projectileCount,
            SkillParameter.VolleyCount => volleyCount, SkillParameter.VolleyInterval => volleyInterval,
            SkillParameter.ProjectileSpeed => projectileSpeed, SkillParameter.ProjectileLifetime => projectileLifetime,
            SkillParameter.ProjectileSpread => projectileSpread, SkillParameter.OrbiterCount => orbiterCount,
            SkillParameter.OrbitSpeed => orbitSpeed, SkillParameter.BladeRotationSpeed => bladeRotationSpeed,
            SkillParameter.OrbitHeight => orbitHeight, SkillParameter.HitInterval => hitInterval,
            SkillParameter.Duration => duration, SkillParameter.TickInterval => tickInterval,
            SkillParameter.Knockback => knockback, SkillParameter.KnockbackDecay => knockbackDecay,
            SkillParameter.HeavyKnockbackMultiplier => heavyKnockbackMultiplier,
            SkillParameter.DashSpeedMultiplier => dashSpeedMultiplier,
            SkillParameter.InvulnerabilityDuration => invulnerabilityDuration,
            SkillParameter.TargetRange => targetRange,
            SkillParameter.HomingRange => homingRange,
            SkillParameter.Healing => healing, _ => 0
        };

        public void Set(SkillParameter parameter, float value)
        {
            switch (parameter)
            {
                case SkillParameter.Cooldown: cooldown = value; break;
                case SkillParameter.Radius: radius = value; break;
                case SkillParameter.DamageMultiplier: damageMultiplier = value; break;
                case SkillParameter.ProjectileCount: projectileCount = Mathf.RoundToInt(value); break;
                case SkillParameter.VolleyCount: volleyCount = Mathf.RoundToInt(value); break;
                case SkillParameter.VolleyInterval: volleyInterval = value; break;
                case SkillParameter.ProjectileSpeed: projectileSpeed = value; break;
                case SkillParameter.ProjectileLifetime: projectileLifetime = value; break;
                case SkillParameter.ProjectileSpread: projectileSpread = value; break;
                case SkillParameter.OrbiterCount: orbiterCount = Mathf.RoundToInt(value); break;
                case SkillParameter.OrbitSpeed: orbitSpeed = value; break;
                case SkillParameter.BladeRotationSpeed: bladeRotationSpeed = value; break;
                case SkillParameter.OrbitHeight: orbitHeight = value; break;
                case SkillParameter.HitInterval: hitInterval = value; break;
                case SkillParameter.Duration: duration = value; break;
                case SkillParameter.TickInterval: tickInterval = value; break;
                case SkillParameter.Knockback: knockback = value; break;
                case SkillParameter.KnockbackDecay: knockbackDecay = value; break;
                case SkillParameter.HeavyKnockbackMultiplier: heavyKnockbackMultiplier = value; break;
                case SkillParameter.DashSpeedMultiplier: dashSpeedMultiplier = value; break;
                case SkillParameter.InvulnerabilityDuration: invulnerabilityDuration = value; break;
                case SkillParameter.Healing: healing = value; break;
                case SkillParameter.TargetRange: targetRange = value; break;
                case SkillParameter.HomingRange: homingRange = value; break;
            }
        }
    }

    [Serializable]
    public sealed class SkillValueOverride
    {
        public string parameter = "DamageMultiplier";
        public string operation = "Set";
        public float value;
    }

    public static class Skills
    {
        public const int COMBAT_SKILL_COUNT = 8;
        public const int SKILL_COUNT = 9;
        public const int MODIFICATION_COUNT = 5;
        public const int DODGE_TRAIT_COUNT = 8;
        public const int ALL_MODIFICATIONS = (1 << MODIFICATION_COUNT) - 1;
        public const string AssetPath = Configuration.ASSET_DIRECTORY + "/Skills.json";
        public static readonly string[] DebuffTypes = { "Freeze", "Slow", "Bleed" };
        private static readonly SkillParameter[][] ParameterSets =
        {
            new[] { SkillParameter.Cooldown, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.ProjectileCount, SkillParameter.VolleyCount, SkillParameter.VolleyInterval, SkillParameter.ProjectileSpeed, SkillParameter.ProjectileLifetime, SkillParameter.ProjectileSpread },
            new[] { SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.OrbiterCount, SkillParameter.OrbitSpeed, SkillParameter.BladeRotationSpeed, SkillParameter.OrbitHeight, SkillParameter.HitInterval, SkillParameter.Cooldown },
            new[] { SkillParameter.Cooldown, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.Knockback, SkillParameter.KnockbackDecay, SkillParameter.HeavyKnockbackMultiplier },
            new[] { SkillParameter.Cooldown, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.Duration, SkillParameter.TickInterval },
            new[] { SkillParameter.Cooldown, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.ProjectileCount },
            new[] { SkillParameter.Cooldown, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.Duration, SkillParameter.TickInterval },
            new[] { SkillParameter.Cooldown, SkillParameter.TargetRange, SkillParameter.HomingRange, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.ProjectileCount, SkillParameter.ProjectileSpeed, SkillParameter.ProjectileLifetime, SkillParameter.ProjectileSpread },
            new[] { SkillParameter.Cooldown, SkillParameter.TargetRange, SkillParameter.Radius, SkillParameter.DamageMultiplier, SkillParameter.Duration, SkillParameter.TickInterval },
            new[] { SkillParameter.Cooldown, SkillParameter.Duration, SkillParameter.DashSpeedMultiplier, SkillParameter.InvulnerabilityDuration, SkillParameter.Healing, SkillParameter.Radius, SkillParameter.DamageMultiplier }
        };
        public static int ModificationLimit(SkillKind kind) => kind == SkillKind.Dash ? DODGE_TRAIT_COUNT : MODIFICATION_COUNT;
        public static int ModificationBits(SkillKind kind) => (1 << ModificationLimit(kind)) - 1;
        public static SkillParameter[] Parameters(SkillKind kind) => ParameterSets[(int)kind];
        public static bool IsCount(SkillParameter parameter) => parameter is SkillParameter.ProjectileCount or SkillParameter.VolleyCount or SkillParameter.OrbiterCount;
        public static string FieldName(SkillParameter parameter) { var name = parameter.ToString(); return char.ToLowerInvariant(name[0]) + name.Substring(1); }
        public static string Label(SkillParameter parameter) => parameter switch
        {
            SkillParameter.Cooldown => "冷却（秒）", SkillParameter.Radius => "半径 / 射程",
            SkillParameter.DamageMultiplier => "基础伤害倍率（倍）", SkillParameter.ProjectileCount => "每轮弹体数量",
            SkillParameter.VolleyCount => "连续发射轮数", SkillParameter.VolleyInterval => "连发间隔（秒）",
            SkillParameter.ProjectileSpeed => "弹体速度", SkillParameter.ProjectileLifetime => "弹体存活时间（秒）",
            SkillParameter.ProjectileSpread => "弹体间夹角（度）", SkillParameter.OrbiterCount => "匕首数量",
            SkillParameter.OrbitSpeed => "环绕速度（弧度/秒）", SkillParameter.BladeRotationSpeed => "刀刃自转速度（度/秒）",
            SkillParameter.OrbitHeight => "匕首高度", SkillParameter.HitInterval => "同一敌人的命中间隔（秒）",
            SkillParameter.Duration => "区域持续时间（秒）", SkillParameter.TickInterval => "区域伤害间隔（秒）",
            SkillParameter.Knockback => "击退初速度", SkillParameter.KnockbackDecay => "击退衰减速度",
            SkillParameter.HeavyKnockbackMultiplier => "重型敌人击退倍率",
            SkillParameter.DashSpeedMultiplier => "闪避速度倍率",
            SkillParameter.InvulnerabilityDuration => "闪避无敌时间（秒）",
            SkillParameter.Healing => "闪避回复生命", SkillParameter.TargetRange => "自动索敌距离",
            SkillParameter.HomingRange => "导弹寻敌范围", _ => parameter.ToString()
        };

        public static SkillCatalog Load()
        {
            return Parse(Configuration.ReadJson("Skills.json"));
        }
        public static SkillCatalog Parse(string json)
        {
            var catalog = JsonConvert.DeserializeObject<SkillCatalog>(json);
            if (catalog == null) throw new ArgumentException("技能 JSON 不能为空。");
            catalog.Rebuild();
            return catalog;
        }
        public static void ValidateStats(SkillKind kind, SkillStats stats)
        {
            foreach (var parameter in Parameters(kind)) ValidateValue(parameter, stats.Get(parameter));
            if (!ColorUtility.TryParseHtmlString(stats.effectColor, out stats.color)) throw new ArgumentException(kind + " 的特效颜色必须是有效的 HTML 颜色，例如 #FFFFFF。");
        }
        public static void ValidateValue(SkillParameter parameter, float value)
        {
            var minimum = parameter is SkillParameter.DamageMultiplier or SkillParameter.ProjectileSpread or SkillParameter.OrbitSpeed or SkillParameter.BladeRotationSpeed or SkillParameter.OrbitHeight or SkillParameter.Knockback or SkillParameter.HeavyKnockbackMultiplier or SkillParameter.InvulnerabilityDuration or SkillParameter.Healing ? 0 : 0.01f;
            var maximum = parameter == SkillParameter.HeavyKnockbackMultiplier ? 1 : IsCount(parameter) ? 64 : 100000;
            if (float.IsNaN(value) || float.IsInfinity(value) || value < minimum || value > maximum || (IsCount(parameter) && (value < 1 || value != Mathf.Round(value))))
                throw new ArgumentException(Label(parameter) + " 的值无效：" + value);
        }
        public static void ValidateDebuffs(DebuffConfig[] debuffs)
        {
            var seen = new HashSet<string>();
            foreach (var debuff in debuffs ?? Array.Empty<DebuffConfig>())
            {
                if (debuff == null || Array.IndexOf(DebuffTypes, debuff.type) < 0 || !seen.Add(debuff.type)) throw new ArgumentException("Debuff 类型必须唯一，且为 Freeze、Slow 或 Bleed。");
                if (!debuff.enabled) continue;
                if (!Arena.IsFinite(debuff.duration) || debuff.duration <= 0 || debuff.duration > 120) throw new ArgumentException("Debuff 持续时间必须在 0–120 秒内。");
                if (debuff.type == "Bleed" && (!Arena.IsFinite(debuff.tickInterval) || debuff.tickInterval < 0.01f || !Arena.IsFinite(debuff.currentHealthPercent) || debuff.currentHealthPercent <= 0 || debuff.currentHealthPercent > 1)) throw new ArgumentException("流血间隔至少 0.01 秒，当前生命比例必须大于 0 且不超过 100%。");
                if (debuff.type == "Slow" && (!Arena.IsFinite(debuff.moveSpeedMultiplier) || debuff.moveSpeedMultiplier < 0 || debuff.moveSpeedMultiplier > 1)) throw new ArgumentException("减速后的移动倍率必须在 0–1 之间。");
            }
        }
    }
}
