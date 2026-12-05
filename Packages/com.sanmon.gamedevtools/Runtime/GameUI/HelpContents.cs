using System.Collections.Generic;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 主工具帮助的稳定标识和功能说明顺序, 显示文案由语言 JSON 提供. </summary>
    internal static partial class HelpContents
    {
        private static Dictionary<HelpTopic, HelpSection> _topics;

        private static int _version = -1; // 仅语言提交后重建文案, 不重建窗口.

        internal static HelpSection Get(HelpTopic topic)
        {
            if (_topics == null || _version != Localization.Version)
            {
                _topics = CreateTopics();
                _version = Localization.Version;
            }

            return _topics[topic];
        }

        internal static void ReleaseCache()
        {
            _topics = null;
            _version = -1;
        }

        private static Dictionary<HelpTopic, HelpSection> CreateTopics() => new()
        {
            [HelpTopic.Window] = CreateTopic(HelpTopic.Window, 4),
            [HelpTopic.ToolSettings] = CreateTopic(HelpTopic.ToolSettings, 2),
            [HelpTopic.Console] = CreateTopic(HelpTopic.Console, 7),
            [HelpTopic.Stack] = CreateTopic(HelpTopic.Stack, 1),
            [HelpTopic.ConsoleSettings] = CreateTopic(HelpTopic.ConsoleSettings, 1),
            [HelpTopic.CheatCommands] = CreateTopic(HelpTopic.CheatCommands, 3),
            [HelpTopic.CheatParameters] = CreateTopic(HelpTopic.CheatParameters, 1),
            [HelpTopic.CheatPresets] = CreateTopic(HelpTopic.CheatPresets, 2),
            [HelpTopic.CheatSettings] = CreateTopic(HelpTopic.CheatSettings, 2),
            [HelpTopic.MacroLibrary] = CreateTopic(HelpTopic.MacroLibrary, 2),
            [HelpTopic.MacroEditor] = CreateTopic(HelpTopic.MacroEditor, 2),
            [HelpTopic.MacroSyntax] = CreateTopic(HelpTopic.MacroSyntax, 4),
            [HelpTopic.CheatMacros] = CreateTopic(HelpTopic.CheatMacros, 2),
            [HelpTopic.InterfaceSettings] = CreateTopic(HelpTopic.InterfaceSettings, 3),
            [HelpTopic.FloatingSettings] = CreateTopic(HelpTopic.FloatingSettings, 3)
        };

        // 各语言使用相同的功能顺序, 分页不参与内容定义.
        private static HelpSection CreateTopic(HelpTopic topic, int featureCount)
        {
            var prefix = "help." + topic;
            var features = new HelpFeature[featureCount];

            for (var index = 0; index < featureCount; index++)
            {
                var key = prefix + ".feature" + (index + 1);

                features[index] = new HelpFeature(Localization.Get(key + ".title"), Localization.Get(key + ".body"));
            }

            return new HelpSection(Localization.Get(prefix + ".title"), features);
        }
    }

    /// <summary> 帮助入口使用的稳定标识, 不依赖显示标题. </summary>
    internal enum HelpTopic
    {
        Window = 0,
        Console = 1,
        Stack = 2,
        CheatCommands = 3,
        CheatParameters = 4,
        CheatPresets = 5,
        CheatMacros = 6,
        MacroLibrary = 7,
        MacroEditor = 8,
        MacroSyntax = 9,
        ConsoleSettings = 10,
        FloatingSettings = 11,
        CheatSettings = 12,
        InterfaceSettings = 13,
        ToolSettings = 14
    }

    /// <summary> 一个主题及其按阅读顺序排列的功能说明. </summary>
    internal sealed class HelpSection
    {
        internal string Title { get; }

        internal IReadOnlyList<HelpFeature> Features { get; }

        internal HelpSection(string title, params HelpFeature[] features)
        {
            Title = title;
            Features = features;
        }
    }

    /// <summary> 单个功能主题的标题, 正文及解析后的关键词链接. </summary>
    internal readonly struct HelpFeature
    {
        internal string Title { get; }

        internal string Body { get; }

        internal IReadOnlyList<HelpLink> Links { get; }

        internal HelpFeature(string title, string body, IReadOnlyList<HelpLink> links = null)
        {
            Title = title;
            Body = body;
            Links = links ?? System.Array.Empty<HelpLink>();
        }
    }
}
