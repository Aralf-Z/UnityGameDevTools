using System;
using System.Collections.Generic;
using System.Linq;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools
{
    public static partial class Config
    {
        internal const int FLOATING_MACRO_SHORTCUT_COUNT = 2;

        internal static string GetFloatingMacroShortcutId(int slot)
        {
            RequireShortcutSlot(slot);
            return Data.floatingMacroShortcuts[slot];
        }

        /// <summary> 空 ID 清空槽位, 支持内置宏和已保存自定义宏. </summary>
        internal static bool SetFloatingMacroShortcut(int slot, string id)
        {
            RequireShortcutSlot(slot);
            id ??= string.Empty;
            if (id.Length > 0 && !Macro.IsBuiltInId(id) && !IsSavedMacro(id)) return false;

            if (Data.floatingMacroShortcuts[slot] == id) return true;

            Data.floatingMacroShortcuts[slot] = id;
            Save();
            return true;
        }

        internal static bool IsSavedMacro(string id) => !string.IsNullOrEmpty(id) && Document.macros.Any(value => value.id == id);

        private static void RequireShortcutSlot(int slot)
        {
            if (slot < 0 || slot >= FLOATING_MACRO_SHORTCUT_COUNT) throw new ArgumentOutOfRangeException(nameof(slot));
        }

        private static void NormalizeMacroShortcuts(GameDevToolsConfig data)
        {
            var saved = data.floatingMacroShortcuts ?? new List<string>();

            data.floatingMacroShortcuts = Enumerable.Range(0, FLOATING_MACRO_SHORTCUT_COUNT)
                .Select(index => index < saved.Count ? saved[index] ?? string.Empty : string.Empty)
                .ToList();
        }

        private static void RemoveUnavailableMacroShortcuts(GameDevToolsConfig data, IEnumerable<string> ids)
        {
            var available = new HashSet<string>(ids, StringComparer.Ordinal);

            for (var slot = 0; slot < FLOATING_MACRO_SHORTCUT_COUNT; slot++)
            {
                var id = data.floatingMacroShortcuts[slot];

                // 内置宏稍后由命令注册, 读取存档或删除自定义宏时保留其稳定 ID.
                if (!Macro.IsBuiltInId(id) && !available.Contains(id)) data.floatingMacroShortcuts[slot] = string.Empty;
            }
        }
    }
}
