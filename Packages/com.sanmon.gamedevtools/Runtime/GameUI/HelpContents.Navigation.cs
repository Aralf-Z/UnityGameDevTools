using System;

namespace Sanmon.GameDevTools.GameUI
{
    internal static partial class HelpContents
    {
        internal static HelpGroup[] Navigation => new HelpGroup[]
        {
            new(Localization.Get("help.group.overview"), HelpTopic.Window, HelpTopic.ToolSettings),
            new(Localization.Get("help.group.console"), HelpTopic.Console, HelpTopic.Stack, HelpTopic.ConsoleSettings),
            new(Localization.Get("help.group.cheat"), HelpTopic.CheatCommands, HelpTopic.CheatParameters, HelpTopic.CheatPresets, HelpTopic.CheatSettings),
            new(Localization.Get("help.group.macro"), HelpTopic.MacroLibrary, HelpTopic.MacroEditor, HelpTopic.MacroSyntax, HelpTopic.CheatMacros),
            new(Localization.Get("help.group.options"), HelpTopic.InterfaceSettings),
            new(Localization.Get("help.group.floating"), HelpTopic.FloatingSettings)
        };

        /// <summary> 返回当前主题的分组与标题, 用于帮助正文的路径. </summary>
        internal static string GetPath(HelpTopic topic)
        {
            foreach (var group in Navigation)
            {
                if (Array.IndexOf(group.Topics, topic) >= 0)
                {
                    return group.Title + " / " + Get(topic).Title;
                }
            }

            return Get(topic).Title;
        }
    }

    /// <summary> 只定义导航分组, 文案仍由各主题独立维护. </summary>
    internal sealed class HelpGroup
    {
        internal string Title { get; }

        internal HelpTopic[] Topics { get; }

        internal HelpGroup(string title, params HelpTopic[] topics)
        {
            Title = title;
            Topics = topics;
        }
    }
}
