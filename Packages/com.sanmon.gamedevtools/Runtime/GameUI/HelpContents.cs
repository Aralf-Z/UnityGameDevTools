using System.Collections.Generic;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 主工具帮助的稳定标识和特性顺序, 显示文案由语言 JSON 提供. </summary>
    internal static partial class HelpContents
    {
        private static Dictionary<HelpTopic, HelpSection> _topics;

        private static int _version = -1; // 仅语言提交后重建文案, 不重建窗口.

        private static Dictionary<HelpTopic, HelpSection> CreateTopics() => new()
        {
            [HelpTopic.ToolSettings] = new(Localization.Get("help.ToolSettings.title"), new HelpFeature(Localization.Get("help.ToolSettings.feature1.title"), Localization.Get("help.ToolSettings.feature1.body")), new HelpFeature(Localization.Get("help.ToolSettings.feature2.title"), Localization.Get("help.ToolSettings.feature2.body"))),
            [HelpTopic.InterfaceSettings] = new(Localization.Get("help.InterfaceSettings.title"), new HelpFeature(Localization.Get("help.InterfaceSettings.feature1.title"), Localization.Get("help.InterfaceSettings.feature1.body")), new HelpFeature(Localization.Get("help.InterfaceSettings.feature2.title"), Localization.Get("help.InterfaceSettings.feature2.body")), new HelpFeature(Localization.Get("help.InterfaceSettings.feature3.title"), Localization.Get("help.InterfaceSettings.feature3.body")), new HelpFeature(Localization.Get("help.InterfaceSettings.feature4.title"), Localization.Get("help.InterfaceSettings.feature4.body")), new HelpFeature(Localization.Get("help.InterfaceSettings.feature5.title"), Localization.Get("help.InterfaceSettings.feature5.body")), new HelpFeature(Localization.Get("help.InterfaceSettings.feature6.title"), Localization.Get("help.InterfaceSettings.feature6.body"))),
            [HelpTopic.Window] = new(Localization.Get("help.Window.title"), new HelpFeature(Localization.Get("help.Window.feature1.title"), Localization.Get("help.Window.feature1.body")), new HelpFeature(Localization.Get("help.Window.feature2.title"), Localization.Get("help.Window.feature2.body")), new HelpFeature(Localization.Get("help.Window.feature3.title"), Localization.Get("help.Window.feature3.body")), new HelpFeature(Localization.Get("help.Window.feature4.title"), Localization.Get("help.Window.feature4.body"))),
            [HelpTopic.Console] = new(Localization.Get("help.Console.title"), new HelpFeature(Localization.Get("help.Console.feature1.title"), Localization.Get("help.Console.feature1.body")), new HelpFeature(Localization.Get("help.Console.feature2.title"), Localization.Get("help.Console.feature2.body")), new HelpFeature(Localization.Get("help.Console.feature3.title"), Localization.Get("help.Console.feature3.body")), new HelpFeature(Localization.Get("help.Console.feature4.title"), Localization.Get("help.Console.feature4.body")), new HelpFeature(Localization.Get("help.Console.feature5.title"), Localization.Get("help.Console.feature5.body")), new HelpFeature(Localization.Get("help.Console.feature6.title"), Localization.Get("help.Console.feature6.body"))),
            [HelpTopic.Stack] = new(Localization.Get("help.Stack.title"), new HelpFeature(Localization.Get("help.Stack.feature1.title"), Localization.Get("help.Stack.feature1.body")), new HelpFeature(Localization.Get("help.Stack.feature2.title"), Localization.Get("help.Stack.feature2.body")), new HelpFeature(Localization.Get("help.Stack.feature3.title"), Localization.Get("help.Stack.feature3.body"))),
            [HelpTopic.CheatCommands] = new(Localization.Get("help.CheatCommands.title"), new HelpFeature(Localization.Get("help.CheatCommands.feature1.title"), Localization.Get("help.CheatCommands.feature1.body")), new HelpFeature(Localization.Get("help.CheatCommands.feature2.title"), Localization.Get("help.CheatCommands.feature2.body")), new HelpFeature(Localization.Get("help.CheatCommands.feature3.title"), Localization.Get("help.CheatCommands.feature3.body"))),
            [HelpTopic.CheatParameters] = new(Localization.Get("help.CheatParameters.title"), new HelpFeature(Localization.Get("help.CheatParameters.feature1.title"), Localization.Get("help.CheatParameters.feature1.body"))),
            [HelpTopic.CheatPresets] = new(Localization.Get("help.CheatPresets.title"), new HelpFeature(Localization.Get("help.CheatPresets.feature1.title"), Localization.Get("help.CheatPresets.feature1.body")), new HelpFeature(Localization.Get("help.CheatPresets.feature2.title"), Localization.Get("help.CheatPresets.feature2.body")), new HelpFeature(Localization.Get("help.CheatPresets.feature3.title"), Localization.Get("help.CheatPresets.feature3.body"))),
            [HelpTopic.CheatMacros] = new(Localization.Get("help.CheatMacros.title"), new HelpFeature(Localization.Get("help.CheatMacros.feature1.title"), Localization.Get("help.CheatMacros.feature1.body")), new HelpFeature(Localization.Get("help.CheatMacros.feature2.title"), Localization.Get("help.CheatMacros.feature2.body"))),
            [HelpTopic.MacroLibrary] = new(Localization.Get("help.MacroLibrary.title"), new HelpFeature(Localization.Get("help.MacroLibrary.feature1.title"), Localization.Get("help.MacroLibrary.feature1.body")), new HelpFeature(Localization.Get("help.MacroLibrary.feature2.title"), Localization.Get("help.MacroLibrary.feature2.body"))),
            [HelpTopic.MacroEditor] = new(Localization.Get("help.MacroEditor.title"), new HelpFeature(Localization.Get("help.MacroEditor.feature1.title"), Localization.Get("help.MacroEditor.feature1.body")), new HelpFeature(Localization.Get("help.MacroEditor.feature2.title"), Localization.Get("help.MacroEditor.feature2.body")), new HelpFeature(Localization.Get("help.MacroEditor.feature3.title"), Localization.Get("help.MacroEditor.feature3.body"))),
            [HelpTopic.MacroSyntax] = new(Localization.Get("help.MacroSyntax.title"), new HelpFeature(Localization.Get("help.MacroSyntax.feature1.title"), Localization.Get("help.MacroSyntax.feature1.body")), new HelpFeature(Localization.Get("help.MacroSyntax.feature2.title"), Localization.Get("help.MacroSyntax.feature2.body")), new HelpFeature(Localization.Get("help.MacroSyntax.feature3.title"), Localization.Get("help.MacroSyntax.feature3.body")), new HelpFeature(Localization.Get("help.MacroSyntax.feature4.title"), Localization.Get("help.MacroSyntax.feature4.body"))),
            [HelpTopic.ConsoleSettings] = new(Localization.Get("help.ConsoleSettings.title"), new HelpFeature(Localization.Get("help.ConsoleSettings.feature1.title"), Localization.Get("help.ConsoleSettings.feature1.body")), new HelpFeature(Localization.Get("help.ConsoleSettings.feature2.title"), Localization.Get("help.ConsoleSettings.feature2.body"))),
            [HelpTopic.CheatSettings] = new(Localization.Get("help.CheatSettings.title"), new HelpFeature(Localization.Get("help.CheatSettings.feature1.title"), Localization.Get("help.CheatSettings.feature1.body")), new HelpFeature(Localization.Get("help.CheatSettings.feature2.title"), Localization.Get("help.CheatSettings.feature2.body")), new HelpFeature(Localization.Get("help.CheatSettings.feature3.title"), Localization.Get("help.CheatSettings.feature3.body"))),
            [HelpTopic.FloatingSettings] = new(Localization.Get("help.FloatingSettings.title"), new HelpFeature(Localization.Get("help.FloatingSettings.feature1.title"), Localization.Get("help.FloatingSettings.feature1.body")), new HelpFeature(Localization.Get("help.FloatingSettings.feature2.title"), Localization.Get("help.FloatingSettings.feature2.body")))
        };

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

    /// <summary> 一个主题及其按阅读顺序排列的特性. </summary>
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

    /// <summary> 每项特性只维护标题与纯文本正文. </summary>
    internal readonly struct HelpFeature
    {
        internal string Title { get; }

        internal string Body { get; }

        /// <summary> 创建特性文案, 不包含分页和 UI 信息. </summary>
        internal HelpFeature(string title, string body)
        {
            Title = title;
            Body = body;
        }
    }
}
