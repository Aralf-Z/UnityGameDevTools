using UnityEngine;

namespace Sanmon.GameDevTools
{
    /// <summary> 配置默认值, 范围和工具运行时限制的统一定义. </summary>
    public static partial class Config
    {
        /// <summary> 开发工具版本, 仅在代码中维护, 不写入配置文件. </summary>
        public const string version = "v1.0.1";

        /// <summary> 浮标日志缓存和显示上限. </summary>
        public const int MAX_FLOATING_LOG_COUNT = 10;

        /// <summary> 浮标日志显示下限. </summary>
        public const int MIN_FLOATING_LOG_COUNT = 1;

        public const int DEFAULT_FLOATING_LOG_COUNT = 5;

        /// <summary> Cheat 最新日志显示上限. </summary>
        public const int MAX_CHEAT_LOG_COUNT = 3;

        /// <summary> Cheat 最新日志显示下限. </summary>
        public const int MIN_CHEAT_LOG_COUNT = 0;

        public const int DEFAULT_CHEAT_LOG_COUNT = 1;

        public const KeyCode DEFAULT_SHORTCUT_KEY = KeyCode.BackQuote;

        public const string defaultMainTagger = "console";

        /// <summary> 命令历史, 查询缓存和补全容量下限. </summary>
        public const int MIN_COMMAND_CAPACITY = 1;

        /// <summary> 命令历史, 查询缓存和补全容量上限. </summary>
        public const int MAX_COMMAND_CAPACITY = 64;

        public const int DEFAULT_INPUT_HISTORY_CAPACITY = 16;

        public const int DEFAULT_COMMAND_QUERY_CAPACITY = 16;

        public const int DEFAULT_ALTERNATIVE_COMMAND_COUNT = 16;

        /// <summary> Cheat 搜索历史容量下限. </summary>
        public const int MIN_CHEAT_SEARCH_HISTORY_CAPACITY = 4;

        /// <summary> Cheat 搜索历史容量上限. </summary>
        public const int MAX_CHEAT_SEARCH_HISTORY_CAPACITY = 64;

        public const int DEFAULT_CHEAT_SEARCH_HISTORY_CAPACITY = 16;

        /// <summary> 透明度下限. </summary>
        public const float MIN_OPACITY = 0f;

        /// <summary> 透明度上限. </summary>
        public const float MAX_OPACITY = 1f;

        public const float MIN_WHEEL_SCROLL_SENSITIVITY = .1f;

        public const float MAX_WHEEL_SCROLL_SENSITIVITY = 1f;

        public const float DEFAULT_WHEEL_SCROLL_SENSITIVITY = .5f;

        /// <summary> 主界面可设置的透明度下限. </summary>
        public const float MIN_PANEL_OPACITY = .2f;

        public const float DEFAULT_PANEL_OPACITY = 1f;

        /// <summary> 普通界面文字可见度下限. </summary>
        public const float MIN_TEXT_OPACITY = .6f;

        public const float DEFAULT_FLOATING_BACKGROUND_OPACITY = .4f;

        public const float DEFAULT_FLOATING_TEXT_OPACITY = 1f;

        internal const float DEFAULT_FLOATING_MONITOR_BACKGROUND_OPACITY = .5f;

        internal const int DEFAULT_FLOATING_FRAME_TIME_BASELINE_FPS = 30;

        internal const string EXTERNAL_FONT_PREFIX = "external:";

        /// <summary> 百分比控件下限. </summary>
        public const int MIN_PERCENTAGE = 0;

        /// <summary> 百分比控件上限. </summary>
        public const int MAX_PERCENTAGE = 100;

        /// <summary> 预设和宏网格按钮尺寸等级下限. </summary>
        public const int MIN_PRESET_BUTTON_SIZE = 0;

        /// <summary> 预设和宏网格按钮尺寸等级上限. </summary>
        public const int MAX_PRESET_BUTTON_SIZE = 100;

        public const int DEFAULT_PRESET_BUTTON_SIZE = 50;

        public const int DEFAULT_MACRO_BUTTON_SIZE = 40;

        public const int DEFAULT_MACRO_BODY_LINES = 1;

        /// <summary> 自定义宏正文行数上限, 包含空行和注释. </summary>
        public const int MAX_MACRO_BODY_LINES = 128;

        /// <summary> 宏循环次数下限. </summary>
        public const int MIN_MACRO_REPEAT_COUNT = 1;

        /// <summary> 宏循环次数上限. </summary>
        public const int MAX_MACRO_REPEAT_COUNT = 128;

        /// <summary> 控制台日志和堆栈正文的默认逻辑字号. </summary>
        public const int DEFAULT_CONSOLE_FONT_SIZE = 15;

        public const int MIN_CONSOLE_FONT_SIZE = DEFAULT_CONSOLE_FONT_SIZE - 3;

        public const int MAX_CONSOLE_FONT_SIZE = DEFAULT_CONSOLE_FONT_SIZE + 3;

        /// <summary> 控制台初始逻辑日志范围. </summary>
        public const int CONSOLE_RECENT_LOG_COUNT = 100;

        /// <summary> 控制台每帧准备行数上限. </summary>
        public const int CONSOLE_ROWS_PER_FRAME = 20;

        public const double CONSOLE_PREPARATION_SECONDS = .016;

        public const int CHEAT_COMMANDS_PER_FRAME = 5;

        public const int CHEAT_PARAMETERS_PER_FRAME = 2;

        public const int PRESET_ITEMS_PER_FRAME = 8;

        public const int OPTIONS_ROWS_PER_FRAME = 3;

        public const int SELECTOR_VISIBLE_ITEMS = 5;

        public const int SEARCH_HISTORY_VISIBLE_ITEMS = 10;

        /// <summary> 连续设置修改的合并保存延迟, 秒. </summary>
        public const float CONFIG_SAVE_DELAY = .2f;

        /// <summary> 保存失败后的重试间隔, 秒. </summary>
        public const float CONFIG_SAVE_RETRY_DELAY = 1f;
    }
}
