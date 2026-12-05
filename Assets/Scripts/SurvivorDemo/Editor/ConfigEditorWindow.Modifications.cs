using System;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo.Editor
{
    public sealed partial class ConfigEditorWindow
    {
        private SkillDefinition SelectedSkillDefinition => selectedSkill < document.catalog.skills.Length
            ? document.catalog.skills[selectedSkill]
            : document.catalog.dash;

        private string SelectedSkillPath => selectedSkill < document.catalog.skills.Length
            ? "catalog.skills.Array.data[" + selectedSkill + "]"
            : "catalog.dash";

        private void BuildSkillContent()
        {
            selectedSkill = Mathf.Clamp(selectedSkill, 0, document.catalog.skills.Length);
            selectedModification = Mathf.Clamp(selectedModification, 0, SelectedSkillDefinition.modifications.Length);
            var definition = SelectedSkillDefinition;
            Enum.TryParse(definition.id, out SkillKind kind);
            var path = SelectedSkillPath;
            if (selectedModification == 0)
            {
                if (kind == SkillKind.Dash)
                {
                    _content.Add(new HelpBox("游侠被动独立发放闪避改造三选一, 不消耗普通改造次数。下方 8 项改造的启用开关控制候选池。", HelpBoxMessageType.Info));
                    AddText("被动名称", "catalog.dodgeGrowth.passiveName");
                    AddNumber(_content, "每几级获得一次改造", "catalog.dodgeGrowth.levelInterval", true);
                }
                else AddToggle("加入技能随机池", path + ".enabled");
                AddText("技能名称", path + ".displayName");
                AddText("基础描述", path + ".description", true);
                var stats = path + ".baseStats";
                foreach (var parameter in Skills.Parameters(kind))
                    AddNumber(_content, Skills.Label(parameter), stats + "." + Skills.FieldName(parameter), Skills.IsCount(parameter));
                AddColor("特效颜色", stats + ".effectColor", false);
                DrawDebuffs(stats + ".debuffs", false);
            }
            else
            {
                path += ".modifications.Array.data[" + (selectedModification - 1) + "]";
                AddToggle(kind == SkillKind.Dash ? "加入被动候选池" : "加入改造随机池", path + ".enabled");
                AddText("改造 ID", path + ".id");
                AddText("改造名称", path + ".displayName");
                AddText("改造描述", path + ".additionalDescription", true);
                var help = kind == SkillKind.Dash
                    ? "被动奖励从已启用且未获得的闪避改造中随机三选一。每项只能选择一次; 名称、数值和效果可在此配置。"
                    : "5 项改造相互独立, 每项只能获得一次。从已拥有的战斗技能中随机三选一, 多项改造按配置顺序叠加。";
                _content.Add(new HelpBox(help, HelpBoxMessageType.Info));
                AddColor("覆盖特效颜色", path + ".effectColor", true);
                DrawOverrides(path + ".overrides", kind);
                DrawDebuffs(path + ".debuffOverrides", true);
            }
            DrawModificationPreview();
            AddPreview("改造组合后的最终效果");
        }

        private void DrawModificationPreview()
        {
            var foldout = new Foldout { text = "预览已获得的改造组合", value = true };
            _content.Add(foldout);
            var modifications = SelectedSkillDefinition.modifications;
            for (var i = 0; i < modifications.Length; i++)
            {
                var bit = 1 << i;
                var toggle = new Toggle(modifications[i].displayName) { value = (previewModificationMask & bit) != 0 };
                toggle.RegisterValueChangedCallback(evt =>
                {
                    if (evt.newValue) previewModificationMask |= bit;
                    else previewModificationMask &= ~bit;
                    RefreshPreview();
                });
                foldout.Add(toggle);
            }
        }

        private void RefreshSkillPreview()
        {
            var definition = SelectedSkillDefinition;
            Enum.TryParse(definition.id, out SkillKind kind);
            var stats = document.catalog.Resolve(kind, previewModificationMask);
            var result = new StringBuilder(document.catalog.Description(kind, previewModificationMask));
            result.Append("\n\n最终数值:");
            foreach (var parameter in Skills.Parameters(kind))
                result.Append('\n').Append(Skills.Label(parameter)).Append(" = ").Append(stats.Get(parameter).ToString("0.###"));
            if (document.levels != null)
            {
                var baseDamage = document.levels.BaseDamageAtLevel(1);
                result.Append("\n1 级基础伤害 ").Append(baseDamage.ToString("0.###")).Append(" × 技能倍率 ").Append(stats.damageMultiplier.ToString("0.###")).Append(" = ").Append((baseDamage * stats.damageMultiplier).ToString("0.###"));
            }
            foreach (var debuff in stats.debuffs.Where(item => item.enabled))
                result.Append("\nDebuff: ").Append(debuff.type).Append(" / ").Append(debuff.duration).Append("s");
            if (_preview != null) _preview.text = result.ToString();
        }
    }
}
