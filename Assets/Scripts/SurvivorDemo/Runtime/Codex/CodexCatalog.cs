using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    /// <summary> 从对局使用的配置构建图鉴快照, 包含已停用对象的标记. </summary>
    public static class CodexCatalog
    {
        private static readonly string[] _parameterNames =
        {
            "冷却时间", "作用半径", "伤害倍率", "弹体数量", "连射次数", "连射间隔",
            "弹体速度", "弹体寿命", "散射角度", "环刃数量", "公转速度", "自转速度",
            "环刃高度", "命中间隔", "持续时间", "伤害间隔", "击退速度", "击退衰减",
            "重型击退倍率", "闪避速度倍率", "无敌时间", "回复生命", "索敌范围", "导弹寻敌范围"
        };

        public static List<CodexEntry> Build(Arena arena, CodexCategory category)
        {
            var entries = new List<CodexEntry>();
            switch (category)
            {
                case CodexCategory.Character:
                    for (var i = 0; i < 3; i++) entries.Add(Character((CharacterKind)i, arena.LevelCatalog, arena.SkillCatalog));
                    break;
                case CodexCategory.Enemy:
                    foreach (var definition in arena.EnemyCatalog.enemies) entries.Add(Enemy(definition, arena.EnemySkillCatalog));
                    break;
                case CodexCategory.Skill:
                    for (var i = 0; i < Skills.COMBAT_SKILL_COUNT; i++) entries.Add(Skill((SkillKind)i, arena.SkillCatalog, arena.LevelCatalog));
                    break;
                case CodexCategory.EnemySkill:
                    foreach (var definition in arena.EnemySkillCatalog.skills) entries.Add(EnemySkill(definition));
                    break;
            }
            return entries;
        }

        private static CodexEntry Character(CharacterKind kind, LevelCatalog levels, SkillCatalog skills)
        {
            var entry = new CodexEntry
            {
                id = kind.ToString(), title = Characters.Name(kind), category = CodexCategory.Character, color = Characters.Color(kind), character = kind,
                description = Characters.Description(kind, skills) + "\nWASD / 方向键移动，空格闪避，ESC 打开暂停菜单。"
            };
            entry.Add("基础形态", "等级 1 / 无改造");
            var form = kind switch { CharacterKind.FireMage => "宽帽、长袍、火焰法杖", CharacterKind.Fighter => "圆肩甲、护拳、金色头带", _ => "短披风、羽饰、木弓" };
            entry.Add("角色形象", "微笑英雄 / " + form);
            entry.Add("自带技能", skills.Get(Characters.StartingSkill(kind)).displayName);
            entry.Add("生命上限", Number(levels.MaxHealthAtLevel(1)));
            entry.Add("生命恢复", Number(levels.HealthRegenerationAtLevel(1) * (kind == CharacterKind.Fighter ? 2 : 1)) + " / 秒");
            entry.Add("独立闪避", "空格 / 冷却 " + Number(skills.dash.baseStats.cooldown * (kind == CharacterKind.FireMage ? 0.7f : 1)) + " 秒");
            if (kind == CharacterKind.Ranger)
                for (var i = 0; i < skills.dash.modifications.Length; i++)
                    entry.Add("改造候选 · " + skills.dash.modifications[i].displayName, skills.dash.modifications[i].additionalDescription);
            entry.Add("基础伤害", Number(levels.BaseDamageAtLevel(1)));
            entry.Add("移动速度", Number(new Stats().MoveSpeed) + " 米 / 秒");
            entry.Add("最高等级", levels.MaxLevel.ToString());
            return entry;
        }

        private static CodexEntry Enemy(EnemyDefinition definition, EnemySkillCatalog skills)
        {
            var entry = new CodexEntry
            {
                id = definition.id, title = definition.displayName, color = definition.color,
                category = CodexCategory.Enemy, enemy = definition,
                description = "" + definition.displayName + "属于" + Archetype(definition.archetype) + "类型。" +
                    (definition.heavy ? "重型单位, 对击退有更强抵抗力。" : "普通重量单位。") +
                    (definition.preferredDistance > 0 ? "接近目标后会保持距离作战。" : "持续追击幸存者并发动攻击。")
            };
            entry.Add("职业 / 强度", Archetype(definition.archetype) + " / " + definition.strength);
            entry.Add("角色形象", EnemyVisuals.FormName(definition));
            entry.Add("第 1 波生命", Number(definition.HealthAtWave(1)));
            entry.Add("每波生命增长", Number(definition.healthGrowthPerWave * 100) + "%");
            entry.Add("移动速度", Number(definition.moveSpeed) + " 米 / 秒");
            entry.Add("接触伤害", Number(definition.contactDamage));
            entry.Add("接触间隔", Number(definition.contactInterval) + " 秒");
            entry.Add("经验掉落", definition.experience.ToString());
            entry.Add("击杀积分", definition.score.ToString());
            entry.Add("碰撞半径", Number(definition.radius) + " 米");
            entry.Add("技能伤害倍率", "× " + Number(definition.skillDamageMultiplier));
            if (definition.preferredDistance > 0) entry.Add("作战距离", Number(definition.preferredDistance) + " 米");
            var names = new List<string>();
            foreach (var id in definition.skills) names.Add(skills.Get(id).displayName);
            entry.Add("携带技能", names.Count > 0 ? string.Join("、", names) : "无");
            return entry;
        }

        private static CodexEntry Skill(SkillKind kind, SkillCatalog catalog, LevelCatalog levels)
        {
            var definition = catalog.Get(kind);
            var stats = catalog.Resolve(kind, 0);
            var entry = new CodexEntry
            {
                id = definition.id, title = definition.displayName, description = definition.description,
                category = CodexCategory.Skill, color = stats.color, skill = kind, skillStats = stats
            };
            entry.Add("基础形态", definition.enabled ? "无改造" : "无改造 / 当前配置已停用");
            foreach (var parameter in Skills.Parameters(kind))
                entry.Add(_parameterNames[(int)parameter], ParameterValue(parameter, stats.Get(parameter)));
            if (stats.damageMultiplier > 0)
                entry.Add("等级 1 单次伤害", Number(stats.damageMultiplier * levels.BaseDamageAtLevel(1)));
            foreach (var debuff in stats.debuffs)
            {
                if (!debuff.enabled) continue;
                var text = Number(debuff.duration) + " 秒";
                if (debuff.type == "Slow") text += " / 移速 × " + Number(debuff.moveSpeedMultiplier);
                if (debuff.type == "Bleed") text += " / 每 " + Number(debuff.tickInterval) + " 秒扣除当前生命 " + Number(debuff.currentHealthPercent * 100) + "%";
                entry.Add(DebuffName(debuff.type), text);
            }
            return entry;
        }

        private static CodexEntry EnemySkill(EnemySkillDefinition definition)
        {
            var entry = new CodexEntry
            {
                id = definition.id, title = definition.displayName, description = definition.description,
                color = EnemySkillVisuals.HostileColor(definition.color), category = CodexCategory.EnemySkill, enemySkill = definition
            };
            entry.Add("状态", definition.enabled ? "启用" : "当前配置已停用");
            entry.Add("技能类型", Behavior(definition.behavior));
            entry.Add("视觉特征", EnemySkillVisuals.LookName(definition));
            entry.Add("冷却时间", Number(definition.cooldown) + " 秒");
            entry.Add("初次冷却", Number(definition.initialCooldown) + " 秒 ± " + Number(definition.initialCooldownJitter));
            entry.Add("施法距离", Number(definition.castRange) + " 米");
            entry.Add("前摇时间", Number(definition.windup) + " 秒");
            AddEnemySkillValues(entry, definition);
            return entry;
        }

        private static void AddEnemySkillValues(CodexEntry entry, EnemySkillDefinition skill)
        {
            var behavior = skill.behavior;
            if (behavior == "Guard") entry.Add("伤害减免", Number(skill.damageReduction * 100) + "%");
            else if (behavior == "Haste") entry.Add("移速倍率", "× " + Number(skill.moveSpeedMultiplier));
            else if (behavior == "Heal")
            {
                entry.Add("回复最大生命", Number(skill.healPercent * 100) + "%");
                entry.Add("触发血量阈值", Number(skill.healThreshold * 100) + "%");
            }
            else entry.Add("基础伤害", Number(skill.damage));
            if (behavior == "Guard" || behavior == "Haste" || behavior == "Charge") entry.Add("持续时间", Number(skill.duration) + " 秒");
            if (behavior == "Strike" || behavior == "Shockwave" || behavior == "Bombard") entry.Add("作用半径", Number(skill.radius) + " 米");
            if (behavior == "Strike") entry.Add("斩击角度", Number(skill.arcAngle) + "°");
            if (behavior == "Charge") entry.Add("冲锋速度", Number(skill.chargeSpeed) + " 米 / 秒");
            if (behavior != "Projectile" && behavior != "Volley") return;
            entry.Add("弹体数量", skill.projectileCount.ToString());
            entry.Add("散射角度", Number(skill.projectileSpread) + "°");
            entry.Add("弹体速度", Number(skill.projectileSpeed) + " 米 / 秒");
            entry.Add("弹体寿命", Number(skill.projectileLifetime) + " 秒");
            entry.Add("弹体半径", Number(skill.projectileRadius) + " 米");
        }

        private static string ParameterValue(SkillParameter parameter, float value)
        {
            var unit = parameter switch
            {
                SkillParameter.Cooldown or SkillParameter.VolleyInterval or SkillParameter.ProjectileLifetime or SkillParameter.HitInterval or SkillParameter.Duration or SkillParameter.TickInterval or SkillParameter.InvulnerabilityDuration => " 秒",
                SkillParameter.Radius or SkillParameter.OrbitHeight or SkillParameter.TargetRange or SkillParameter.HomingRange => " 米",
                SkillParameter.ProjectileSpeed or SkillParameter.Knockback => " 米 / 秒",
                SkillParameter.ProjectileSpread => "°",
                SkillParameter.BladeRotationSpeed => "° / 秒",
                SkillParameter.OrbitSpeed => " 弧度 / 秒",
                _ => ""
            };
            return Number(value) + unit;
        }

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
        private static string DebuffName(string type) => type switch { "Freeze" => "冻结", "Slow" => "减速", "Bleed" => "流血", _ => type };
        private static string Archetype(string type) => type switch { "Warrior" => "战士", "Tank" => "坦克", "Agile" => "敏捷", "Ranged" => "远程", _ => type };
        private static string Behavior(string type) => type switch
        {
            "Strike" => "近战斩击", "Shockwave" => "范围冲击", "Bombard" => "定点轰击", "Projectile" => "远程弹体",
            "Volley" => "多重齐射", "Charge" => "冲锋", "Guard" => "防御", "Haste" => "加速", "Heal" => "治疗", _ => type
        };
    }
}
