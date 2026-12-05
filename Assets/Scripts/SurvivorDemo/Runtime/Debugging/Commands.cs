using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RedSaw.CommandLineInterface;
using Sanmon.GameDevTools.Extension;
using Sanmon.SurvivorDemo;
using UnityEngine;

namespace Sanmon.Demo
{
    /// <summary> 当前对局的开发命令, 参数预设跟随运行时配置. </summary>
    public static class Commands
    {
        private static Arena Game => Arena.Instance != null ? Arena.Instance : throw new InvalidOperationException("请先运行 Demo 场景。");
        private static SkillCatalog ConfiguredSkills => Arena.Instance?.SkillCatalog ?? Skills.Load();

        [CommandProperty("Health")] public static float Health { get => Game.Stats.Health; set => Game.SetPlayerAttribute("Health", value); }
        [CommandProperty("MaxHealth")] public static float MaxHealth { get => Game.Stats.MaxHealth; set => Game.SetPlayerAttribute("MaxHealth", value); }
        [CommandProperty("HealthRegen")] public static float HealthRegeneration { get => Game.Stats.HealthRegenerationPerSecond; set => Game.SetPlayerAttribute("HealthRegenerationPerSecond", value); }
        [CommandProperty("MoveSpeed")] public static float MoveSpeed { get => Game.Stats.MoveSpeed; set => Game.SetPlayerAttribute("MoveSpeed", value); }
        [CommandProperty("Damage")] public static float Damage { get => Game.Stats.BaseDamage; set => Game.SetPlayerAttribute("BaseDamage", value); }
        [CommandProperty("GodMode")] public static bool GodMode { get => Game.Stats.GodMode; set => Game.Stats.GodMode = value; }
        [CommandProperty("Level")] public static int Level { get => Game.Stats.Level; set => Game.SetPlayerLevel(value); }

        [Command(name: "Status", desc: "查看玩家属性、战场和待选奖励", tag: "对局")]
        [MethodAlias("查看对局状态")]
        public static string Status() =>
            $"等级 {Game.Stats.Level} | 生命 {Game.Stats.Health:0.##}/{Game.Stats.MaxHealth:0.##} | 恢复 {Game.Stats.HealthRegenerationPerSecond:0.##}/秒 | 移速 {Game.Stats.MoveSpeed:0.##} | 基础伤害 {Game.Stats.BaseDamage:0.##}\n" +
            $"无敌 {Game.Stats.GodMode} | 暂停 {Game.IsPaused} | 结束 {Game.HasEnded} | 倍速 {Game.GameSpeed:0.##} | 自动攻击 {Game.AutoAttack} | 自动刷怪 {Game.AutoSpawn}\n" +
            $"经验 {Game.Stats.Experience} | 波次 {Game.Stats.Wave} | 击杀 {Game.Stats.Kills} | 积分 {Game.Stats.Score} | 敌人 {Game.EnemyCount} | 时间 {Game.Stats.Elapsed:0.0}秒 | 待选技能 {Game.PendingSkills} / 改造 {Game.PendingModifications}";

        [Command(name: "SetAttribute", desc: "设置生命、生命上限、每秒恢复、移速或基础伤害, 立即生效", tag: "玩家")]
        [MethodAlias("修改玩家属性", "属性 ID 或名称", "数值")]
        [ParamDefine(typeof(Commands), nameof(AttributePresets))]
        public static float SetAttribute(string attribute = "BaseDamage", float value = 100) => Game.SetPlayerAttribute(attribute, value);

        [Command(name: "God", desc: "开启或关闭玩家无敌", tag: "玩家")]
        [MethodAlias("玩家无敌", "开启")]
        [Macro("开启无敌", "true", "忽略玩家受到的伤害")]
        public static bool God(bool enabled = true) => Game.Stats.GodMode = enabled;

        [Command(name: "Heal", desc: "恢复全部生命; 已结束的对局请使用复活", tag: "玩家")]
        [MethodAlias("恢复全部生命")]
        public static float Heal() { Game.SetHealth(Game.Stats.MaxHealth); return Game.Stats.Health; }

        [Command(name: "Revive", desc: "恢复全部生命并继续对局, 获得 3 秒保护", tag: "玩家")]
        [MethodAlias("复活玩家")]
        public static void Revive() => Game.Revive();

        [Command(name: "SetLevel", desc: "设置等级和对应经验, 重算成长属性并清除待选奖励, 不弹出升级选择", tag: "玩家")]
        [MethodAlias("设置玩家等级", "等级")]
        public static int SetLevel(int level = 20) { Game.SetPlayerLevel(level); return Game.Stats.Level; }

        [Command(name: "AddExperience", desc: "增加经验, 正常触发配置中的升级和奖励选择", tag: "玩家")]
        [MethodAlias("增加玩家经验", "经验")]
        public static int AddExperience(int amount = 100) { Game.AddExperience(amount); return Game.Stats.Level; }

        [Command(name: "Teleport", desc: "传送玩家到场地坐标, 自动限制在边界内", tag: "玩家")]
        [MethodAlias("传送玩家", "X", "Z")]
        public static ArenaPoint Teleport(float x = 0, float z = 0) { Game.Teleport(new ArenaPoint(x, z)); return new ArenaPoint(Game.PlayerPosition.x, Game.PlayerPosition.z); }

        [Command(name: "GiveSkill", desc: "直接获得指定技能, 无获取次数或槽位限制, 保留已有改造", tag: "技能")]
        [MethodAlias("获得技能", "技能 ID 或名称")]
        [ParamDefine(typeof(Commands), nameof(SkillPresets))]
        public static string GiveSkill(string skill = "Bolt")
        {
            var kind = ParseSkill(skill);
            return Game.GiveSkill(kind) ? "获得技能: " + ConfiguredSkills.Get(kind).displayName : "已拥有技能: " + ConfiguredSkills.Get(kind).displayName;
        }

        [Command(name: "GiveAllSkills", desc: "直接获得全部启用的战斗技能, 不消耗等级奖励, 保留已有改造", tag: "技能")]
        [MethodAlias("获得全部技能")]
        [Macro("全部技能", "", "直接获得全部启用的战斗技能")]
        public static int GiveAllSkills() => Game.GiveAllSkills();

        [Command(name: "RemoveSkill", desc: "移除指定战斗技能及其改造, 闪避始终保留", tag: "技能")]
        [MethodAlias("移除技能", "技能 ID 或名称")]
        [ParamDefine(typeof(Commands), nameof(CombatSkillPresets))]
        public static bool RemoveSkill(string skill = "Bolt") => Game.RemoveSkill(ParseSkill(skill));

        [Command(name: "Skills", desc: "列出技能和改造的 ID、名称、启用状态及持有状态", tag: "技能")]
        [MethodAlias("查看技能与改造")]
        public static string ListSkills()
        {
            var lines = new List<string>();
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                var kind = (SkillKind)i;
                var definition = Game.SkillCatalog.Get(kind);
                lines.Add($"{definition.id} / {definition.displayName} [{(definition.enabled ? Game.HasSkill(kind) ? "已拥有" : "未拥有" : "已禁用")}] 改造 {Game.ModificationCount(kind)}/5");
                for (var j = 0; j < definition.modifications.Length; j++)
                {
                    var item = definition.modifications[j];
                    var state = !item.enabled ? "已禁用" : (Game.ModificationMask(kind) & (1 << j)) != 0 ? "已获得" : "未获得";
                    lines.Add($"  {j + 1}. {item.id} / {item.displayName} [{state}]");
                }
            }
            return string.Join("\n", lines);
        }

        [Command(name: "GiveModification", desc: "指定获得一项改造, 自动获得对应技能; 支持 ID、名称或 1–5 序号", tag: "改造")]
        [MethodAlias("获得改造", "技能 ID 或名称", "改造 ID、名称或序号")]
        [ParamDefine(typeof(Commands), nameof(ModificationPresets))]
        public static string GiveModification(string skill = "Bolt", string modification = "1")
        {
            var kind = ParseSkill(skill);
            var index = ParseModification(kind, modification);
            var name = ConfiguredSkills.Get(kind).displayName + " / " + ConfiguredSkills.Get(kind).modifications[index].displayName;
            return Game.GiveModification(kind, index) ? "获得改造: " + name : "已拥有改造: " + name;
        }

        [Command(name: "GiveAllModifications", desc: "获得指定技能的全部启用改造; all 获得全部启用技能及改造", tag: "改造")]
        [MethodAlias("获得全部改造", "技能 ID、名称或 all")]
        [ParamDefine(typeof(Commands), nameof(AllSkillPresets))]
        [Macro("全部技能及改造", "\"all\"", "获得全部启用技能与改造")]
        public static int GiveAllModifications(string skill = "all") => Game.GiveAllModifications(IsAll(skill) ? (SkillKind?)null : ParseSkill(skill));

        [Command(name: "RemoveModification", desc: "移除指定改造, 保留技能及其他改造", tag: "改造")]
        [MethodAlias("移除改造", "技能 ID 或名称", "改造 ID、名称或序号")]
        [ParamDefine(typeof(Commands), nameof(ModificationPresets))]
        public static bool RemoveModification(string skill = "Bolt", string modification = "1")
        {
            var kind = ParseSkill(skill);
            return Game.RemoveModification(kind, ParseModification(kind, modification));
        }

        [Command(name: "ResetCooldowns", desc: "清除指定技能或全部技能的剩余冷却, 包含闪避", tag: "技能")]
        [MethodAlias("重置技能冷却", "技能 ID、名称或 all")]
        [ParamDefine(typeof(Commands), nameof(AllSkillPresets))]
        [Macro("重置冷却", "\"all\"", "立即清除所有玩家技能冷却")]
        public static void ResetCooldowns(string skill = "all") => Game.ResetSkillCooldowns(IsAll(skill) ? (SkillKind?)null : ParseSkill(skill));

        [Command(name: "Cast", desc: "立即释放已拥有技能; 可绕过冷却, 暂停或选择奖励时无法释放", tag: "技能")]
        [MethodAlias("释放技能", "技能 ID 或名称", "绕过冷却")]
        [ParamDefine(typeof(Commands), nameof(SkillPresets))]
        public static bool Cast(string skill = "Bolt", bool force = true)
        {
            var kind = ParseSkill(skill);
            if (Game.IsPaused || Game.IsChoosingReward || Game.HasEnded) return false;
            if (force && kind == SkillKind.Dash) Game.ResetSkillCooldowns(kind);
            return Game.TryCast(kind, force);
        }

        [Command(name: "ChooseReward", desc: "选择当前奖励界面的第 1–3 项", tag: "奖励")]
        [MethodAlias("选择当前奖励", "选项 1–3")]
        public static bool ChooseReward(int option = 1) => Game.ChooseReward(option - 1);

        [Command(name: "ClearRewards", desc: "清除全部待选技能和改造, 关闭奖励选择界面以继续测试", tag: "奖励")]
        [MethodAlias("清除待选奖励")]
        [Macro("清除待选奖励", "", "关闭技能和改造选择, 保留已获得的效果")]
        public static int ClearRewards() => Game.ClearPendingRewards();

        [Command(name: "SpawnEnemy", desc: "按当前怪物配置生成敌人, 遵循战场敌人数量上限", tag: "战场")]
        [MethodAlias("生成敌人", "怪物 ID", "数量")]
        [ParamDefine(typeof(Commands), nameof(EnemyPresets))]
        public static int SpawnEnemy(string enemy = "Grunt", int count = 12) => Game.Spawn(enemy, Mathf.Clamp(count, 0, Game.EnemyLimit));

        [Command(name: "ClearEnemies", desc: "清空场上敌人, 默认不掉落经验以免干扰测试", tag: "战场")]
        [MethodAlias("清除敌人", "掉落经验")]
        [Macro("清场", "false", "清除场上敌人, 不掉落经验")]
        public static int ClearEnemies(bool experience = false) => Game.ClearEnemies(experience);

        [Command(name: "AutoSpawn", desc: "开启或关闭自动刷怪", tag: "战场")]
        [MethodAlias("自动刷怪", "开启")]
        public static bool AutoSpawn(bool enabled = false) => Game.AutoSpawn = enabled;

        [Command(name: "AutoAttack", desc: "开启或关闭玩家自动攻击", tag: "战场")]
        [MethodAlias("自动攻击", "开启")]
        public static bool AutoAttack(bool enabled = true) => Game.AutoAttack = enabled;

        [Command(name: "Pause", desc: "暂停或恢复当前对局", tag: "对局")]
        [MethodAlias("暂停对局", "暂停")]
        public static bool Pause(bool paused = true) { Game.SetPaused(paused); return Game.IsPaused; }

        [Command(name: "GameSpeed", desc: "调整游戏倍速, 范围 0.25–3", tag: "对局")]
        [MethodAlias("设置游戏倍速", "倍速")]
        public static float GameSpeed(float speed = 1) { Game.GameSpeed = speed; return Game.GameSpeed; }

        [Command(name: "Restart", desc: "按随机种子重开并重新加载配置, 清除当前调试修改", tag: "对局")]
        [MethodAlias("重新开始对局", "随机种子")]
        public static void Restart(int seed = 42) => Game.RestartRun(seed);

        public static List<ParamDefine> AttributePresets() => new()
        {
            new ParamDefine("\"Health\", 100", "当前生命", "范围 0–当前生命上限, 设为 0 会结束对局", "生命"),
            new ParamDefine("\"MaxHealth\", 1000", "生命上限", "同步限制当前生命, 不自动回复", "生命"),
            new ParamDefine("\"HealthRegenerationPerSecond\", 10", "每秒生命恢复", "0 表示不恢复", "生命"),
            new ParamDefine("\"MoveSpeed\", 10", "移动速度", "0 表示无法正常移动", "战斗"),
            new ParamDefine("\"BaseDamage\", 100", "基础伤害", "所有技能按此伤害与技能倍率计算", "战斗")
        };

        public static List<ParamDefine> SkillPresets() => BuildSkillPresets(false, false);
        public static List<ParamDefine> CombatSkillPresets() => BuildSkillPresets(true, false);
        public static List<ParamDefine> AllSkillPresets() => BuildSkillPresets(false, true);

        private static List<ParamDefine> BuildSkillPresets(bool combatOnly, bool includeAll)
        {
            var catalog = ConfiguredSkills;
            var result = new List<ParamDefine>();
            if (includeAll) result.Add(new ParamDefine("\"all\"", "全部技能", "对全部启用技能和默认闪避执行操作", "全部"));
            var count = combatOnly ? Skills.COMBAT_SKILL_COUNT : Skills.SKILL_COUNT;
            for (var i = 0; i < count; i++)
            {
                var definition = catalog.Get((SkillKind)i);
                if (!definition.enabled) continue;
                result.Add(new ParamDefine(Quote(definition.id), definition.displayName, definition.description, i == (int)SkillKind.Dash ? "闪避" : "战斗技能", definition.id, LoadPresetIcon));
            }
            return result;
        }

        public static List<ParamDefine> ModificationPresets()
        {
            var result = new List<ParamDefine>();
            var catalog = ConfiguredSkills;
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                var definition = catalog.Get((SkillKind)i);
                if (!definition.enabled) continue;
                foreach (var modification in definition.modifications)
                {
                    if (!modification.enabled) continue;
                    result.Add(new ParamDefine(Quote(definition.id) + ", " + Quote(modification.id), modification.displayName, modification.additionalDescription, definition.displayName, definition.id, LoadPresetIcon));
                }
            }
            return result;
        }

        public static List<ParamDefine> EnemyPresets()
        {
            var catalog = Arena.Instance?.EnemyCatalog ?? Enemies.Parse(Configuration.ReadJson("Enemies.json"));
            return catalog.enemies.Select(enemy => new ParamDefine(Quote(enemy.id) + ", " + (enemy.heavy ? 3 : 12), enemy.displayName, enemy.id, "怪物", enemy.id, LoadPresetIcon)).ToList();
        }

        private static SkillKind ParseSkill(string name)
        {
            var catalog = ConfiguredSkills;
            name = (name ?? string.Empty).Trim();
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                var definition = catalog.Get((SkillKind)i);
                if (string.Equals(definition.id, name, StringComparison.OrdinalIgnoreCase) || definition.displayName == name) return (SkillKind)i;
            }
            throw new ArgumentException("未知技能: " + name + "。使用 Skills() 查看技能 ID。");
        }

        private static int ParseModification(SkillKind skill, string name)
        {
            var modifications = ConfiguredSkills.Get(skill).modifications;
            name = (name ?? string.Empty).Trim();
            for (var i = 0; i < modifications.Length; i++)
                if (string.Equals(modifications[i].id, name, StringComparison.OrdinalIgnoreCase) || modifications[i].displayName == name) return i;
            if (int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number >= 1 && number <= modifications.Length) return number - 1;
            throw new ArgumentException("未知改造: " + name + "。使用改造 ID、名称或 1–5 序号。");
        }

        private static bool IsAll(string value) => string.Equals(value?.Trim(), "all", StringComparison.OrdinalIgnoreCase);
        private static string Quote(string value) => "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n") + "\"";
        private static Sprite LoadPresetIcon(string key) => Arena.Instance != null ? Arena.Instance.PresetIcon(key) : null;
    }
}
