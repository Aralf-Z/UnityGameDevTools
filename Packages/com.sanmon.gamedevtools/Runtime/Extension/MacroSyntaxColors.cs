using System;
using System.Linq;

namespace Sanmon.GameDevTools.Extension
{
    /// <summary> 宏编辑器共享的有限配色, 配置只接受预选颜色. </summary>
    internal static class MacroSyntaxColors
    {
        internal const string DEFAULT_WAIT = "#9CDCFE";

        internal const string DEFAULT_REPEAT = "#B5CEA8";

        internal const string ERROR = "#F27A5F";

        internal const string TEXT = "#E2E8F0";

        internal static readonly string[] palette =
        { DEFAULT_WAIT, DEFAULT_REPEAT, "#DCDCAA", "#CE9178", "#C586C0", TEXT };

        internal static string Normalize(string value, string fallback) => palette.FirstOrDefault(color => string.Equals(color, value, StringComparison.OrdinalIgnoreCase)) ?? fallback;
    }
}
