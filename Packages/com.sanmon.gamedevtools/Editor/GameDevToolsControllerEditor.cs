using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.GameUI;

namespace Sanmon.GameDevTools.Editor
{
    /// <summary> 直接编辑唯一 JSON 配置, 不向总控序列化第二份配置. </summary>
    [CustomEditor(typeof(GameDevToolsController))]
    public sealed class GameDevToolsControllerEditor : UnityEditor.Editor
    {
        private const string LANGUAGE_PREFERENCE = "Sanmon.GameDevTools.Inspector.English";

        private readonly List<Action<GameDevToolsConfig>> _refresh = new(); // 使用无通知更新同步 Inspector 和运行时 Options.

        private VisualElement _root;

        private Label _status;

        private bool _english;

        public override VisualElement CreateInspectorGUI()
        {
            _root = new VisualElement();
            BuildInspector(_root);
            _root.schedule.Execute(RefreshStatus)
                .Every(250);
            return _root;
        }

        private void BuildInspector(VisualElement root)
        {
            _refresh.Clear();
            root.Clear();
            var languages = new VisualElement
            {
                style =
                { flexDirection = FlexDirection.Row }
            };
            var chinese = new Button(() => SetLanguage(false)) { text = "简体中文" };
            var english = new Button(() => SetLanguage(true)) { text = "English" };

            chinese.SetEnabled(_english);
            english.SetEnabled(!_english);
            languages.Add(chinese);
            languages.Add(english);
            root.Add(languages);
            root.Add(new HelpBox(Text("修改完成后立即写入 JSON. 命令控制器设置和开关键启用状态在下次启动生效; 开关键, 窗口开关行为与浮标设置即时生效.", "Changes are saved to JSON immediately. Command settings and the shortcut enable setting apply on next startup; shortcut keys, window behavior and floating settings apply immediately."), HelpBoxMessageType.Info));
            var path = new TextField(Text("数据文件", "Data file"))
            { value = Config.FilePath, isReadOnly = true };
            var pathRow = new VisualElement
            {
                style =
                { flexDirection = FlexDirection.Row, alignItems = Align.Center }
            };

            pathRow.style.minWidth = 0;
            // 路径不参与最小内容宽度计算, 窄 Inspector 中优先为按钮保留空间.
            path.style.flexBasis = 0;
            path.style.flexGrow = 1;
            path.style.flexShrink = 1;
            path.style.minWidth = 0;
            path.style.overflow = Overflow.Hidden;
            pathRow.Add(path);
            var open = new Button(OpenConfigFile)
            { text = Text("打开", "Open"), tooltip = Text("使用系统默认 JSON 编辑器打开数据文件", "Open the data file in the system's default JSON editor") };

            open.style.width = 48;
            open.style.minWidth = 48;
            open.style.flexShrink = 0;
            pathRow.Add(open);
            root.Add(pathRow);
            _status = new Label();
            root.Add(_status);
            AddShortcutModifier(root);
            AddShortcutKey(root);
            AddToggle(root, Text("开关键启用", "Enable shortcut"), data => data.shortcutEnabled, (data, value) => data.shortcutEnabled = value);
            AddToggle(root, Text("打开时按开关键最小化", "Minimize with shortcut when open"), data => data.minimizeOnShortcut, (data, value) => data.minimizeOnShortcut = value);
            var pages = new List<string>
            { "console", "cheat", "macro", "option" };
            var page = new DropdownField(Text("初始页面", "Initial page"), pages, pages.Contains(Config.MainTagger) ? Config.MainTagger : Config.defaultMainTagger)
            { formatListItemCallback = PageName, formatSelectedValueCallback = PageName };

            page.RegisterValueChangedCallback(evt =>
            {
                Config.MainTagger = evt.newValue;
            });
            _refresh.Add(data => page.SetValueWithoutNotify(pages.Contains(Config.MainTagger) ? Config.MainTagger : Config.defaultMainTagger));
            root.Add(page);
            AddInteger(root, Text("输入历史容量", "Input history capacity"), data => data.inputHistoryCapacity, (data, value) => data.inputHistoryCapacity = value);
            AddInteger(root, Text("命令缓存容量", "Command cache capacity"), data => data.commandQueryCacheCapacity, (data, value) => data.commandQueryCacheCapacity = value);
            AddInteger(root, Text("补全数量", "Completion count"), data => data.alternativeCommandCount, (data, value) => data.alternativeCommandCount = value);
            AddToggle(root, Text("Console 图标", "Console icons"), data => data.consoleShowLogIcons, (data, value) => data.consoleShowLogIcons = value);
            AddToggle(root, Text("Console 时间戳", "Console timestamps"), data => data.consoleShowTimestamps, (data, value) => data.consoleShowTimestamps = value);
            AddToggle(root, Text("记录失败命令", "Record failed commands"), data => data.recordFailedCommand, (data, value) => data.recordFailedCommand = value);
            AddToggle(root, Text("输出命令异常堆栈", "Output command exception stack"), data => data.outputVmExceptionStack, (data, value) => data.outputVmExceptionStack = value);
            AddToggle(root, Text("浮标显示最新日志", "Show latest logs in floating view"), data => data.floatingShowLatestLogs, (data, value) => data.floatingShowLatestLogs = value);
            AddLogCountSlider(root);
            AddPercentage(root, Text("背景透明度 (%)", "Background opacity (%)"), data => data.floatingLogBackgroundOpacity, (data, value) => data.floatingLogBackgroundOpacity = value);
            AddPercentage(root, Text("日志文字透明度 (%)", "Log text opacity (%)"), data => data.floatingLogTextOpacity, (data, value) => data.floatingLogTextOpacity = value);
            var buttons = new VisualElement
            {
                style =
                { flexDirection = FlexDirection.Row }
            };

            buttons.Add(new Button(Config.Reload) { text = Text("重新读取设置", "Reload settings") });
            buttons.Add(new Button(Config.Reset) { text = Text("恢复默认", "Restore defaults") });
            buttons.Add(new Button(ReimportResources)
            { text = Text("重新导入资源", "Reimport resources"), tooltip = Text("使用 DefaultResources 覆盖项目中的同路径资源, 包括 Style.asset 和语言包, 并补齐缺失资源", "Overwrite matching project resources from DefaultResources, including Style.asset and language packs, and add missing resources") });
            root.Add(buttons);
            Refresh();
        }

        // Inspector 语言独立保存, 不读写游戏内 UI 的语言配置.
        private void SetLanguage(bool english)
        {
            if (_english == english) return;

            _english = english;
            EditorPrefs.SetBool(LANGUAGE_PREFERENCE, english);
            BuildInspector(_root);
        }

        private string Text(string chinese, string english) => _english ? english : chinese;

        private string PageName(string page) => page switch
        {
            "console" => Text("控制台", "Console"),
            "cheat" => Text("作弊", "Cheat"),
            "macro" => Text("宏", "Macro"),
            "option" => Text("设置", "Options"),
            _ => page
        };

        // 只在文件缺失时创建配置, 避免覆盖外部编辑器已经修改的内容.
        private void OpenConfigFile()
        {
            if (!File.Exists(Config.FilePath) && !Config.Save()) return;

            try
            {
                EditorUtility.OpenWithDefaultApp(Config.FilePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[GameDevTools] {Text("打开数据文件失败.", "Failed to open the data file.")} {exception.Message}");
            }
        }

        private void ReimportResources()
        {
            try
            {
                StyleInitializer.ReimportProjectResources();
                Debug.Log("[GameDevTools] " + Text("资源重新导入完成: ", "Resources reimported: ") + StyleInitializer.AssetRoot);
            }
            catch (Exception exception)
            {
                Debug.LogError("[GameDevTools] " + Text("资源重新导入失败.\n", "Resource reimport failed.\n") + exception);
            }
        }

        // 无通知刷新避免写回配置形成循环.
        private void Refresh()
        {
            var data = Config.Snapshot();

            foreach (var refresh in _refresh)
            {
                refresh(data);
            }

            RefreshStatus();
        }

        private void RefreshStatus()
        {
            if (_status == null) return;

            var controller = target as GameDevToolsController;

            if (!Application.isPlaying || controller == null)
            {
                _status.text = Text("尚未启动. 首次打开工具时加载界面.", "Not started. The UI loads when the tool is first opened.");
                return;
            }

            _status.text = !controller.IsViewCreated
                ? Text("界面尚未创建, 首次打开时加载.", "UI not created. It loads when first opened.")
                : controller.IsOpen
                    ? Text("界面已创建, 工具已打开.", "UI created. The tool is open.")
                    : Text("界面已创建, 工具已关闭.", "UI created. The tool is closed.");
        }

        // 编辑单个字段时合并最新内存数据, 不覆盖 Options 刚修改的其他字段.
        private void AddToggle(VisualElement root, string label, Func<GameDevToolsConfig, bool> getter, Action<GameDevToolsConfig, bool> setter)
        {
            var field = new Toggle(label);

            field.RegisterValueChangedCallback(evt => Config.Edit(data => setter(data, evt.newValue)));
            _refresh.Add(data => field.SetValueWithoutNotify(getter(data)));
            root.Add(field);
        }

        // 数字编辑提交后由 Config 统一校正范围并保存.
        private void AddInteger(VisualElement root, string label, Func<GameDevToolsConfig, int> getter, Action<GameDevToolsConfig, int> setter)
        {
            var field = new IntegerField(label)
            { isDelayed = true };

            field.RegisterValueChangedCallback(evt => Config.Edit(data => setter(data, evt.newValue)));
            _refresh.Add(data => field.SetValueWithoutNotify(getter(data)));
            root.Add(field);
        }

        // 浮标条数与运行时入口使用相同的滑动范围.
        private void AddLogCountSlider(VisualElement root)
        {
            var field = new SnappingSliderInt(Text("浮标日志条数", "Floating log lines"), Config.MIN_FLOATING_LOG_COUNT, Config.MAX_FLOATING_LOG_COUNT)
            { showInputField = true };

            field.RegisterValueChangedCallback(evt => Config.Edit(data => data.floatingLogLineCount = evt.newValue));
            _refresh.Add(data => field.SetValueWithoutNotify(data.floatingLogLineCount));
            root.Add(field);
        }

        // 显示透明度百分比, JSON 保存归一化透明度.
        private void AddPercentage(VisualElement root, string label, Func<GameDevToolsConfig, float> getter, Action<GameDevToolsConfig, float> setter)
        {
            var field = new SnappingSliderInt(label, Config.MIN_PERCENTAGE, Config.MAX_PERCENTAGE)
            { showInputField = true };

            field.RegisterValueChangedCallback(evt => Config.Edit(data => setter(data, Mathf.Clamp(evt.newValue, Config.MIN_PERCENTAGE, Config.MAX_PERCENTAGE) / (float)Config.MAX_PERCENTAGE)));
            _refresh.Add(data => field.SetValueWithoutNotify(Mathf.RoundToInt(getter(data) * Config.MAX_PERCENTAGE)));
            root.Add(field);
        }

        private void AddShortcutKey(VisualElement root)
        {
            var names = ToolShortcut.Keys.Select(ToolShortcut.GetKeyOptionName)
                .ToList();
            var field = new DropdownField(Text("开关键基础键", "Shortcut key"), names, names.IndexOf(ToolShortcut.GetKeyOptionName(Config.KeyCode)));

            field.RegisterValueChangedCallback(evt =>
            {
                var index = names.IndexOf(evt.newValue);

                if (index >= 0)
                {
                    Config.Edit(data => data.keyCode = ToolShortcut.Keys[index]);
                }
            });
            _refresh.Add(data => field.SetValueWithoutNotify(ToolShortcut.GetKeyOptionName(ToolShortcut.NormalizeKey(data.keyCode))));
            root.Add(field);
        }

        private void AddShortcutModifier(VisualElement root)
        {
            var modifiers = new[] { ShortcutModifier.None, ShortcutModifier.Ctrl, ShortcutModifier.Alt, ShortcutModifier.Shift };
            var names = new List<string> { Text("无", "None"), "Ctrl", "Alt", "Shift" };
            var field = new DropdownField(Text("开关键修饰键", "Shortcut modifier"), names, Array.IndexOf(modifiers, Config.KeyModifier));

            field.RegisterValueChangedCallback(evt =>
            {
                var index = names.IndexOf(evt.newValue);

                if (index >= 0)
                {
                    Config.Edit(data => data.keyModifier = modifiers[index]);
                }
            });
            _refresh.Add(data => field.SetValueWithoutNotify(names[Array.IndexOf(modifiers, ToolShortcut.NormalizeModifier(data.keyModifier))]));
            root.Add(field);
        }

        // Inspector 关闭或程序集重载后不能保留旧控件引用.
        private void OnEnable()
        {
            _english = EditorPrefs.GetBool(LANGUAGE_PREFERENCE, false);
            Config.e_onChanged += Refresh;
        }

        private void OnDisable()
        {
            Config.e_onChanged -= Refresh;
            _refresh.Clear();
            _status = null;
            _root = null;
        }
    }
}
