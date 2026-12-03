# Game Dev Tools 使用文档

Unity 基线为 2022.3，开发工程使用 2022.3.62f3。

## 目录

- [安装与启动](#安装与启动)
- [注册命令与属性](#注册命令与属性)
- [Console：输入与日志](#console输入与日志)
- [Cheat：命令和参数预设](#cheat命令和参数预设)
- [Macro：宏编辑与执行](#macro宏编辑与执行)
- [浮标、快捷宏与帧率监控](#浮标快捷宏与帧率监控)
- [Options：外观与快捷键](#options外观与快捷键)
- [宿主接口与生命周期](#宿主接口与生命周期)
- [资源定制与本地数据](#资源定制与本地数据)
- [开发工程与排查](#开发工程与排查)

## 安装与启动

在 Unity 的 `Window > Package Manager` 中使用 `+ > Add package from git URL`：

```text
https://github.com/Aralf-Z/UnityGameDevTools.git?path=/Packages/com.sanmon.gamedevtools#master
```

此地址安装远程 `master` 中的代码，本地改动推送后才会出现在该地址。需要固定版本时，将分支替换为远程已存在的提交 SHA 或标签。版本号本身不会自动创建 Git 标签或发布远程包。

本地接入使用 `+ > Add package from disk`，选择 `Packages/com.sanmon.gamedevtools/package.json`。开发本仓库时，使用 Unity Hub 打开仓库根目录即可，包以 Embedded 形式编译。

1. 将 `Project Settings > Player > Active Input Handling` 设为 `Input Manager (Old)` 或 `Both`。
2. 在场景中新建 GameObject，添加 `Sanmon.GameDevTools.GameDevToolsController`。
3. 进入 Play Mode，默认按反引号键打开工具。需要由宿主管理入口时，可在 Controller 的 Inspector 中取消勾选“开关键启用”，再通过 `GameDevToolsController.Instance.Open()` 打开。
4. 使用 Console、Cheat、Macro、Options 四个页签。实例启动时建立命令服务，UI 在首次打开时创建。

自定义 `.asmdef` 的运行时程序集必须引用 `GameDevTools.Runtime`；普通 `Assembly-CSharp` 脚本可直接使用。Editor 程序集名为 `GameDevTools.Editor`。包依赖由 UPM 处理，无需额外安装异步库。

Controller 的 Inspector 在“开关键基础键”下方提供“开关键启用”（English：Enable shortcut）。新配置默认勾选，对应 `Config.ShortcutEnabled`，以 `settings.shortcutEnabled` 保存到 JSON；已有配置中明确保存的值继续保留。控制器在 `Awake()` 时读取此值，修改后在下次启动控制器时生效。游戏内 Options 不提供此开关。运行中即时切换使用 [宿主接口](#宿主接口与生命周期) 的 `SetShortcutEnabled(bool)`。

Inspector 顶部的“简中 / English”按钮切换该 Inspector 的字段、提示和状态文字，选择保存在编辑器偏好中，游戏内 UI 语言由 Options 独立设置。

## 注册命令与属性

将下面的脚本放入使用方的运行时程序集：

```csharp
using System.Collections.Generic;
using System.Threading.Tasks;
using RedSaw.CommandLineInterface;
using Sanmon.GameDevTools.Extension;
using UnityEngine;

public static class ToolExamples
{
    [CommandProperty("ToolExampleHealth")]
    public static int Health { get; set; } = 100;

    [Command(name: "Hello", desc: "输出测试消息", tag: "示例")]
    [MethodAlias("问候", "消息")]
    [Macro("打招呼", "\"Hello, Game Dev Tools!\"", "使用固定参数输出问候")]
    [ParamDefine(typeof(ToolExamples), nameof(HelloPresets))]
    public static void Hello(string message = "Hello, Game Dev Tools!")
    {
        Debug.Log(message);
    }

    public static List<ParamDefine> HelloPresets()
    {
        return new List<ParamDefine>
        {
            new ParamDefine("\"Hello, Game Dev Tools!\"", "问候", "输出一条普通日志", "基础"),
            new ParamDefine("\"v1.0.1\"", "版本消息", "输出一条版本消息", "基础")
        };
    }

    [Command(name: "LoadPreviewAsync", desc: "演示可等待命令", tag: "示例")]
    public static async Task LoadPreviewAsync()
    {
        await Task.Delay(100);
        Debug.Log("Preview ready");
    }
}
```

在 Console 中依次输入：

```text
Hello("Hello, Game Dev Tools!")
@ToolExampleHealth
@ToolExampleHealth = 80
```

`[Command]` 标记静态方法，`name` 是输入名称，`desc` 是说明，`tag` 用于分类。`[CommandProperty]` 公开静态字段或属性，以 `@名称` 访问；可读写能力受成员自身限制。返回对象支持成员访问、方法调用和索引。

初始化时扫描工具包及已加载、直接引用 `GameDevTools.Runtime` 的程序集。命令注册入口保留 `RedSaw.CommandLineInterface` 命名空间，面板扩展位于 `Sanmon.GameDevTools.Extension`。

业务类型参数可使用 `[CommandValueParser(typeof(目标类型))]` 标记静态转换方法，签名为 `bool Parse(string input, out object data)`。

## Console：输入与日志

![终端样式的 Console 与日志](Images/console-terminal.png)

底部输入框支持命令补全与参数提示。Enter 补全候选或执行输入，上下方向键在候选或已提交历史中导航。命令历史跨运行保存，Options 中可查看、复制、逐条删除或清空。

| 类型 | 来源 |
| --- | --- |
| Dev | 用户输入回显、命令结果、工具 Print、工具异常和宏状态 |
| Log | Unity 普通日志，例如业务命令内部的 Debug.Log |
| Warning | Unity 警告 |
| Error | Unity Error、Exception 和 Assert |

四种筛选可任意组合。图标、时间戳、连续重复折叠分别开关；折叠只合并原始顺序中连续且正文与堆栈相同的记录。关闭折叠可恢复原始条目，接收计数不受筛选和折叠影响。

日志在工具初始化后持续接收，关闭窗口或最小化不会停止采集。Console 先准备最近最多 100 条，向上滚动时继续加载更早记录；新日志按钮可返回最新输出。100 条是初始显示范围，不是总缓存上限。

点击日志更新堆栈详情，使用右边界箭头展开侧栏。可选择文字或复制完整原始堆栈，没有实际堆栈时禁用复制。清空输出会删除本次缓存、计数和选中状态。日志正文不会自动保存到本地 JSON。

## Cheat：命令和参数预设

![终端样式的 Cheat 参数预设](Images/cheat-terminal.png)

Cheat 将命令转换为分类列表和参数界面：

- 分类与搜索共同筛选，搜索匹配名称、别名、标签和描述，忽略大小写。
- `[MethodAlias]` 提供命令及参数显示别名，`[CheatIgnore]` 隐藏不适合面板展示的命令。无参方法声明 `[Macro]` 后自动按 `CheatIgnore` 处理，避免与宏入口重复；宏注册和控制台调用不受影响。有参方法即使所有参数都有默认值，也保留原命令入口，除非显式声明 `[CheatIgnore]`。
- 点击命令后填写参数执行，或选择预设。`ParamDefine.param` 是原始参数文本，字符串应保留引号。
- `[ParamDefine(typeof(收集类), nameof(收集方法))]` 对应公开静态方法，返回 `List<ParamDefine>`。预设支持名称、描述、标签及可选 `iconAsset` / Sprite 加载回调。
- 命令与宏可右键置顶，置顶项支持调整顺序；顶部固定宏入口集中展示内置和自定义宏。

命令、预设和宏网格的搜索框彼此独立，共用搜索历史。历史支持查看、复制、删除和清空，默认容量 16，范围 4–64。Cheat 底部可显示最近 0–3 行日志，0 表示隐藏，与浮标日志行数分别设置。

## Macro：宏编辑与执行

![终端样式的 Macro 编辑器](Images/macro-terminal.png)

| 来源 | 创建方式 | 行为 |
| --- | --- | --- |
| 内置宏 | 命令上添加 `[Macro("名称", "原始参数", "说明")]`，可声明多次 | 使用现有命令系统解析固定参数 |
| 自定义宏 | Macro 页创建、编辑并保存 | 使用逐行宏语法，保存到本地数据 |

编辑器支持名称、说明、正文、行号、语法颜色及编译诊断。错误包含原始行号，编译检查不会调用业务命令。草稿保留在当前会话，跨运行保留需要保存宏。

已注册前文示例命令后，将以下内容填写到宏正文：

```text
// 每次输出一条消息，循环间等待 0.2 秒
Repeat(3)
Hello("Hello, Game Dev Tools!")
WaitFor(0.2)
EndRepeat()

WaitFor(LoadPreviewAsync())
Hello("v1.0.1")
```

| 语法 | 作用与限制 |
| --- | --- |
| `命令(参数)` | 每行一个调用，普通调用不等待异步结果 |
| `// 注释` | 字符串外开始注释，允许空行 |
| `Repeat(次数)` / `EndRepeat()` | 1–128 的整数字面量，允许多个独立循环，不允许嵌套 |
| `WaitFor()` | 等待下一帧 |
| `WaitFor(0.2)` | 按非缩放时间等待秒数，暂停游戏时间仍可继续 |
| `WaitFor(命令调用)` | 调用一次并等待 Task、Task<T> 或 IEnumerator；同步返回即完成 |

正文最多 128 行，包含空行和注释。自定义宏只接受支持的命令调用，不是 C# 脚本环境，不能直接写 `@ToolExampleHealth = 80`、声明变量或调用其他宏；修改属性时可封装为命令。

同时只运行一个宏。停止会取消当前等待与后续行调度，不强制取消已启动的业务 Task；业务任务需要自己的取消机制。没有等待语句时连续执行，不自动分帧。

## 浮标、快捷宏与帧率监控

![终端样式的浮标、双快捷宏与性能监控](Images/floating-terminal.png)

上图为浮标区域的局部截图。后台 Editor 未获得焦点时，性能指标显示“—”，重新聚焦后开始采样。

标题栏最小化按钮将主窗口变成浮标。浮标可拖动、靠边停靠，点击可还原；开关键启用时也可按键还原。最小化和关闭窗口时日志与运行中的宏继续，页签、尺寸及编辑状态在当前会话保留。

在内置宏或已保存自定义宏上右键选择“快捷1 / 快捷2”，即可在浮标旁直接执行。已占用时提示覆盖的宏名，改名保留绑定，删除清理绑定。Options 和浮标设置均可清空两个槽位，绑定跨运行保存。

浮标可独立显示最新 1–10 条日志，分别调整背景与文字透明度，不受 Console 筛选和折叠影响。

| 指标 | 计算方式 |
| --- | --- |
| 实时 FPS | 最近一帧间隔换算 |
| 平均 FPS | 最近 10 秒有效帧间隔的平均值换算 |
| 1% Low | 采样中最慢 1% 帧的平均耗时换算为 FPS |
| 帧耗时曲线 | 毫秒帧间隔，峰值越高表示该帧越慢 |

前三项默认开启，曲线默认关闭。失焦停止采样，重新聚焦后开始新一段；恢复主窗口或关闭全部指标会清空本段数据。截图中的数值仅作功能展示，不代表性能基准。

## Options：外观与快捷键

![终端样式的 Options](Images/options-terminal.png)

可使用终端、赛博朋克、赛璐璐等样式，可用样式与默认顺序以 Style.asset 配置为准。本文截图统一选择终端与简体中文。默认字体为 Maple Mono NF CN Medium，内置中英文本地化。

主题、字体和语言通过 Style.asset 登记，切换时先准备再提交，保留当前窗口、输入、草稿及滚动状态。失败时回退或保留当前界面。整体透明度、浮标日志透明度和滚轮灵敏度分别设置。

Options 可设置开关键的可选修饰键（无 / Ctrl / Alt / Shift）与基础键，左右同类修饰键均可使用，额外修饰键不会触发。默认基础键为反引号，可改为 F1–F15、字母、顶部数字或标点键。开关键启用时，再次按键默认关闭工具，也可启用“打开时按开关键最小化”。按键绑定与最小化行为修改后即时生效；“开关键启用”仅在 Controller 的 Inspector 中配置，运行时状态由宿主接口控制。

窗口支持标题栏拖动、双击恢复位置和右下角缩放，宽高各限制在视口的 25%–100%。位置与尺寸只保留在当前运行。工具、浮标和帮助不会主动禁用游戏输入，宿主可按 IsOpen 协调输入。

帮助按钮跳转到对应主题，支持鼠标目录、分页、跳页、正文复制、标题栏拖动、关闭按钮及点击外部关闭。

## 宿主接口与生命周期

通过 `GameDevToolsController.Instance` 访问当前实例：

| 接口 | 用途 |
| --- | --- |
| `Open()` / `Close()` | 首次打开创建 UI；关闭隐藏窗口并提交待保存设置 |
| `SetShortcutEnabled(bool)` | 即时启用或禁用开关键，不改写 Inspector / JSON 中的启动配置 |
| `ShortcutEnabled` | 只读查询当前运行中的开关键启用状态 |
| `IsOpen` / `IsViewCreated` | 查询打开状态与 UI 是否创建 |
| `Print(string, LogType)` | 输出 Dev 日志，LogType 控制颜色，不触发 UI 创建 |
| `ClearOutput()` | 清空共享日志缓存和当前日志视图 |
| `RegisterFont(string, Font)` | 注册宿主持有的外部字体，名称用于显示与恢复选择 |
| `Restart()` | 重建命令及宏服务，保留日志并恢复窗口显示状态 |
| `Shutdown()` | 释放窗口、命令和宏服务，日志采集继续 |
| `ShutdownLogSystem()` | 单独停止日志采集并释放日志缓存 |
| `Console` / `Macros` | 访问当前服务，服务关闭后需重新获取引用 |

`Close()` 只改变显示状态；释放服务用 `Shutdown()`，恢复用 `Restart()`。同一时间保留一个控制器实例，重复组件会被禁用并移除。

在控制器完成 `Awake()` 后，可由宿主切换开关键响应：

```csharp
var controller = GameDevToolsController.Instance;
controller.SetShortcutEnabled(false); // 禁用开关键
controller.Open();                    // 仍可通过接口打开窗口
controller.SetShortcutEnabled(true);  // 启用开关键
bool shortcutEnabled = controller.ShortcutEnabled;
```

禁用开关键只停止按键触发的打开、关闭、最小化和还原，不会自动关闭当前窗口，日志、命令与宏服务继续运行，`Open()` / `Close()` 仍可调用。`Restart()` 保留当前 `ShortcutEnabled` 状态；重新启动控制器时才再次读取 Inspector 保存的启动配置。

## 资源定制与本地数据

包内 DefaultResources 是初始化模板。项目缺少 `Assets/Resources/Sanmon/GameDevTools/Style.asset` 时，Editor 复制模板并重映射副本 GUID；已有 Style 时，只补齐 `Icon/Shared` 和 `UIStyle/Shared` 中缺失的文件。自动初始化不覆盖已有内容，Style 的空样式或语言列表仅警告，不自动追加条目。运行时读取项目副本。Markdown 不复制到 Resources，字体许可随字体复制。

控制器 Inspector 中，“恢复默认”后面的“重新导入资源”会将 DefaultResources 的全部资源覆盖到项目中的对应路径，并补齐遗漏，包括 `Style.asset`、语言包、图标、字体和 UI 模板及其导入设置。已有资源 GUID 保留，内部引用映射到项目副本，模板以外的额外文件保留；`Style.asset` 中的列表会恢复为模板配置。

Style.asset 路径相对于 `Assets/Resources/Sanmon/GameDevTools/`：

| 列表 | 示例 | 维护方式 |
| --- | --- | --- |
| uiStyles | UIStyle/Terminal | 名称与路径，首个可加载项为默认 |
| fonts | Font/MapleMono-NF-CN-Medium | 字体路径，也可通过宿主接口注册 |
| languages | Localization/zh | 代码、原生名称和目录，含 ui、help、macro 三个 JSON |

公共 UXML、USS、六类纹理槽位、字体、本地化和 Icon 图文混排见 [UI 资源维护规范](../DefaultResources/README.md)。各套样式共用布局模板，差异通过各自样式和 UITextures.uss 配置。UI 按游戏渲染区域的 1920×1080 基准缩放，不读取显示器 DPI。

设置、保存的宏、置顶、快捷宏、搜索与命令历史统一存入：

```text
Application.persistentDataPath/development_data.json
```

Inspector 显示实际路径并提供打开入口。序列化使用 Newtonsoft Json，该文件属于使用方本地数据，不在包目录内。重置前先退出 Play Mode，备份后移走文件。日志、窗口位置与尺寸不跨运行保存。

## 开发工程与排查

仓库根目录是标准 Unity 工程，包位于 Packages/com.sanmon.gamedevtools，演示场景为 Assets/Scenes/SurvivorDemo.unity。演示游戏的 F1 等绑定由宿主设置，独立安装工具包的默认键仍是反引号。

| 现象 | 检查项 |
| --- | --- |
| 按键无法打开 | Play Mode、启用的控制器、旧 Input Manager、已保存快捷键，以及当前 `ShortcutEnabled` 状态；Inspector 的“开关键启用”修改后需下次启动控制器才生效 |
| 命令未出现 | 静态方法与特性、asmdef 的运行时引用；新增后重启模块或 Play Mode |
| 界面或样式缺失 | 项目 Resources、Style 路径与列表，以及 Unity Console 错误 |
| 宏无法保存运行 | 编译诊断、名称、128 行上限、命令注册、引号及循环嵌套 |
| 异步命令提前结束 | 使用 WaitFor(命令调用)，普通调用只启动任务 |
| 包资源修改未生效 | 运行时使用项目 Resources 副本，需维护已有副本 |

发布时同步版本常量、package.json、开发工程版本和文档。`v1.0.1` 是显示名称，`1.0.1` 是 UPM SemVer 写法。完整功能见 [CHANGELOG](../CHANGELOG.md)，依赖与许可见 [第三方声明](../Third%20Party%20Notices.md)。

本文截图由隔离后台 Editor 渲染实际 UI Toolkit 面板生成，采用终端样式和上述 Hello 示例。验证脚本与报告保留在工作区临时验证目录，不加入发布包。
