using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools
{
    public static partial class Config
    {
        internal const int FLOATING_MACRO_SHORTCUT_COUNT = 2;

        internal const KeyCode DEFAULT_MACRO_SHORTCUT_KEY_1 = KeyCode.Alpha1;

        internal const KeyCode DEFAULT_MACRO_SHORTCUT_KEY_2 = KeyCode.Alpha2;

        internal static KeyCode GetMacroShortcutKey(int slot)
        {
            RequireShortcutSlot(slot);
            return Data.macroShortcutKeys[slot];
        }

        internal static void SetMacroShortcutKey(int slot, KeyCode key)
        {
            RequireShortcutSlot(slot);
            key = NormalizeMacroShortcutKey(slot, key);
            if (Data.macroShortcutKeys[slot] == key) return;

            if (!IsShortcutKeyAvailable(key, slot)) return;

            Data.macroShortcutKeys[slot] = key;
            Save();
        }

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

        /// <summary> macroSlot 为 -1 时检查开关键, 0 和 1 分别检查宏快捷槽. </summary>
        internal static bool IsShortcutKeyAvailable(KeyCode key, int macroSlot = -1) => IsShortcutKeyAvailable(Data, key, macroSlot);

        private static bool IsShortcutKeyAvailable(GameDevToolsConfig data, KeyCode key, int macroSlot)
        {
            if (macroSlot >= 0 && key == data.keyCode) return false;

            for (var slot = 0; slot < FLOATING_MACRO_SHORTCUT_COUNT; slot++)
            {
                if (slot != macroSlot && key == data.macroShortcutKeys[slot]) return false;
            }

            return true;
        }

        private static void RequireShortcutSlot(int slot)
        {
            if (slot < 0 || slot >= FLOATING_MACRO_SHORTCUT_COUNT) throw new ArgumentOutOfRangeException(nameof(slot));
        }

        private static void NormalizeMacroShortcuts(GameDevToolsConfig data)
        {
            var saved = data.floatingMacroShortcuts ?? new List<string>();
            var keys = data.macroShortcutKeys ?? new List<KeyCode>();

            data.floatingMacroShortcuts = Enumerable.Range(0, FLOATING_MACRO_SHORTCUT_COUNT)
                .Select(index => index < saved.Count ? saved[index] ?? string.Empty : string.Empty)
                .ToList();
            data.macroShortcutKeys = Enumerable.Range(0, FLOATING_MACRO_SHORTCUT_COUNT)
                .Select(index => NormalizeMacroShortcutKey(index, index < keys.Count ? keys[index] : KeyCode.None))
                .ToList();

            // 旧配置可能存在重复键位, 保留开关键及先出现的宏键位.
            for (var slot = 0; slot < FLOATING_MACRO_SHORTCUT_COUNT; slot++)
            {
                var key = data.macroShortcutKeys[slot];

                if (key != data.keyCode && (slot == 0 || key != data.macroShortcutKeys[0])) continue;

                var fallback = NormalizeMacroShortcutKey(slot, KeyCode.None);

                data.macroShortcutKeys[slot] = IsShortcutKeyAvailable(data, fallback, slot)
                    ? fallback
                    : ToolShortcut.Keys.First(candidate => IsShortcutKeyAvailable(data, candidate, slot));
            }
        }

        // 缺失或非法按键按槽位恢复默认值, 兼容旧存档.
        private static KeyCode NormalizeMacroShortcutKey(int slot, KeyCode key)
        {
            if (ToolShortcut.IsSupportedKey(key)) return key;

            return slot == 0 ? DEFAULT_MACRO_SHORTCUT_KEY_1 : DEFAULT_MACRO_SHORTCUT_KEY_2;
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
