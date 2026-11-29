namespace Sanmon.GameDevTools.GameUI
{
    internal static partial class HelpContents
    {
        internal static HelpGroup[] navigation => new HelpGroup[]
        { new(Localization.Get("help.group.overview"), HelpTopic.Window), new(Localization.Get("help.group.console"), HelpTopic.Console, HelpTopic.Stack), new(Localization.Get("help.group.cheat"), HelpTopic.CheatCommands, HelpTopic.CheatParameters, HelpTopic.CheatPresets, HelpTopic.CheatMacros), new(Localization.Get("help.group.macro"), HelpTopic.MacroLibrary, HelpTopic.MacroEditor, HelpTopic.MacroSyntax), new(Localization.Get("help.group.options"), HelpTopic.InterfaceSettings, HelpTopic.ToolSettings, HelpTopic.ConsoleSettings, HelpTopic.CheatSettings, HelpTopic.FloatingSettings) };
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
