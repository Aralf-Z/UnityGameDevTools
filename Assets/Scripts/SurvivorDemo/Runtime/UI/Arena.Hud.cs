using System;
using System.Text;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private GameObject _hudObject;
        private PanelSettings _hudPanel;
        private FontAsset _hudFont;
        private Label _healthText, _levelText, _experienceText, _statusText, _timeText, _scoreText, _toastText;
        private VisualElement _healthFill, _experienceFill, _gameHud, _lowHealthWarning;
        private readonly VisualElement[] _skillCards = new VisualElement[Skills.SKILL_COUNT];
        private readonly VisualElement[] _skillCooldownMasks = new VisualElement[Skills.SKILL_COUNT];
        private readonly Label[] _skillTitles = new Label[Skills.SKILL_COUNT];
        private readonly Label[] _skillModificationNames = new Label[Skills.SKILL_COUNT];
        private readonly Label[] _skillCooldownTexts = new Label[Skills.SKILL_COUNT];
        private readonly SkillDefinition[] _shownSkillDefinitions = new SkillDefinition[Skills.SKILL_COUNT];
        private readonly int[] _shownSkillModificationMasks = new int[Skills.SKILL_COUNT];
        private VisualElement _rewardModal;
        private Label _rewardSubtitle, _rewardTitle;
        private readonly Button[] _rewardButtons = new Button[3];
        private readonly Label[] _rewardNames = new Label[3];
        private readonly Label[] _rewardDescriptions = new Label[3];
        private readonly Label[] _rewardProgress = new Label[3];
        private readonly Label[] _rewardSkillTitles = new Label[3];
        private float _toastUntil;
        private float _shownHealth = 1;
        private float _shownExperience;

        private void BuildHud(Font source)
        {
            _hudObject = new GameObject("Survivor HUD (code)");
            _hudObject.transform.SetParent(transform, false);
            var document = _hudObject.AddComponent<UIDocument>();
            var panelTemplate = Resources.Load<PanelSettings>("SurvivorDemo/SurvivorPanel");
            if (panelTemplate == null || panelTemplate.themeStyleSheet == null)
                throw new InvalidOperationException("Survivor HUD 缺少已绑定主题的面板资源 SurvivorDemo/SurvivorPanel。");

            // 复制时已带主题, 避免空面板在 OnEnable 中先触发主题缺失警告.
            _hudPanel = Instantiate(panelTemplate);
            _hudPanel.sortingOrder = 0;
            _hudPanel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _hudPanel.referenceResolution = new Vector2Int(1600, 900);
            _hudPanel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _hudPanel.match = 0.5f;
            document.panelSettings = _hudPanel;
            document.sortingOrder = 20;
            var root = document.rootVisualElement;
            root.name = "survivorHud";
            root.style.flexGrow = 1;
            root.style.color = Palette.Text;
            root.style.fontSize = 18;
            root.pickingMode = PickingMode.Ignore;
            source = source != null ? source : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hudFont = FontAsset.CreateFontAsset(source);
            _hudFont.isMultiAtlasTexturesEnabled = true;
            root.style.unityFontDefinition = FontDefinition.FromSDFFont(_hudFont);

            _gameHud = new VisualElement { name = "gameHud", pickingMode = PickingMode.Ignore };
            _gameHud.style.flexGrow = 1;
            root.Add(_gameHud);
            BuildCombatText(_gameHud);
            BuildLowHealthWarning(_gameHud);
            BuildMinimap(_gameHud);
            var stats = Card(_gameHud, 22, 20, 360);
            Text(stats, "无限生存", 14, Palette.Muted);
            _timeText = Text(stats, "00:00", 34, Palette.Text);
            _timeText.name = "survivalTime";
            _scoreText = Text(stats, "积分 0", 24, Palette.Gold);
            _scoreText.name = "survivalScore";
            BuildExperienceBar(stats);
            _statusText = Text(stats, "波次 1   击杀 0", 16, Palette.Muted);
            _statusText.style.marginTop = 12;

            var bottom = new VisualElement { name = "bottomHud", pickingMode = PickingMode.Ignore };
            bottom.style.position = Position.Absolute;
            bottom.style.left = 20;
            bottom.style.right = 20;
            bottom.style.bottom = 22;
            bottom.style.alignItems = Align.Center;
            _gameHud.Add(bottom);
            _healthFill = Bar(bottom, Palette.Player, "healthBar");
            _healthFill.parent.style.width = 640;
            _healthFill.parent.style.maxWidth = Length.Percent(100);
            _healthFill.parent.style.marginBottom = 10;
            _healthText = BarText(_healthFill, "100 / 100", 16);
            var skillBar = new VisualElement { name = "skillBar", pickingMode = PickingMode.Ignore };
            skillBar.style.width = Length.Percent(100);
            skillBar.style.flexDirection = FlexDirection.Row;
            skillBar.style.justifyContent = Justify.Center;
            bottom.Add(skillBar);
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                BuildSkillCard(skillBar, i);
            }

            _toastText = Text(_gameHud, string.Empty, 22, Palette.Gold);
            _toastText.style.position = Position.Absolute;
            _toastText.style.top = 220;
            _toastText.style.left = 0;
            _toastText.style.right = 0;
            _toastText.style.unityTextAlign = TextAnchor.MiddleCenter;
            BuildRewardHud(root);
            BuildMenus(root);
        }

        private void BuildExperienceBar(VisualElement parent)
        {
            var row = new VisualElement { name = "experienceRow", pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginTop = 8;
            parent.Add(row);
            _levelText = Text(row, "Lv. 01", 14, Palette.Gold);
            _levelText.style.width = 72;
            _levelText.style.flexShrink = 0;
            _experienceFill = Bar(row, Palette.Gold, "experienceBar");
            _experienceFill.parent.style.flexGrow = 1;
            _experienceFill.parent.style.minWidth = 0;
            _experienceText = BarText(_experienceFill, "0 / 0", 13);
        }

        private void BuildSkillCard(VisualElement parent, int index)
        {
            var card = new VisualElement { name = "skillCard" + index, pickingMode = PickingMode.Ignore };
            StyleCard(card);
            card.style.flexGrow = 1;
            card.style.flexBasis = 0;
            card.style.minWidth = 0;
            card.style.maxWidth = 196;
            card.style.minHeight = 126;
            card.style.marginLeft = card.style.marginRight = 4;
            card.style.overflow = Overflow.Hidden;
            parent.Add(card);
            _skillCards[index] = card;

            var mask = new VisualElement { name = "cooldownMask", pickingMode = PickingMode.Ignore };
            mask.style.position = Position.Absolute;
            mask.style.left = mask.style.top = mask.style.bottom = 0;
            mask.style.width = Length.Percent(0);
            mask.style.backgroundColor = new Color(0, 0, 0, 0.48f);
            mask.style.borderRightWidth = 1;
            mask.style.borderRightColor = Palette.Alpha(Palette.Player, 0.45f);
            card.Add(mask);
            _skillCooldownMasks[index] = mask;

            // 文字置于遮罩上层, 冷却期间仍保持可读.
            var content = new VisualElement { pickingMode = PickingMode.Ignore };
            content.style.flexGrow = 1;
            card.Add(content);
            _skillTitles[index] = Text(content, string.Empty, 16, Palette.Text);
            _skillTitles[index].style.whiteSpace = WhiteSpace.Normal;
            _skillModificationNames[index] = Text(content, "未改造", 13, Palette.Gold);
            _skillModificationNames[index].style.whiteSpace = WhiteSpace.Normal;
            _skillModificationNames[index].style.flexGrow = 1;
            _skillModificationNames[index].style.marginTop = 6;
            _skillCooldownTexts[index] = Text(content, "就绪", 15, Palette.Player);
            _skillCooldownTexts[index].style.marginTop = 8;
        }

        private static VisualElement Card(VisualElement parent, float left, float top, float width)
        {
            var card = new VisualElement();
            StyleCard(card);
            card.style.position = Position.Absolute;
            if (!float.IsNaN(left)) card.style.left = left;
            card.style.top = top;
            card.style.width = width;
            parent.Add(card);
            return card;
        }

        private static void StyleCard(VisualElement element)
        {
            element.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.92f);
            element.style.paddingLeft = element.style.paddingRight = 15;
            element.style.paddingTop = element.style.paddingBottom = 12;
            element.style.borderLeftWidth = 2;
            element.style.borderLeftColor = Palette.Player;
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = 4;
        }

        private static Label Text(VisualElement parent, string text, int size, Color color)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.style.fontSize = size;
            label.style.color = color;
            label.style.marginLeft = label.style.marginRight = 0;
            label.style.marginTop = label.style.marginBottom = 2;
            parent.Add(label);
            return label;
        }

        private static VisualElement Bar(VisualElement parent, Color color, string name)
        {
            var track = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            track.style.height = 30;
            track.style.flexShrink = 0;
            track.style.overflow = Overflow.Hidden;
            track.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.96f);
            track.style.borderTopLeftRadius = track.style.borderTopRightRadius = track.style.borderBottomLeftRadius = track.style.borderBottomRightRadius = 4;
            var fill = new VisualElement { name = name + "Fill", pickingMode = PickingMode.Ignore };
            fill.style.position = Position.Absolute;
            fill.style.left = fill.style.top = fill.style.bottom = 0;
            fill.style.width = Length.Percent(100);
            fill.style.backgroundColor = Palette.Alpha(color, 0.42f);
            track.Add(fill);
            parent.Add(track);
            return fill;
        }

        private static Label BarText(VisualElement fill, string title, int size)
        {
            // 标签与填充并列, 数值在进度变化时始终居中且不会被裁切.
            var label = Text(fill.parent, title, size, Palette.Text);
            label.name = fill.parent.name + "Text";
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = label.style.top = label.style.bottom = 0;
            label.style.marginTop = label.style.marginBottom = 0;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            return label;
        }

        private static Button AddButton(VisualElement parent, string title, Action action)
        {
            // 方向键和空格用于移动、冲刺，HUD 按钮仅通过鼠标点击。
            var button = new Button(action) { text = title, focusable = false };
            button.style.height = 36;
            button.style.marginTop = 8;
            button.style.marginLeft = button.style.marginRight = 0;
            button.style.marginBottom = 2;
            button.style.fontSize = 15;
            button.style.color = Palette.Text;
            button.style.backgroundColor = Palette.Grid;
            button.style.borderTopWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = button.style.borderRightWidth = 0;
            button.style.paddingLeft = button.style.paddingRight = 12;
            button.style.flexGrow = 1;
            button.RegisterCallback<PointerEnterEvent>(_ => button.style.backgroundColor = Palette.Stone);
            button.RegisterCallback<PointerLeaveEvent>(_ => button.style.backgroundColor = Palette.Grid);
            parent.Add(button);
            return button;
        }

        private void Toast(string message) { if (_toastText == null) return; _toastText.text = message; _toastUntil = Time.unscaledTime + 2.8f; }

        private void RefreshHud(bool immediate)
        {
            if (_healthText == null) return;
            var health = Stats.Health / Stats.MaxHealth;
            var currentThreshold = _levels.Get(Stats.Level).totalExperience;
            // 经验条和文案均使用本级增量, 不显示累计总经验.
            var levelExperience = Mathf.Max(0, Stats.Experience - currentThreshold);
            var required = Mathf.Max(0, Stats.ExperienceRequired - currentThreshold);
            var isMaxLevel = Stats.Level >= _levels.MaxLevel;
            var experience = isMaxLevel ? 1 : Mathf.Clamp01(levelExperience / (float)Mathf.Max(1, required));
            var ease = immediate ? 1 : 1 - Mathf.Exp(-12 * Time.unscaledDeltaTime);
            _shownHealth = Mathf.Lerp(_shownHealth, health, ease);
            _shownExperience = Mathf.Lerp(_shownExperience, experience, ease);
            _healthFill.style.width = Length.Percent(_shownHealth * 100);
            _experienceFill.style.width = Length.Percent(_shownExperience * 100);
            _healthText.text = Mathf.CeilToInt(Stats.Health) + " / " + Mathf.CeilToInt(Stats.MaxHealth) + (Stats.GodMode ? "  [GOD]" : string.Empty);
            if (Stats.HealthRegenerationPerSecond > 0) _healthText.text += "  +" + Stats.HealthRegenerationPerSecond.ToString("0.##") + "/s";
            _levelText.text = "Lv. " + Stats.Level.ToString("00");
            _experienceText.text = isMaxLevel
                ? "0 / 0"
                : levelExperience + " / " + required;
            _timeText.text = LeaderboardScreen.FormatDuration(Stats.Elapsed);
            _scoreText.text = "积分 " + Stats.Score.ToString("N0");
            _statusText.text = "第 " + Stats.Wave + " 波 · " + (_waves.IsLargeWave(Stats.Wave) ? "大波" : "小波") + "   击杀 " + Stats.Kills;
            for (var i = 0; i < Skills.SKILL_COUNT; i++)
            {
                RefreshSkillCard((SkillKind)i);
            }
            _toastText.style.display = Time.unscaledTime < _toastUntil ? DisplayStyle.Flex : DisplayStyle.None;
            _gameHud.style.display = IsInMainMenu ? DisplayStyle.None : DisplayStyle.Flex;
            RefreshLowHealthWarning();
            RefreshRewardHud();
            // 菜单只在状态变化时刷新, 避免结算界面的显示状态和文字每帧参与布局更新.
            if (immediate) RefreshMenus();
        }

        private void BuildLowHealthWarning(VisualElement parent)
        {
            _lowHealthWarning = new VisualElement { name = "lowHealthWarning", pickingMode = PickingMode.Ignore };
            _lowHealthWarning.style.position = Position.Absolute;
            _lowHealthWarning.style.left = _lowHealthWarning.style.right = _lowHealthWarning.style.top = _lowHealthWarning.style.bottom = 0;
            _lowHealthWarning.style.borderLeftWidth = _lowHealthWarning.style.borderRightWidth = _lowHealthWarning.style.borderTopWidth = _lowHealthWarning.style.borderBottomWidth = 12;
            _lowHealthWarning.style.display = DisplayStyle.None;
            parent.Add(_lowHealthWarning);
        }

        private void RefreshLowHealthWarning()
        {
            var warning = !IsInMainMenu && !IsPaused && !IsChoosingReward && !HasEnded && Stats.Health > 0 && Stats.Health < Stats.MaxHealth * 0.1f;
            _lowHealthWarning.style.display = warning ? DisplayStyle.Flex : DisplayStyle.None;
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2);
            var edgeColor = Palette.Alpha(Palette.Enemy, Mathf.Lerp(0.08f, 0.35f, pulse));
            _lowHealthWarning.style.borderLeftColor = _lowHealthWarning.style.borderRightColor = _lowHealthWarning.style.borderTopColor = _lowHealthWarning.style.borderBottomColor = edgeColor;
            _healthFill.style.backgroundColor = warning
                ? Palette.Alpha(Palette.Enemy, Mathf.Lerp(0.45f, 0.8f, pulse))
                : Palette.Alpha(Palette.Player, 0.42f);
            _healthFill.parent.style.backgroundColor = warning
                ? Palette.Alpha(Palette.Enemy, Mathf.Lerp(0.22f, 0.45f, pulse))
                : Palette.Alpha(Palette.Shadow, 0.96f);
            _healthText.style.color = warning
                ? Color.Lerp(Palette.Text, Palette.Enemy, pulse * 0.5f)
                : Palette.Text;
        }

        private void RefreshSkillCard(SkillKind skill)
        {
            var index = (int)skill;
            var visible = HasSkill(skill);
            _skillCards[index].style.display = visible
                ? DisplayStyle.Flex
                : DisplayStyle.None;
            if (!visible) return;

            var definition = _skills.Get(skill);
            var modificationMask = ModificationMask(skill);
            if (_shownSkillDefinitions[index] != definition || _shownSkillModificationMasks[index] != modificationMask)
            {
                _skillTitles[index].text = SkillName(skill);
                _skillModificationNames[index].text = HudModificationNames(definition, modificationMask);
                _skillCards[index].tooltip = _skills.Description(skill, modificationMask);
                _shownSkillDefinitions[index] = definition;
                _shownSkillModificationMasks[index] = modificationMask;
            }

            var cooldown = skill == SkillKind.Dash
                ? Mathf.Max(0, _dashReadyAt - Stats.Elapsed)
                : SkillCooldown(skill);
            var remaining = Mathf.Ceil(cooldown * 10) / 10;
            _skillCooldownTexts[index].text = cooldown > 0
                ? "冷却 " + remaining.ToString("0.0") + "s"
                : "就绪";
            _skillCooldownTexts[index].style.color = cooldown > 0
                ? Palette.Muted
                : Palette.Player;
            var fraction = Mathf.Clamp01(cooldown / Mathf.Max(0.01f, SkillInterval(skill)));
            // 固定左边缘, 右边缘随剩余冷却从右向左退去.
            _skillCooldownMasks[index].style.width = Length.Percent(fraction * 100);
            _skillCooldownMasks[index].style.display = cooldown > 0
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }

        private static string HudModificationNames(SkillDefinition definition, int modificationMask)
        {
            var names = new StringBuilder();
            for (var i = 0; i < definition.modifications.Length; i++)
            {
                var modification = definition.modifications[i];
                if (!modification.enabled || (modificationMask & (1 << i)) == 0) continue;

                if (names.Length > 0) names.Append(" · ");
                names.Append(modification.displayName);
            }
            return names.Length > 0
                ? names.ToString()
                : "未改造";
        }

        private void ReleaseHud()
        {
            if (_hudObject != null)
            {
                // 先解除面板和文字节点, 避免本帧的 UI 更新继续访问即将释放的字体图集.
                var document = _hudObject.GetComponent<UIDocument>();
                if (document != null)
                {
                    document.rootVisualElement?.Clear();
                    document.panelSettings = null;
                }
                _hudObject.SetActive(false);
                Destroy(_hudObject);
            }
            if (_hudPanel != null) Destroy(_hudPanel);
            if (_hudFont == null) return;
            foreach (var texture in _hudFont.atlasTextures) if (texture != null) Destroy(texture);
            if (_hudFont.material != null) Destroy(_hudFont.material);
            Destroy(_hudFont);
        }
    }
}
