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
            _rewardModal.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.94f);
            _rewardModal.style.display = DisplayStyle.None;
            root.Add(_rewardModal);
            var dialog = new VisualElement();
            StyleCard(dialog);
            dialog.style.width = 980;
            dialog.style.maxWidth = Length.Percent(95);
            dialog.style.paddingLeft = dialog.style.paddingRight = 24;
            dialog.style.paddingTop = dialog.style.paddingBottom = 24;
            _rewardModal.Add(dialog);
            _rewardDialog = dialog;
            _rewardTitle = Text(dialog, "获得技能", 30, Palette.Gold);
            _rewardSubtitle = Text(dialog, string.Empty, 16, Palette.Text);
            _rewardSubtitle.style.marginBottom = 12;
            var row = new VisualElement { style = { flexDirection = FlexDirection.Row } };
            dialog.Add(row);
            for (var i = 0; i < 3; i++) BuildRewardCard(row, i);
            Text(dialog, "点击选择一项。每项改造仅能获得一次, 候选不足三项时显示全部可选项。", 14, Palette.Muted);
        }

        private void BuildRewardCard(VisualElement row, int index)
        {
            var button = new Button(() => ChooseReward(index)) { name = "rewardChoice" + index, focusable = false };
            StyleCard(button);
            button.style.flexGrow = 1;
            button.style.flexBasis = 0;
            button.style.height = 280;
            button.style.marginLeft = button.style.marginRight = 4;
            button.style.marginBottom = 8;
            button.style.alignItems = Align.Stretch;
            button.style.unityTextAlign = TextAnchor.UpperLeft;
            button.style.borderTopWidth = button.style.borderRightWidth = button.style.borderBottomWidth = 0;
            button.RegisterCallback<PointerEnterEvent>(_ => button.style.backgroundColor = Palette.Stone);
            button.RegisterCallback<PointerLeaveEvent>(_ => button.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.92f));
            row.Add(button);
            _rewardButtons[index] = button;
            _rewardSkillTitles[index] = Text(button, string.Empty, 16, Palette.Text);
            _rewardNames[index] = Text(button, string.Empty, 23, Palette.Gold);
            _rewardNames[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardDescriptions[index] = Text(button, string.Empty, 15, Palette.Text);
            _rewardDescriptions[index].style.whiteSpace = WhiteSpace.Normal;
            _rewardDescriptions[index].style.flexGrow = 1;
            _rewardProgress[index] = Text(button, string.Empty, 13, Palette.Muted);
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
            _rewardTitle.text = IsChoosingSkill ? "获得技能 / 三选一" : "技能改造 / 三选一";
            _rewardSubtitle.text = "LEVEL " + Stats.Level + " · 待获取技能 " + PendingSkills + " · 待选改造 " + PendingModifications;
            for (var i = 0; i < _rewardButtons.Length; i++)
            {
                var available = i < _rewardChoices.Count;
                _rewardButtons[i].style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
                _rewardButtons[i].SetEnabled(available && ready);
                if (!available) continue;
                var choice = _rewardChoices[i];
                var definition = _skills.Get(choice.skill);
                _rewardSkillTitles[i].text = definition.displayName;
                if (choice.kind == RewardKind.Skill)
                {
                    _rewardNames[i].text = "获取 " + definition.displayName;
                    _rewardDescriptions[i].text = definition.description;
                    _rewardProgress[i].text = "新技能 · 拥有 5 项独立改造";
                    _rewardButtons[i].tooltip = _skills.Description(choice.skill, 0);
                }
                else
                {
                    var modification = definition.modifications[choice.modificationIndex];
                    _rewardNames[i].text = modification.displayName;
                    _rewardDescriptions[i].text = modification.additionalDescription;
                    _rewardProgress[i].text = "已获得改造 " + ModificationCount(choice.skill) + "/5 · 点击获取";
                    _rewardButtons[i].tooltip = _skills.Description(choice.skill, ModificationMask(choice.skill) | (1 << choice.modificationIndex));
                }
            }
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
