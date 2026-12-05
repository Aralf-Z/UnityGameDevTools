using System;
using System.Collections.Generic;
using Sanmon.GameDevTools;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public enum MenuBackground
    {
        Scene = 0,
        SolidColor = 1
    }

    public sealed partial class Arena
    {
        private const string SFX_VOLUME_PREF = "Sanmon.Survivor.SfxVolume";
        private const string MENU_BACKGROUND_PREF = "Sanmon.Survivor.MenuBackground";

        /// <summary> 主菜单和设置页显示期间暂停对局模拟. </summary>
        public bool IsInMainMenu { get; private set; } = true;

        /// <summary> 当前进程中已有尚未结束的对局可继续. </summary>
        public bool CanContinueGame => _hasStartedRun && !HasEnded;

        public MenuBackground MenuBackground { get; private set; } = MenuBackground.Scene;

        public Color MenuBackgroundColor { get; private set; } = Palette.Shadow;

        private bool _hasStartedRun;
        private bool _isSettingsOpen;
        private VisualElement _mainMenu, _settingsMenu, _modal;
        private Label _modalTitle, _modalDescription;
        private Button _btnContinueGame, _resume, _openGameDevTools;
        private Slider _sldVolume;
        private Toggle _togFullscreen;
        private DropdownField _dropMenuBackground;

        /// <summary> 设置菜单背景模式和纯色, 纯色始终不透明. </summary>
        public void ConfigureMenuBackground(MenuBackground mode, Color color)
        {
            MenuBackground = mode == MenuBackground.SolidColor
                ? MenuBackground.SolidColor
                : MenuBackground.Scene;
            color.a = 1;
            MenuBackgroundColor = color;
            RefreshMenuBackground();
        }

        /// <summary> 从主菜单恢复当前对局, 保留经验, 技能和待选奖励. </summary>
        public void ContinueGame()
        {
            if (!_initialized || !CanContinueGame) return;

            var wasSuspended = IsInMainMenu || IsPaused;
            IsInMainMenu = false;
            IsPaused = false;
            _isSettingsOpen = false;
            _codex?.Hide();
            _leaderboardScreen?.Hide();
            ApplyTimeScale();
            RefreshHud(true);
            if (wasSuspended) LogInfo("[系统] 继续游戏");
        }

        /// <summary> 冻结当前对局并返回主菜单, 可通过继续游戏恢复. </summary>
        public void ReturnToMainMenu()
        {
            if (!_initialized) return;

            var wasInMainMenu = IsInMainMenu;
            IsInMainMenu = true;
            IsPaused = false;
            _isSettingsOpen = false;
            _codex?.Hide();
            _leaderboardScreen?.Hide();
            _toastUntil = 0;
            ApplyTimeScale();
            RefreshHud(true);
            if (!wasInMainMenu) LogInfo("[系统] 返回主菜单");
        }

        private void BuildMenus(VisualElement root)
        {
            BuildPauseMenu(root);
            _mainMenu = MenuOverlay(root, "mainMenu", 0.98f);
            var dialog = MenuDialog(_mainMenu);
            var title = Text(dialog, "SURVIVOR", 38, Palette.Player);
            title.style.unityTextAlign = TextAnchor.MiddleCenter;
            title.style.marginBottom = 24;
            MenuButton(dialog, "开始游戏", "startGame", OpenCharacterSelection);
            _btnContinueGame = MenuButton(dialog, "继续游戏", "continueGame", ContinueGame);
            MenuButton(dialog, "图鉴", "openCodex", OpenCodex);
            MenuButton(dialog, "设置", "openSettings", OpenSettings);
            MenuButton(dialog, "退出游戏", "quitGame", QuitGame);
            BuildSettingsMenu(root);
            BuildCharacterSelection(root);
            BuildCodex(root);
            BuildLeaderboard(root);
            var background = (MenuBackground)PlayerPrefs.GetInt(MENU_BACKGROUND_PREF, (int)MenuBackground);
            ConfigureMenuBackground(background, MenuBackgroundColor);
        }

        private void BuildPauseMenu(VisualElement root)
        {
            _modal = MenuOverlay(root, "pauseOrEndScreen", 0.88f);
            var dialog = MenuDialog(_modal);
            _modalTitle = Text(dialog, string.Empty, 38, Palette.Player);
            _modalTitle.style.flexShrink = 0;
            _modalDescription = Text(dialog, string.Empty, 18, Palette.Text);
            _modalDescription.style.whiteSpace = WhiteSpace.Normal;
            _modalDescription.style.flexShrink = 0;
            _modalDescription.style.marginTop = _modalDescription.style.marginBottom = 16;
            _resume = MenuButton(dialog, "继续游戏", "resumeGame", () => SetPaused(false));
            _openGameDevTools = MenuButton(dialog, "打开开发工具", "openPauseGameDevTools", OpenGameDevTools);
            MenuButton(dialog, "图鉴", "openPauseCodex", OpenCodex);
            MenuButton(dialog, "排行榜", "openPauseLeaderboard", OpenLeaderboard);
            MenuButton(dialog, "重新开始", "restartGame", () => RestartRun());
            MenuButton(dialog, "返回主菜单", "returnToMainMenu", ReturnToMainMenu);
        }

        private static void OpenGameDevTools()
        {
            var controller = GameDevToolsController.Instance;
            if (controller == null) return;

            if (controller.IsOpen) controller.Close();
            controller.Open();
        }

        private void BuildSettingsMenu(VisualElement root)
        {
            SfxVolume = PlayerPrefs.GetFloat(SFX_VOLUME_PREF, SfxVolume);
            _settingsMenu = MenuOverlay(root, "settingsMenu", 0.98f);
            var dialog = MenuDialog(_settingsMenu);
            var title = Text(dialog, "设置", 30, Palette.Player);
            title.style.marginBottom = 20;
            _sldVolume = new Slider("音效音量", 0, 100) { name = "sfxVolume", value = SfxVolume * 100 };
            _sldVolume.style.marginBottom = 20;
            _sldVolume.style.color = Palette.Text;
            _sldVolume.labelElement.style.minWidth = 120;
            _sldVolume.RegisterValueChangedCallback(evt =>
            {
                SfxVolume = evt.newValue / 100;
                _sldVolume.label = "音效音量 " + Mathf.RoundToInt(evt.newValue) + "%";
                PlayerPrefs.SetFloat(SFX_VOLUME_PREF, SfxVolume);
            });
            dialog.Add(_sldVolume);
            _togFullscreen = new Toggle("全屏") { name = "fullscreen", value = Screen.fullScreen };
            _togFullscreen.style.marginBottom = 24;
            _togFullscreen.style.color = Palette.Text;
            _togFullscreen.RegisterValueChangedCallback(evt => Screen.fullScreen = evt.newValue);
            dialog.Add(_togFullscreen);
            BuildMenuBackgroundSetting(dialog);
            MenuButton(dialog, "排行榜", "openSettingsLeaderboard", OpenLeaderboard);
            MenuButton(dialog, "返回主菜单", "closeSettings", CloseSettings);
        }

        private void BuildMenuBackgroundSetting(VisualElement parent)
        {
            var choices = new List<string> { "场景背景", "纯色背景" };
            _dropMenuBackground = new DropdownField("菜单背景", choices, (int)MenuBackground) { name = "menuBackground" };
            _dropMenuBackground.style.marginBottom = 24;
            _dropMenuBackground.style.color = Palette.Text;
            _dropMenuBackground.labelElement.style.minWidth = 120;
            _dropMenuBackground.RegisterValueChangedCallback(_ =>
            {
                ConfigureMenuBackground((MenuBackground)_dropMenuBackground.index, MenuBackgroundColor);
                PlayerPrefs.SetInt(MENU_BACKGROUND_PREF, (int)MenuBackground);
            });
            parent.Add(_dropMenuBackground);
        }

        private void RefreshMenuBackground()
        {
            if (_mainMenu == null) return;

            var color = MenuBackground == MenuBackground.SolidColor
                ? MenuBackgroundColor
                : Palette.Alpha(Palette.Shadow, 0.35f);
            _mainMenu.style.backgroundColor = color;
            if (_settingsMenu != null) _settingsMenu.style.backgroundColor = color;
            if (_dropMenuBackground != null) _dropMenuBackground.SetValueWithoutNotify(_dropMenuBackground.choices[(int)MenuBackground]);
            RefreshMenuBackdrop();
        }

        private void OpenSettings()
        {
            if (!IsInMainMenu) return;

            _isSettingsOpen = true;
            _sldVolume.SetValueWithoutNotify(SfxVolume * 100);
            _sldVolume.label = "音效音量 " + Mathf.RoundToInt(SfxVolume * 100) + "%";
            _togFullscreen.SetValueWithoutNotify(Screen.fullScreen);
            RefreshHud(true);
        }

        private void CloseSettings()
        {
            _isSettingsOpen = false;
            PlayerPrefs.Save();
            RefreshHud(true);
        }

        private void HandleMenuEscape()
        {
            if (_isCharacterSelectionOpen) { _isCharacterSelectionOpen = false; RefreshHud(true); return; }
            if (IsLeaderboardOpen) { CloseLeaderboard(); return; }
            if (IsCodexOpen)
            {
                CloseCodex();
                return;
            }
            if (_isSettingsOpen)
            {
                CloseSettings();
                return;
            }
            if (IsInMainMenu || HasEnded) return;

            SetPaused(!IsPaused);
        }

        private void RefreshMenus()
        {
            RefreshMenuBackdrop();
            _characterSelection.style.display = IsInMainMenu && _isCharacterSelectionOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _mainMenu.style.display = IsInMainMenu && !_isCharacterSelectionOpen && !_isSettingsOpen && !IsCodexOpen && !IsLeaderboardOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _settingsMenu.style.display = IsInMainMenu && _isSettingsOpen && !IsCodexOpen && !IsLeaderboardOpen ? DisplayStyle.Flex : DisplayStyle.None;
            _btnContinueGame.SetEnabled(CanContinueGame);
            _btnContinueGame.style.opacity = CanContinueGame ? 1 : 0.4f;
            _modal.style.display = !IsInMainMenu && !IsCodexOpen && !IsLeaderboardOpen && (IsPaused || HasEnded) ? DisplayStyle.Flex : DisplayStyle.None;
            _resume.style.display = HasEnded ? DisplayStyle.None : DisplayStyle.Flex;
            _openGameDevTools.style.display = HasEnded ? DisplayStyle.None : DisplayStyle.Flex;
            // 对局结束后才展示结算文案.
            _modalTitle.style.display = _modalDescription.style.display = HasEnded ? DisplayStyle.Flex : DisplayStyle.None;
            if (!HasEnded) return;

            _modalTitle.text = HasWon ? "SURVIVED" : "RUN ENDED";
            _modalTitle.style.color = HasWon ? Palette.Player : Palette.Enemy;
            _modalDescription.text = "积分 " + Stats.Score.ToString("N0") + " · 生存 " + LeaderboardScreen.FormatDuration(Stats.Elapsed) + "\n击杀 " + Stats.Kills + " · 第 " + Stats.Wave + " 波";
        }

        private static VisualElement MenuOverlay(VisualElement root, string name, float alpha)
        {
            var overlay = new VisualElement { name = name, pickingMode = PickingMode.Position };
            overlay.style.position = Position.Absolute;
            overlay.style.left = overlay.style.right = overlay.style.top = overlay.style.bottom = 0;
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            overlay.style.backgroundColor = Palette.Alpha(Palette.Shadow, alpha);
            overlay.style.display = DisplayStyle.None;
            root.Add(overlay);
            return overlay;
        }

        private static VisualElement MenuDialog(VisualElement overlay)
        {
            var dialog = new VisualElement();
            StyleCard(dialog);
            dialog.style.width = 460;
            dialog.style.maxWidth = Length.Percent(92);
            dialog.style.paddingLeft = dialog.style.paddingRight = 30;
            dialog.style.paddingTop = dialog.style.paddingBottom = 28;
            overlay.Add(dialog);
            return dialog;
        }

        private static Button MenuButton(VisualElement parent, string title, string name, Action action)
        {
            var button = AddButton(parent, title, action);
            button.name = name;
            button.style.height = 44;
            button.style.fontSize = 18;
            button.style.flexGrow = 0;
            button.style.flexShrink = 0;
            button.focusable = true;
            button.RegisterCallback<FocusInEvent>(_ => button.style.backgroundColor = Palette.Stone);
            button.RegisterCallback<FocusOutEvent>(_ => button.style.backgroundColor = Palette.Grid);
            button.RegisterCallback<PointerDownEvent>(_ => button.style.backgroundColor = Palette.Alpha(Palette.Player, 0.3f));
            button.RegisterCallback<PointerUpEvent>(_ => button.style.backgroundColor = Palette.Stone);
            return button;
        }

        private void QuitGame()
        {
            RecordCurrentRun();
            LogInfo("[系统] 退出游戏");
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
