using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private const float REWARD_OPEN_DELAY = 1;
        private const float REWARD_OPEN_DURATION = 0.32f;

        private bool HasPendingReward => _rewardChoices.Count > 0 && !HasEnded && !IsInMainMenu;

        private VisualElement _rewardDialog;
        private float _rewardRevealAt = -1;
        private bool _rewardWindowOpen;

        private void BuildRewardHud(VisualElement root)
        {
            _rewardModal = new VisualElement { name = "survivorRewardScreen", pickingMode = PickingMode.Position };
            _rewardModal.style.position = Position.Absolute;
            _rewardModal.style.left = _rewardModal.style.right = _rewardModal.style.top = _rewardModal.style.bottom = 0;
            _rewardModal.style.alignItems = Align.Center;
            _rewardModal.style.justifyContent = Justify.Center;
            _rewardModal.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.55f);
            _rewardModal.style.display = DisplayStyle.None;
            root.Add(_rewardModal);
            var dialog = new VisualElement { name = "rewardCards" };
            dialog.style.width = 1092;
            dialog.style.maxWidth = Length.Percent(94);
            dialog.style.maxHeight = Length.Percent(86);
            dialog.style.flexDirection = FlexDirection.Row;
            dialog.style.alignItems = Align.Stretch;
            dialog.style.justifyContent = Justify.Center;
            _rewardModal.Add(dialog);
            _rewardDialog = dialog;
            for (var i = 0; i < 3; i++) BuildRewardCard(dialog, i);
        }

        private void BuildRewardCard(VisualElement row, int index)
        {
            var button = new Button(() => ChooseReward(index)) { name = "rewardChoice" + index, focusable = false };
            StyleCard(button);
            button.style.flexGrow = 1;
            button.style.flexBasis = 0;
            button.style.minWidth = 0;
            button.style.maxWidth = 354;
            button.style.marginLeft = button.style.marginRight = 5;
            button.style.paddingLeft = button.style.paddingRight = 12;
            button.style.paddingTop = button.style.paddingBottom = 12;
            button.style.alignItems = Align.Stretch;
            button.style.unityTextAlign = TextAnchor.UpperLeft;
            button.style.borderTopWidth = button.style.borderRightWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = 1;
            StyleRewardHover(button, false);
            button.RegisterCallback<PointerEnterEvent>(_ => StyleRewardHover(button, true));
            button.RegisterCallback<PointerLeaveEvent>(_ => StyleRewardHover(button, false));
            row.Add(button);
            _rewardButtons[index] = button;
            var basis = new VisualElement { name = "rewardBasis", pickingMode = PickingMode.Ignore };
            button.Add(basis);
            _rewardSkillTitles[index] = Text(basis, string.Empty, 16, Palette.Text);
            _rewardSkillTitles[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardBaseDescriptions[index] = Text(basis, string.Empty, 14, Palette.Muted);
            _rewardBaseDescriptions[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardBaseDescriptions[index].style.marginTop = 4;
            BuildRewardHighlight(button, index);
            BuildRewardDetails(button, index);
        }

        private void BuildRewardHighlight(VisualElement parent, int index)
        {
            var highlight = new VisualElement { name = "rewardHighlight", pickingMode = PickingMode.Ignore };
            highlight.style.marginTop = 10;
            highlight.style.paddingTop = 8;
            highlight.style.borderTopWidth = 1;
            highlight.style.borderTopColor = Palette.Alpha(Palette.Muted, 0.18f);
            highlight.style.flexShrink = 0;
            parent.Add(highlight);
            _rewardNames[index] = Text(highlight, string.Empty, 18, Palette.Gold);
            _rewardNames[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardDescriptions[index] = Text(highlight, string.Empty, 14, Palette.Text);
            _rewardDescriptions[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardDescriptions[index].style.marginTop = 4;
        }

        private void BuildRewardDetails(VisualElement parent, int index)
        {
            var details = new ScrollView(ScrollViewMode.Vertical) { name = "rewardDetails" };
            details.style.flexShrink = 1;
            details.style.minHeight = 0;
            details.style.maxHeight = 300;
            details.style.marginTop = 10;
            details.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            details.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            parent.Add(details);
            var owned = new VisualElement { name = "rewardOwned", pickingMode = PickingMode.Ignore };
            details.Add(owned);
            Text(owned, "已拥有改造", 13, Palette.Muted);
            _rewardOwnedDescriptions[index] = Text(owned, string.Empty, 14, Palette.Muted);
            _rewardOwnedDescriptions[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardOwnedDescriptions[index].style.marginTop = 4;
        }

        private static void StyleRewardHover(Button button, bool hovered)
        {
            var border = hovered
                ? Palette.Alpha(Palette.Gold, 0.55f)
                : Palette.Alpha(Palette.Player, 0.22f);
            button.style.backgroundColor = hovered
                ? Color.Lerp(Palette.Shadow, Palette.Stone, 0.12f)
                : Palette.Alpha(Palette.Shadow, 0.97f);
            button.style.borderTopColor = button.style.borderRightColor = button.style.borderBottomColor = button.style.borderLeftColor = border;
            button.style.translate = new Translate(0, hovered ? -2 : 0, 0);
        }

        private void RefreshRewardHud()
        {
            if (_rewardModal == null) return;
            var visible = HasPendingReward && !IsPaused;
            if (!visible)
            {
                ResetRewardPresentation();
                return;
            }
            UpdateRewardPresentation();
            var ready = AnimateRewardPresentation();
            for (var i = 0; i < _rewardButtons.Length; i++)
            {
                var available = i < _rewardChoices.Count;
                _rewardButtons[i].style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
                _rewardButtons[i].SetEnabled(available && ready);
                if (!available) continue;
                RefreshRewardCard(i, _rewardChoices[i]);
            }
        }

        private void RefreshRewardCard(int index, RewardChoice choice)
        {
            var definition = _skills.Get(choice.skill);
            var isSkill = choice.kind == RewardKind.Skill;
            _rewardSkillTitles[index].text = choice.kind == RewardKind.DodgeModification
                ? _skills.dodgeGrowth.passiveName + " · 第 " + _pendingDodgeLevels.Peek() + " 级闪避改造"
                : definition.displayName;
            _rewardNames[index].text = isSkill
                ? "获取 " + definition.displayName
                : definition.modifications[choice.modificationIndex].displayName;
            _rewardDescriptions[index].text = isSkill
                ? definition.description
                : definition.modifications[choice.modificationIndex].additionalDescription;
            _rewardBaseDescriptions[index].text = definition.description;
            _rewardNames[index].parent.style.display = isSkill ? DisplayStyle.None : DisplayStyle.Flex;
            var owned = new StringBuilder();
            var mask = ModificationMask(choice.skill);
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                var modification = definition.modifications[i];
                if ((mask & (1 << i)) == 0 || !modification.enabled) continue;
                if (owned.Length > 0) owned.Append("\n");
                owned.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(Palette.Text)).Append(">");
                owned.Append(modification.displayName).Append("</color> · ");
                owned.Append(modification.additionalDescription);
            }
            _rewardOwnedDescriptions[index].text = owned.ToString();
            _rewardButtons[index].Q("rewardDetails").style.display = owned.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void ResetRewardPresentation()
        {
            var wasOpen = _rewardWindowOpen;
            _rewardWindowOpen = false;
            _rewardRevealAt = -1;
            if (wasOpen) ApplyTimeScale();
            if (_rewardModal == null) return;

            _rewardModal.style.display = DisplayStyle.None;
            _rewardModal.style.opacity = 0;
            foreach (var button in _rewardButtons) button?.SetEnabled(false);
        }

        private void UpdateRewardPresentation()
        {
            if (!HasPendingReward || IsPaused) return;

            // 等待期间保持移动和战斗, 到真正展示奖励界面时才暂停.
            if (_rewardRevealAt < 0) _rewardRevealAt = Time.unscaledTime + REWARD_OPEN_DELAY;
            if (_rewardWindowOpen || Time.unscaledTime < _rewardRevealAt) return;

            _rewardWindowOpen = true;
            LogRewardChoices();
            ApplyTimeScale();
        }

        private bool AnimateRewardPresentation()
        {
            // 使用不受 timeScale 影响的时间, 选择奖励暂停战斗时仍可计时和播放动效.
            var elapsed = Time.unscaledTime - _rewardRevealAt;
            if (elapsed < 0)
            {
                _rewardModal.style.display = DisplayStyle.None;
                return false;
            }
            var progress = Mathf.Clamp01(elapsed / REWARD_OPEN_DURATION);
            var eased = 1 - Mathf.Pow(1 - progress, 3);
            var scale = Mathf.Lerp(0.94f, 1, eased);
            _rewardModal.style.display = DisplayStyle.Flex;
            _rewardModal.style.opacity = eased;
            _rewardDialog.style.scale = new Scale(new Vector2(scale, scale));
            _rewardDialog.style.translate = new Translate(0, 24 * (1 - eased), 0);
            return progress >= 1;
        }
    }
}
