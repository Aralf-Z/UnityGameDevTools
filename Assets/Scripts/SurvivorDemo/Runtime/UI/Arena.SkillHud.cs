using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private static string HudModificationNames(SkillDefinition definition, int mask)
        {
            var names = new StringBuilder();
            var count = 0;
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                var modification = definition.modifications[i];
                if (!modification.enabled || (mask & (1 << i)) == 0) continue;
                if (count > 0)
                {
                    var separator = count % 2 == 0
                        ? "\n"
                        : " · ";
                    names.Append(separator);
                }
                names.Append(modification.displayName);
                count++;
            }
            return names.Length > 0 ? names.ToString() : "未改造";
        }

        private readonly VisualElement[] _skillCards = new VisualElement[Skills.COMBAT_SKILL_COUNT];
        private readonly VisualElement[] _skillCooldownMasks = new VisualElement[Skills.COMBAT_SKILL_COUNT];
        private readonly Label[] _skillTitles = new Label[Skills.COMBAT_SKILL_COUNT];
        private readonly Label[] _skillModificationNames = new Label[Skills.COMBAT_SKILL_COUNT];
        private readonly SkillDefinition[] _shownSkillDefinitions = new SkillDefinition[Skills.COMBAT_SKILL_COUNT];
        private readonly int[] _shownSkillModificationMasks = new int[Skills.COMBAT_SKILL_COUNT];

        private void BuildSkillCard(VisualElement parent, int index)
        {
            var skill = (SkillKind)index;
            var card = new VisualElement { name = "skillCard" + index, pickingMode = PickingMode.Position };
            StyleCard(card);
            card.style.width = 180;
            card.style.height = 120;
            card.style.flexGrow = 0;
            card.style.flexShrink = 1;
            card.style.minWidth = 0;
            card.style.paddingLeft = card.style.paddingRight = 8;
            card.style.paddingTop = card.style.paddingBottom = 8;
            card.style.marginLeft = card.style.marginRight = 4;
            card.style.overflow = Overflow.Hidden;
            card.RegisterCallback<PointerEnterEvent>(_ => ShowSkillDetails(card, skill));
            card.RegisterCallback<PointerLeaveEvent>(_ => QueueHideHudDetails());
            parent.Add(card);
            _skillCards[index] = card;
            BuildSkillCooldownMask(card, index);
            var content = new VisualElement { pickingMode = PickingMode.Ignore };
            content.style.flexGrow = 1;
            card.Add(content);
            _skillTitles[index] = Text(content, string.Empty, 15, Palette.Text);
            _skillTitles[index].name = "skillTitle" + index;
            _skillTitles[index].style.whiteSpace = WhiteSpace.Normal;
            _skillTitles[index].style.unityTextAlign = TextAnchor.MiddleCenter;
            _skillModificationNames[index] = Text(content, "未改造", 13, Palette.Gold);
            _skillModificationNames[index].name = "skillModifications" + index;
            _skillModificationNames[index].style.whiteSpace = WhiteSpace.Normal;
            _skillModificationNames[index].style.unityTextAlign = TextAnchor.MiddleCenter;
            _skillModificationNames[index].style.flexGrow = 1;
            _skillModificationNames[index].style.marginTop = 4;
        }

        private void BuildSkillCooldownMask(VisualElement card, int index)
        {
            var mask = new VisualElement { name = "cooldownMask", pickingMode = PickingMode.Ignore };
            mask.style.position = Position.Absolute;
            mask.style.left = mask.style.top = mask.style.bottom = 0;
            mask.style.width = Length.Percent(0);
            mask.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.48f);
            mask.style.borderRightWidth = 1;
            mask.style.borderRightColor = Palette.Alpha(Palette.Player, 0.45f);
            card.Add(mask);
            _skillCooldownMasks[index] = mask;
        }

        private void RefreshSkillCard(SkillKind skill)
        {
            var index = (int)skill;
            var visible = HasSkill(skill);
            _skillCards[index].style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;

            var definition = _skills.Get(skill);
            var mask = ModificationMask(skill);
            if (_shownSkillDefinitions[index] != definition || _shownSkillModificationMasks[index] != mask)
            {
                _skillTitles[index].text = definition.displayName;
                _skillModificationNames[index].text = HudModificationNames(definition, mask);
                _shownSkillDefinitions[index] = definition;
                _shownSkillModificationMasks[index] = mask;
            }
            var cooldown = SkillCooldown(skill);
            var fraction = Mathf.Clamp01(cooldown / Mathf.Max(0.01f, SkillInterval(skill)));
            _skillCooldownMasks[index].style.width = Length.Percent(fraction * 100);
            _skillCooldownMasks[index].style.display = cooldown > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

    }
}
