using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private bool _isCharacterSelectionOpen;
        private VisualElement _characterSelection, _characterTraitBar;
        private Label _txtCharacter, _txtShieldPassive;
        private readonly Button[] _btnCharacters = new Button[3];
        private readonly Image[] _imgCharacters = new Image[3];
        private readonly CodexPreview[] _characterPreviews = new CodexPreview[3];
        private VisualElement _healthShieldFill;

        private void BuildCharacterSelection(VisualElement root)
        {
            _characterSelection = MenuOverlay(root, "characterSelection", 0.96f);
            var dialog = MenuDialog(_characterSelection);
            dialog.style.width = 1000;
            Text(dialog, "选择英雄", 30, Palette.Text);
            Text(dialog, "每位英雄自带专属起始技能，空格使用独立闪避。", 16, Palette.Muted);
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row, marginTop = 14 } };
            dialog.Add(row);
            foreach (CharacterKind kind in Enum.GetValues(typeof(CharacterKind)))
            {
                var character = kind;
                var button = new Button(() => SelectCharacter(character)) { name = "select" + kind, focusable = false };
                StyleCard(button);
                button.style.flexGrow = 1;
                button.style.flexBasis = 0;
                button.style.minHeight = 230;
                button.style.marginLeft = button.style.marginRight = 5;
                button.style.alignItems = Align.Stretch;
                Text(button, Characters.Name(kind), 26, Characters.Color(kind));
                var image = new Image { name = "portrait" + kind, pickingMode = PickingMode.Ignore, scaleMode = ScaleMode.ScaleToFit };
                image.style.height = 190;
                image.style.marginTop = image.style.marginBottom = 8;
                _imgCharacters[(int)kind] = image;
                button.Add(image);
                Text(button, "自带 " + SkillName(Characters.StartingSkill(kind)), 18, Palette.Text);
                var description = Text(button, Characters.Description(kind, _skills), 16, Palette.Text);
                description.style.whiteSpace = WhiteSpace.Normal;
                description.style.marginTop = 16;
                _btnCharacters[(int)kind] = button;
                row.Add(button);
            }
            MenuButton(dialog, "以所选英雄开始", "startSelectedCharacter", () => RestartRun());
            MenuButton(dialog, "返回", "cancelCharacterSelection", () => { _isCharacterSelectionOpen = false; RefreshHud(true); });
            RefreshCharacterSelection();
        }

        private void OpenCharacterSelection()
        {
            if (_characterPreviews[0] == null)
            {
                var entries = CodexCatalog.Build(this, CodexCategory.Character);
                for (var i = 0; i < entries.Count; i++)
                {
                    var preview = new CodexPreview();
                    _characterPreviews[i] = preview;
                    preview.Resize(new Vector2(300, 210));
                    preview.Show(entries[i]);
                    preview.SetVisible(false);
                    _imgCharacters[i].image = preview.Texture;
                }
            }
            _isCharacterSelectionOpen = true;
            RefreshCharacterSelection();
            RefreshHud(true);
        }

        private void TickCharacterSelection(float deltaTime)
        {
            if (!IsInMainMenu || !_isCharacterSelectionOpen) return;
            foreach (var preview in _characterPreviews)
            {
                // 每次只激活一个展台, 避免同一预览层上的三个模型互相叠加.
                preview.SetVisible(true);
                preview.Tick(deltaTime);
                preview.SetVisible(false);
            }
        }

        private void RefreshCharacterSelection()
        {
            for (var i = 0; i < _btnCharacters.Length; i++)
            {
                var button = _btnCharacters[i];
                if (button == null) continue;
                var kind = (CharacterKind)i;
                button.SetEnabled(_skills.Get(Characters.StartingSkill(kind)).enabled);
                button.style.backgroundColor = SelectedCharacter == kind ? Palette.Stone : Palette.Shadow;
                button.style.borderLeftColor = Characters.Color(kind);
                button.style.borderLeftWidth = SelectedCharacter == kind ? 5 : 2;
            }
        }

        private void BuildCharacterHud(VisualElement parent)
        {
            _characterTraitBar = new VisualElement { name = "characterTraitBar", pickingMode = PickingMode.Ignore };
            _characterTraitBar.style.width = 640;
            _characterTraitBar.style.maxWidth = Length.Percent(100);
            _characterTraitBar.style.flexDirection = FlexDirection.Row;
            _characterTraitBar.style.justifyContent = Justify.Center;
            _characterTraitBar.style.alignItems = Align.Center;
            _characterTraitBar.style.marginBottom = 4;
            parent.Add(_characterTraitBar);
            _txtCharacter = BuildPassiveBadge("characterTraits", false);
            _txtShieldPassive = BuildPassiveBadge("shieldPassive", true);
        }

        private Label BuildPassiveBadge(string name, bool shield)
        {
            var label = Text(_characterTraitBar, string.Empty, 14, Palette.Player);
            label.name = name;
            label.pickingMode = PickingMode.Position;
            label.style.paddingLeft = label.style.paddingRight = 10;
            label.style.paddingTop = label.style.paddingBottom = 4;
            label.style.marginLeft = label.style.marginRight = 4;
            label.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.92f);
            label.style.borderTopLeftRadius = label.style.borderTopRightRadius = 3;
            label.style.borderBottomLeftRadius = label.style.borderBottomRightRadius = 3;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            label.RegisterCallback<PointerEnterEvent>(_ => ShowHudDetails(label, shield ? HudDetailKind.Shield : HudDetailKind.Passive));
            label.RegisterCallback<PointerLeaveEvent>(_ => QueueHideHudDetails());
            return label;
        }

        private void BuildHealthShield()
        {
            _healthShieldFill = new VisualElement { name = "healthShieldFill", pickingMode = PickingMode.Ignore };
            _healthShieldFill.style.position = Position.Absolute;
            _healthShieldFill.style.left = _healthShieldFill.style.top = 0;
            _healthShieldFill.style.height = 6;
            _healthShieldFill.style.backgroundColor = Palette.Gold;
            _healthFill.parent.Add(_healthShieldFill);
            _healthText.BringToFront();
        }

        private void RefreshCharacterHud(bool immediate)
        {
            if (immediate) RefreshCharacterDescription();
            var shield = Character == CharacterKind.Fighter && Stats.Shield > 0;
            _healthShieldFill.style.display = shield ? DisplayStyle.Flex : DisplayStyle.None;
            _healthShieldFill.style.width = Length.Percent(Mathf.Clamp01(Stats.Shield / Stats.MaxHealth) * 100);
            if (shield) _healthText.text += "  <color=#E9CC7B>护盾 " + Mathf.CeilToInt(Stats.Shield) + "</color>";
            RefreshDodgeChargeHud();
        }

        private void RefreshCharacterDescription()
        {
            _txtCharacter.text = Character == CharacterKind.Ranger
                ? _skills.dodgeGrowth.passiveName + " " + DodgeTraitCount + "/" + DodgeTraitLimit
                : Characters.PassiveName(Character);
            _txtCharacter.style.color = Characters.Color(Character);
            _txtShieldPassive.text = "铁壁";
            _txtShieldPassive.style.color = Palette.Gold;
            _txtShieldPassive.style.display = Character == CharacterKind.Fighter ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void FillPassiveDetails(bool shield)
        {
            if (shield)
            {
                DetailText("铁壁", 22, Palette.Gold);
                DetailText("每 10 秒获得最大生命值 20% 的护盾，持续 5 秒。护盾先于生命承受伤害。", 15, Palette.Text);
                return;
            }
            var title = Character == CharacterKind.Ranger
                ? _skills.dodgeGrowth.passiveName
                : Characters.PassiveName(Character);
            DetailText(title, 22, Characters.Color(Character));
            if (Character == CharacterKind.Fighter)
            {
                DetailText("受到伤害减少 30%，生命恢复 ×2。", 15, Palette.Text);
                return;
            }
            var description = Character == CharacterKind.Ranger
                ? "每 " + _skills.dodgeGrowth.levelInterval + " 级获得一次闪避改造三选一。\n每项改造仅可获得一次。"
                : Characters.Description(Character, _skills);
            DetailText(description, 15, Palette.Text);
            if (Character == CharacterKind.Ranger) FillDodgeHistory();
        }

        private void FillDodgeHistory()
        {
            var history = new List<int>();
            for (var i = 0; i < _dodgeTraitLevels.Length; i++)
                if ((_dodgeTraits & (1 << i)) != 0) history.Add(i);
            history.Sort((first, second) => _dodgeTraitLevels[first].CompareTo(_dodgeTraitLevels[second]));
            DetailText("已获得 " + DodgeTraitCount + "/" + DodgeTraitLimit, 14, Palette.Muted).style.marginTop = 16;
            if (PendingDodgeModifications > 0) DetailText("待选择 " + PendingDodgeModifications + " 次", 14, Palette.Gold);
            if (history.Count == 0) DetailText("尚未获得改造", 14, Palette.Muted);
            foreach (var index in history)
            {
                var trait = _skills.dash.modifications[index];
                var level = _dodgeTraitLevels[index];
                var title = level > 0
                    ? "第 " + level + " 级获得「" + trait.displayName + "」"
                    : "已获得「" + trait.displayName + "」";
                if (!trait.enabled) title += "（已停用）";
                AddDetailModification(title, trait.additionalDescription);
            }
        }
    }
}
