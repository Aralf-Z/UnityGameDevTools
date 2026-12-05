using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private const float HUD_DETAILS_OPEN_DURATION = 0.16f;
        private const float HUD_DETAILS_WIDTH = 340;

        private VisualElement _hudDetailPanel, _hudDetailSource;
        private ScrollView _hudDetailContent;
        private SkillKind _hudDetailSkill;
        private HudDetailKind _hudDetailKind;
        private float _hudDetailsOpenedAt;
        private float _hudDetailsHideAt = -1;

        private void BuildHudDetails(VisualElement root)
        {
            _hudDetailPanel = new VisualElement { name = "hudDetailPanel", pickingMode = PickingMode.Position };
            StyleCard(_hudDetailPanel);
            _hudDetailPanel.style.position = Position.Absolute;
            _hudDetailPanel.style.width = HUD_DETAILS_WIDTH;
            _hudDetailPanel.style.paddingLeft = _hudDetailPanel.style.paddingRight = 10;
            _hudDetailPanel.style.paddingTop = _hudDetailPanel.style.paddingBottom = 8;
            _hudDetailPanel.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.98f);
            _hudDetailPanel.style.borderLeftWidth = _hudDetailPanel.style.borderTopWidth = _hudDetailPanel.style.borderRightWidth = _hudDetailPanel.style.borderBottomWidth = 1;
            _hudDetailPanel.style.borderLeftColor = _hudDetailPanel.style.borderTopColor = _hudDetailPanel.style.borderRightColor = _hudDetailPanel.style.borderBottomColor = Palette.Alpha(Palette.Player, 0.22f);
            _hudDetailPanel.style.display = DisplayStyle.None;
            _hudDetailPanel.RegisterCallback<PointerEnterEvent>(_ => _hudDetailsHideAt = -1);
            _hudDetailPanel.RegisterCallback<PointerLeaveEvent>(_ => QueueHideHudDetails());
            _hudDetailContent = new ScrollView(ScrollViewMode.Vertical) { name = "hudDetailContent" };
            _hudDetailContent.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            _hudDetailContent.verticalScrollerVisibility = ScrollerVisibility.Auto;
            _hudDetailPanel.Add(_hudDetailContent);
            root.Add(_hudDetailPanel);
        }

        private void ShowSkillDetails(VisualElement source, SkillKind skill)
        {
            _hudDetailSkill = skill;
            ShowHudDetails(source, HudDetailKind.Skill);
        }

        private void ShowHudDetails(VisualElement source, HudDetailKind kind)
        {
            _hudDetailSource = source;
            _hudDetailKind = kind;
            _hudDetailsHideAt = -1;
            _hudDetailsOpenedAt = Time.unscaledTime;
            _hudDetailPanel.BringToFront();
            _hudDetailPanel.style.display = DisplayStyle.Flex;
            _hudDetailPanel.style.opacity = 0;
            FillHudDetails();
            RefreshHudDetails(false);
        }

        private void QueueHideHudDetails() => _hudDetailsHideAt = Time.unscaledTime + 0.12f;

        private void HideHudDetails()
        {
            _hudDetailSource = null;
            _hudDetailPanel.style.display = DisplayStyle.None;
        }

        private void FillHudDetails()
        {
            _hudDetailContent.Clear();
            if (_hudDetailKind != HudDetailKind.Skill)
            {
                FillPassiveDetails(_hudDetailKind == HudDetailKind.Shield);
                return;
            }
            var definition = _skills.Get(_hudDetailSkill);
            DetailText(definition.displayName, 16, Palette.Text);
            DetailText(definition.description, 14, Palette.Muted).style.marginTop = 4;
            var mask = ModificationMask(_hudDetailSkill);
            if (ModificationCount(_hudDetailSkill) == 0) return;
            DetailText("已拥有改造", 13, Palette.Muted).style.marginTop = 8;
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                var modification = definition.modifications[i];
                if (!modification.enabled || (mask & (1 << i)) == 0) continue;
                AddDetailModification(modification.displayName, modification.additionalDescription);
            }
        }

        private void AddDetailModification(string title, string description)
        {
            var titleColor = ColorUtility.ToHtmlStringRGB(Palette.Text);
            var text = "<color=#" + titleColor + ">" + title + "</color> · " + description;
            DetailText(text, 14, Palette.Muted).style.marginTop = 4;
        }

        private Label DetailText(string text, int size, Color color)
        {
            var label = Text(_hudDetailContent, text, size, color);
            label.style.whiteSpace = WhiteSpace.Normal;
            label.style.flexShrink = 0;
            return label;
        }

        private void RefreshHudDetails(bool immediate)
        {
            if (_hudDetailSource == null) return;
            var hidden = IsInMainMenu || IsPaused || IsChoosingReward || IsCodexOpen || IsLeaderboardOpen || HasEnded;
            hidden |= _hudDetailsHideAt >= 0 && Time.unscaledTime >= _hudDetailsHideAt;
            if (_hudDetailKind == HudDetailKind.Skill) hidden |= !HasSkill(_hudDetailSkill);
            if (hidden)
            {
                HideHudDetails();
                return;
            }
            if (immediate) FillHudDetails();
            var bounds = _hudDetailSource.worldBound;
            var top = _gameHud.WorldToLocal(new Vector2(bounds.center.x, bounds.yMin));
            var width = Mathf.Min(HUD_DETAILS_WIDTH, _gameHud.layout.width - 32);
            _hudDetailPanel.style.width = width;
            _hudDetailPanel.style.left = Mathf.Clamp(top.x - width * 0.5f, 16, _gameHud.layout.width - width - 16);
            _hudDetailPanel.style.bottom = _gameHud.layout.height - top.y + 10;
            _hudDetailContent.style.maxHeight = Mathf.Max(80, top.y - 54);
            var progress = Mathf.Clamp01((Time.unscaledTime - _hudDetailsOpenedAt) / HUD_DETAILS_OPEN_DURATION);
            var eased = 1 - Mathf.Pow(1 - progress, 3);
            _hudDetailPanel.style.opacity = eased;
            _hudDetailPanel.style.translate = new Translate(0, 16 * (1 - eased), 0);
        }

        private enum HudDetailKind { Skill = 0, Passive = 1, Shield = 2 }
    }
}
