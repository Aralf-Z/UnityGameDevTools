using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools
{
    /// <summary> 开发工具的持久化数据, 由构造函数提供默认值. </summary>
    [Serializable]
    public sealed class GameDevToolsConfig
    {
        public KeyCode keyCode;

        public ShortcutModifier keyModifier;

        /// <summary> 控制器启动时是否启用工具开关键, 仅通过 Inspector 或宿主配置. </summary>
        public bool shortcutEnabled;

        public bool minimizeOnShortcut;

        /// <summary> 开发工具整体不透明度, 不包含浮窗日志. </summary>
        public float panelOpacity;

        public float wheelScrollSensitivity;

        public string uiStyle;

        public string uiFont;

        public string uiLanguage;

        public int inputHistoryCapacity;

        public int commandQueryCacheCapacity;

        public int alternativeCommandCount;

        public bool consoleShowLogIcons;

        public bool consoleShowTimestamps;

        /// <summary> 记录失败命令. </summary>
        public bool recordFailedCommand;

        /// <summary> 输出命令异常堆栈. </summary>
        public bool outputVmExceptionStack;

        public bool consoleCollapseLogs;

        /// <summary> 日志及堆栈正文的逻辑字号. </summary>
        public int consoleFontSize;

        public int cheatLogLineCount;

        public int cheatSearchHistoryCapacity;

        public List<string> cheatSearchHistory;

        public bool floatingShowLatestLogs;

        public bool floatingShowRealtimeFps;

        public bool floatingShowAverageFps;

        public bool floatingShowLowFps;

        public bool floatingShowFrameTimeGraph;

        public float floatingMonitorBackgroundOpacity;

        public int floatingFrameTimeBaselineFps;

        public int floatingLogLineCount;

        public float floatingLogBackgroundOpacity;

        public float floatingLogTextOpacity;

        public List<string> cheatPinnedCommands;

        public List<string> cheatPinnedMacros;

        /// <summary> 两个浮标快捷槽保存内置宏或已保存自定义宏的 ID, 空字符串表示未设置. </summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<string> floatingMacroShortcuts;

        /// <summary> 两个宏快捷槽的单键, 不支持修饰键. </summary>
        [JsonProperty(ObjectCreationHandling = ObjectCreationHandling.Replace)]
        public List<KeyCode> macroShortcutKeys;

        public string macroWaitForColor;

        public string macroRepeatColor;

        public string mainTagger;

        public GameDevToolsConfig()
        {
            keyCode = Config.DEFAULT_SHORTCUT_KEY;
            keyModifier = ShortcutModifier.None;
            shortcutEnabled = true;
            minimizeOnShortcut = false;
            panelOpacity = Config.DEFAULT_PANEL_OPACITY;
            wheelScrollSensitivity = Config.DEFAULT_WHEEL_SCROLL_SENSITIVITY;
            uiStyle = string.Empty;
            uiFont = string.Empty;
            uiLanguage = string.Empty;
            inputHistoryCapacity = Config.DEFAULT_INPUT_HISTORY_CAPACITY;
            commandQueryCacheCapacity = Config.DEFAULT_COMMAND_QUERY_CAPACITY;
            alternativeCommandCount = Config.DEFAULT_ALTERNATIVE_COMMAND_COUNT;
            consoleShowLogIcons = true;
            consoleShowTimestamps = true;
            recordFailedCommand = true;
            outputVmExceptionStack = false;
            consoleCollapseLogs = false;
            consoleFontSize = Config.DEFAULT_CONSOLE_FONT_SIZE;
            cheatLogLineCount = Config.DEFAULT_CHEAT_LOG_COUNT;
            cheatSearchHistoryCapacity = Config.DEFAULT_CHEAT_SEARCH_HISTORY_CAPACITY;
            cheatSearchHistory = new List<string>();
            floatingShowLatestLogs = true;
            floatingShowRealtimeFps = true;
            floatingShowAverageFps = true;
            floatingShowLowFps = true;
            floatingShowFrameTimeGraph = false;
            floatingMonitorBackgroundOpacity = Config.DEFAULT_FLOATING_MONITOR_BACKGROUND_OPACITY;
            floatingFrameTimeBaselineFps = Config.DEFAULT_FLOATING_FRAME_TIME_BASELINE_FPS;
            floatingLogLineCount = Config.DEFAULT_FLOATING_LOG_COUNT;
            floatingLogBackgroundOpacity = Config.DEFAULT_FLOATING_BACKGROUND_OPACITY;
            floatingLogTextOpacity = Config.DEFAULT_FLOATING_TEXT_OPACITY;
            cheatPinnedCommands = new List<string>();
            cheatPinnedMacros = new List<string>();
            floatingMacroShortcuts = new List<string> { string.Empty, string.Empty };
            macroShortcutKeys = new List<KeyCode> { Config.DEFAULT_MACRO_SHORTCUT_KEY_1, Config.DEFAULT_MACRO_SHORTCUT_KEY_2 };
            macroWaitForColor = MacroSyntaxColors.DEFAULT_WAIT;
            macroRepeatColor = MacroSyntaxColors.DEFAULT_REPEAT;
            mainTagger = Config.defaultMainTagger;
        }
    }
}
