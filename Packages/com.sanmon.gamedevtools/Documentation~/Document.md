# Game Dev Tools 使用文档

Game Dev Tools 是基于 UI Toolkit 的 Unity 运行时开发工具，提供日志控制台、命令、参数预设、宏和浮标。本文说明工具使用、宿主接入和资源维护。

Unity 基线为 2022.3，开发工程使用 2022.3.62f3。

## 目录

- [安装与启动](#安装与启动)
- [窗口与开关键](#窗口与开关键)
- [控制台](#控制台)
- [调试命令](#调试命令)
- [宏](#宏)
- [界面](#界面)
- [浮标](#浮标)
- [注册命令与预设](#注册命令与预设)
- [宿主接口](#宿主接口)
- [资源维护](#资源维护)
- [本地数据](#本地数据)
- [故障排查](#故障排查)

## 安装与启动

### 安装包

在 `Window > Package Manager` 选择 `+ > Add package from git URL`，输入：

```text
https://github.com/Aralf-Z/UnityGameDevTools.git?path=/Packages/com.sanmon.gamedevtools#master
```

地址安装远程 `master`。固定版本时改为远程已有标签或提交 SHA，本地修改需先推送。

本地安装选择 `+ > Add package from disk`，打开包的 `package.json`。开发本仓库时用 Unity Hub 打开仓库根目录，包以 Embedded 形式编译。依赖由 UPM 处理，无需额外安装异步库。

### 启动工具

1. 将 `Active Input Handling` 设为 `Input Manager (Old)` 或 `Both`。
2. 在场景 GameObject 上添加 `Sanmon.GameDevTools.GameDevToolsController`。
3. 进入 Play Mode。
4. 按反引号键打开工具。

控制器启动时建立命令和宏服务，同一时间只保留一个实例。重复组件会被禁用并移除。自定义运行时 `.asmdef` 需引用 `GameDevTools.Runtime`，普通 `Assembly-CSharp` 可直接使用；Editor 程序集为 `GameDevTools.Editor`。

演示场景为 `Assets/Scenes/SurvivorDemo.unity`，演示游戏的 F1 等按键由宿主设置。

### 阅读帮助

点击区域帮助按钮打开对应说明。目录按「分组 → 主题 → 功能」排列，同一功能的操作集中说明。正文关键词可点击跳转，长内容自动分页，正文可选择复制。

帮助窗口可拖动，点击关闭按钮或窗口外部关闭。目录覆盖使用入门、控制台、调试命令、宏、界面和浮标。

## 窗口与开关键

### 窗口显示

开关键打开工具，标题栏最小化按钮显示浮标，关闭按钮隐藏主窗口和浮标。显示切换保留本次运行的页签、位置、尺寸和编辑内容。

### 窗口布局

拖动标题栏移动窗口，双击按当前尺寸居中，标题栏按钮不触发居中。窗口可移出视口，外侧页签和详情随窗口移动。

拖动右下角缩放，松手提交。初始宽高为视口的 2/3，范围为对应视口尺寸的 25%～100%。外侧页签和详情不计入主窗口尺寸。

### 开关键

在选项页配置一个可选修饰键和一个基础键，修改即时生效并保存。

| 键位 | 规则 |
| --- | --- |
| 修饰键 | 无、Ctrl、Alt 或 Shift；左右等效，额外修饰键阻止触发 |
| 基础键 | F1–F15、A–Z、顶部数字和标点键；不支持空格、方向键、Esc 或小键盘 |
| 符号 | 按物理键组合选择，例如 `Shift + 1` |

主窗口打开时再次按键默认关闭工具。启用「打开时按开关键最小化」后，改为显示浮标。

Inspector 的「开关键启用」默认开启，保存为 `settings.shortcutEnabled`，控制器在 `Awake()` 读取。修改后在控制器下次启动时生效，游戏内选项页不提供此开关。运行时控制见[宿主接口](#宿主接口)。

## 控制台

![控制台与堆栈](Images/console-terminal.png)

### 命令输入

在底部输入框填写命令。Enter 补全候选或执行输入，上下方向键浏览候选或输入历史。历史管理见[历史列表](#历史列表)。

### 日志筛选

| 类型 | 来源 |
| --- | --- |
| Dev | 命令回显、执行结果、工具 `Print`、工具异常和宏状态 |
| Log | Unity 普通日志，包括命令内部的 `Debug.Log` |
| Warning | Unity 警告 |
| Error | Unity Error、Exception 和 Assert |

筛选可任意组合，全部取消时不显示日志。筛选和折叠只改变控制台显示，不删除缓存，也不影响日志预览。

### 日志显示

工具栏分别控制类型图标和接收时间，底部滑块调整日志和堆栈字号。显示开关即时作用于缓存及新日志，与选项页共用配置；离开设置页或关闭工具时保存。

折叠只合并原始顺序中连续、正文和堆栈相同的记录，时间和类型不参与判断。合并项显示次数和最近一条符合筛选条件的时间；关闭折叠恢复逐条显示。

### 日志缓存

工具初始化后持续采集，关闭或最小化窗口不会停止。控制台先显示最近最多 100 条，向上滚动接近顶部时加载更早记录。固定预载范围不是缓存上限。

阅读历史时收到新日志会显示提示，点击新日志按钮恢复跟随。接收计数包含自上次清空以来的原始记录，不受筛选和折叠影响。清空输出删除缓存、计数和选中状态，无法在工具中恢复。

### 堆栈详情

点击日志更新详情，用日志区右边界箭头展开侧栏。窄窗口中，侧栏覆盖日志区。单击条目只高亮，不跳转代码；切换日志清除高亮并回到顶部。

选中文字复制选区，或用复制堆栈按钮复制完整原始堆栈，不含元数据和占位提示。没有实际堆栈时禁用复制。用户输入回显显示输入说明，其他 Dev 输出保留实际堆栈。

### 命令服务设置

查询缓存容量、查询上限、失败命令记录和异常堆栈设置在下一次 Play 时生效。

## 调试命令

![作弊器与参数预设](Images/cheat-terminal.png)

### 命令列表

分类与搜索共同筛选，匹配名称、别名、标签和描述，忽略大小写。悬停查看详情，选择后显示参数表单或预设。顶部固定宏入口不能取消置顶或拖动。

右键可置顶、取消置顶或复制参数名称模板，模板优先使用别名。新置顶项追加到末尾，拖动手柄调整区内顺序，松手保存；未置顶项按名称排序。

### 参数表单

选择命令后，按声明顺序填参数，再点击执行。名称、类型和默认值来自命令定义。参数使用控制台语法，含空格的字符串使用双引号。

### 参数预设

预设由开发者提供，不支持置顶。搜索匹配当前命令的预设名称、参数和标签，不检索描述。悬停查看详情，大小滑块调整按钮尺寸。

单击预设立即提交完整命令，右键复制得到相同命令。

### 历史列表

| 历史类型 | 记录方式 | 回填结果 |
| --- | --- | --- |
| 命令输入 | 控制台已提交命令 | 只填写输入框，不执行 |
| 搜索 | 命令、预设和宏列表共用；Enter 或离开搜索框时记录 | 只筛选当前列表 |

搜索历史忽略空词，重复词忽略大小写并移到最前。点击历史按钮打开列表，选择记录回填，悬停删除单条，底部清空当前类型。删除和清空立即保存，不执行命令，也不关闭列表。两类历史相互独立。

再次点击入口、按 Esc 或点击外部关闭列表。选项页不提供历史管理或容量控件。

### 日志预览

作弊器底部显示最近 0～3 行日志，0 表示隐藏。修改与选项页同步并自动保存，浮标条数单独设置。

## 宏

![宏库、编辑器与语法面板](Images/macro-terminal.png)

### 宏库

内置宏由开发者通过 `[Macro]` 提供，只读，可复制为自定义草稿。自定义宏可新建、编辑、保存和删除。

星号表示未保存修改，恢复最近保存的名称、描述和正文后消失。切换宏保留会话草稿，包括错误草稿；退出运行后未保存内容丢失。

### 宏编辑

编辑名称、描述和正文。正文最多 128 行，包含空行和注释。超限或正文错误时保留草稿，但禁止保存和运行。

校验检查语法、命令名称、参数数量和可静态判断的类型错误，不执行业务命令。点击诊断区定位首个错误。正文合法且名称可用时可保存，作弊器列表同步更新；重名只阻止保存，不阻止运行合法正文。

### 宏执行

同时只能执行一个宏，使用启动时正文快照。切页、最小化或关闭窗口不会停止宏。

停止取消当前等待和后续步骤，不强制终止已启动的业务异步方法，业务方法需自行提供取消机制。失败报告给出宏名称、原始行号和原因。

### 宏语法

| 写法 | 行为与限制 |
| --- | --- |
| `命令(参数)` | 每行一个注册调用，参数按声明顺序填写，尾部可选参数可省略 |
| 字符串 | 引号包围并支持转义，字符串内的 `//` 不开始注释 |
| `// 注释` | 可独占一行或跟在语句后；允许空行 |
| `Repeat(次数)` / `EndRepeat()` | 成对使用，次数为 1～128 的整数字面量，允许多个独立循环，不能嵌套 |
| `WaitFor()` | 等待下一帧 |
| `WaitFor(0.2)` | 等待 0.2 秒，秒数为有限非负数值字面量，不受 `timeScale` 影响 |
| `WaitFor(命令调用)` | 调用一次，等待 `Task`、`Task<T>` 或 `IEnumerator` 完成；同步返回即完成，`async void` 不可等待 |

普通调用不等待异步结果，没有等待语句时不自动分帧。自定义宏不能调用其他宏、声明变量或直接读写 `@属性`；属性操作需封装为命令。

注册后文示例后，可运行：

```text
Repeat(3)
Hello("Hello, Game Dev Tools!")
WaitFor(0.2)
EndRepeat()

WaitFor(LoadPreviewAsync())
```

右侧语法面板提供示例，不改动正文。等待和循环各有一组可保存颜色，`Repeat` 与 `EndRepeat` 共用颜色；行尾注释继承语句颜色，独立注释使用正文颜色，错误红色固定且优先。宏库和语法栏宽度固定，窄窗口可横向滚动查看。

### 宏列表与快捷宏

列表展示内置宏和已保存自定义宏，搜索匹配名称、描述和完整正文，忽略大小写。大小滑块调整按钮尺寸，单击运行，右键复制或置顶。置顶顺序可拖动保存，改名保留置顶；宏与命令分别排序，未置顶宏按名称排序。

右键选择「快捷1」或「快捷2」，在浮标上方显示宏名按钮。悬停已占用槽位查看覆盖目标。改名保留绑定，删除宏清空绑定；在选项页或浮标设置清空槽位不会删除宏，空槽按钮禁用。

## 界面

![界面与工具设置](Images/options-terminal.png)

### 界面资源

`Style.asset` 配置可选样式、字体和语言。有效的已保存选择优先恢复，切换先准备再提交，保留窗口、输入、草稿和滚动状态。

| 资源 | 模板内容 | 不可用时的行为 |
| --- | --- | --- |
| 样式 | 终端、赛博朋克、赛璐璐 | 按配置顺序回退，全部失败保留当前界面 |
| 字体 | Maple Mono NF CN Medium | 尝试配置和宿主注册字体，无可用项时使用 UI Toolkit 默认字体 |
| 语言 | 简体中文、英文 | 按配置顺序回退，全部失败保留当前语言；缺词使用默认语言 |

Inspector 的「简中 / English」单独切换 Inspector 语言，保存在编辑器偏好中，不改变游戏内语言。

### 透明度

整体透明度覆盖窗口、浮标、弹层和菜单。刻度为 0～1，实际最低值为 0.2，默认为 1，普通文字最低保留 0.6 可见度。浮标日志独立设置。

拖动即时预览，停止修改后自动保存，关闭工具也会提交待保存修改。

### 滚动与分页

滚轮灵敏度滑条范围为 0～5，可设置值为 0.10～5.00，低于 0.10 的值不可设置。默认值为 1.00，支持连续调节，速度倍率为灵敏度的平方：1.00 为原速，2.00 为 4 倍，5.00 为 25 倍。共用于可滚动面板，不改变翻页、滚动条、键盘或触摸操作。

帮助、预设、宏列表和更多标签共用分页栏。十页操作先停在首页或尾页，再次越界才循环。输入页码后点击跳转按钮，预设和宏列表也支持 Enter。越界页码约束到有效范围，默认目标为下一页，尾页默认为首页。

## 浮标

![浮标、快捷宏与帧率](Images/floating-terminal.png)

### 浮标操作

最小化后显示浮标。拖动移动，靠近边缘松手停靠，浮标始终限制在视口内。单击或按已启用的开关键还原主窗口，右键打开设置。

### 浮标日志

可显示最新 1～10 条，与选项页同步并自动保存。背景和文字透明度分别设置，0% 为完全透明，100% 为完全显示，不受整体透明度叠乘。背景颜色跟随样式。

### 帧率监控

| 指标 | 计算方式 | 默认状态 |
| --- | --- | --- |
| 实时 FPS | 最近一帧间隔换算 | 开启 |
| 平均 FPS | 最近 10 秒有效帧间隔的平均值换算 | 开启 |
| 1% Low | 最慢 1% 帧的平均耗时换算为 FPS | 开启 |
| 帧耗时曲线 | 最近 10 秒有效帧间隔，单位为毫秒 | 关闭 |

失焦停止采样，重新聚焦开始新一段。还原主窗口或关闭全部指标清空本段数据。截图数值用于展示，不代表性能基准。

## 注册命令与预设

将示例放入使用方的运行时程序集：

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

    [Command(name: "Hello", desc: "输出消息", tag: "示例")]
    [MethodAlias("问候", "消息")]
    [Macro("打招呼", "\"Hello, Game Dev Tools!\"", "输出固定消息")]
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
            new ParamDefine("\"v1.0.2\"", "版本消息", "输出一条版本消息", "基础")
        };
    }

    [Command(name: "LoadPreviewAsync", desc: "演示异步等待", tag: "示例")]
    public static async Task LoadPreviewAsync()
    {
        await Task.Delay(100);
        Debug.Log("Preview ready");
    }
}
```

### 注册命令

`[Command]` 标记静态方法，`name` 为输入名称，`desc` 为说明，`tag` 为分类。返回对象支持成员访问、方法调用和索引。

初始化扫描工具包及已加载、直接引用 `GameDevTools.Runtime` 的程序集。新增注册后，调用 `Restart()` 或重新进入 Play Mode。

### 公开属性

`[CommandProperty]` 公开静态字段或属性，可读写能力受成员自身限制。

```text
Hello("Hello, Game Dev Tools!")
@ToolExampleHealth
@ToolExampleHealth = 80
```

### 解析业务类型

用 `[CommandValueParser(typeof(目标类型))]` 标记静态转换方法，签名为 `bool Parse(string input, out object data)`。

### 面板扩展

| 特性或类型 | 用途与限制 |
| --- | --- |
| `[MethodAlias]` | 提供命令和参数别名 |
| `[CheatIgnore]` | 隐藏作弊器入口，不影响控制台调用 |
| `[ParamDefine]` | 指向返回 `List<ParamDefine>` 的公开静态方法 |
| `ParamDefine.param` | 原始参数文本，字符串需保留引号 |
| `ParamDefine` | 提供名称、描述、标签及可选 `iconAsset` 或 Sprite 加载回调 |
| `[Macro]` | 使用原始参数声明内置宏，可声明多次 |

无参方法声明 `[Macro]` 后，原命令不在作弊器重复显示。有参方法保留原入口，即使参数均有默认值；显式声明 `[CheatIgnore]` 时除外。内置宏使用原命令解析器，自定义宏使用宏语法。

命令注册命名空间为 `RedSaw.CommandLineInterface`，面板扩展为 `Sanmon.GameDevTools.Extension`。

## 宿主接口

控制器完成 `Awake()` 后，通过 `GameDevToolsController.Instance` 获取实例。

| 接口 | 作用 |
| --- | --- |
| `Open()` | 打开窗口，首次调用创建 UI |
| `Close()` | 隐藏窗口并提交待保存设置，保留服务 |
| `IsOpen` | 查询打开状态 |
| `IsViewCreated` | 查询 UI 是否创建 |
| `SetShortcutEnabled(bool)` | 即时切换本次运行的开关键状态，不改写启动配置 |
| `ShortcutEnabled` | 查询当前开关键状态 |
| `Print(string, LogType)` | 输出 Dev 日志，`LogType` 控制颜色，不创建 UI |
| `ClearOutput()` | 清空共享日志缓存和当前视图 |
| `RegisterFont(string, Font)` | 注册宿主持有的字体，名称用于恢复选择 |
| `Restart()` | 重建命令与宏服务，保留日志、开关键状态并恢复窗口显示状态 |
| `Shutdown()` | 释放窗口、命令和宏服务，日志采集继续 |
| `ShutdownLogSystem()` | 停止日志采集并释放缓存 |
| `Console` | 获取命令服务，服务重建后需重新获取引用 |
| `Macros` | 获取宏服务，服务重建后需重新获取引用 |

```csharp
var controller = GameDevToolsController.Instance;
controller.SetShortcutEnabled(false);
controller.Open();
controller.SetShortcutEnabled(true);
```

禁用开关键不会关闭当前窗口，命令和宏服务继续。

工具窗口、帮助和浮标不会主动禁用游戏输入。宿主可根据 `IsOpen` 协调输入。

## 资源维护

### 自动初始化

运行时读取 `Assets/Resources/Sanmon/GameDevTools/`，包内 `DefaultResources/` 为初始化模板，不进入 Player。

| 情况 | 行为 |
| --- | --- |
| 缺少 `Style.asset` | 复制模板并重映射副本 GUID |
| 已有 `Style.asset` | 只补齐 `Icon/Shared` 和 `UIStyle/Shared` 中缺失文件 |
| 样式或语言列表为空 | 警告，不自动追加条目 |

初始化不覆盖已有内容，也不检查或补齐字体、语言文件。Markdown 只保留在包内，字体许可随字体复制。

### 重新导入资源

此操作会覆盖模板中的对应资源和导入设置，应先备份自定义内容。

在 Inspector 点击「重新导入资源」，覆盖范围包括 `Style.asset`、语言包、字体、图标和 UI 模板。已有 GUID 保留，内部引用映射到项目副本。模板外的额外文件保留，`Style.asset` 列表恢复模板配置。

### 配置资源列表

`Style.asset` 的路径相对于工具资源根目录，不带扩展名。

| 列表 | 配置规范 |
| --- | --- |
| `uiStyles` | [模板与样式](../DefaultResources/README.md#模板与样式) |
| `fonts` | [字体与测量](../DefaultResources/README.md#字体与测量)；外部字体稍后注册时可恢复已保存选择 |
| `languages` | [本地化规范](../DefaultResources/README.md#本地化规范) |

### 维护帮助目录

`HelpContents.Navigation.cs` 定义分组与主题顺序，`HelpContents.cs` 定义主题标识和操作项数量。文案使用 `help.主题.feature序号.title` 和 `.body` 配对。新增功能说明时同步数量和两种语言。

帮助文案位于 `help.json`，语法参考位于 `macro.json`。同一功能的操作集中在一项，其他功能通过 `[关键词](help:Topic.序号)` 引用。目标使用稳定主题标识和从 1 开始的条目序号，中英文保持相同目标。正文不直接书写富文本标签。键和占位符规则见[本地化规范](../DefaultResources/README.md#本地化规范)。

### 同步资源副本

开发本仓库时，`DefaultResources/` 与工程 Resources 副本同步维护。保留各自 `.meta` GUID，导入设置一致，内部引用按副本 GUID 映射。

UXML、USS、纹理、字体和图文混排规则见 [UI 资源维护规范](../DefaultResources/README.md)。样式共用布局模板，UI 按游戏渲染区域的 1920×1080 基准缩放，不读取显示器 DPI。

## 本地数据

本地文件位于：

```text
Application.persistentDataPath/development_data.json
```

| 数据 | 跨运行保存 |
| --- | --- |
| 设置、已保存宏、置顶、快捷绑定、两类历史 | 是 |
| 日志、未保存草稿、窗口位置和尺寸 | 否 |

Inspector 显示实际路径并提供打开入口。文件使用 Newtonsoft Json 序列化，属于使用方数据，不在包目录内。

重置前退出 Play Mode，先备份文件，再移走原文件。

## 故障排查

| 现象 | 首先检查 |
| --- | --- |
| 按键无法打开 | Play Mode、控制器、Input Manager 或 Both、保存的按键及 `ShortcutEnabled`；启动配置见[开关键设置](#开关键) |
| 命令未出现 | 静态方法、注册特性和 asmdef 引用；注册时机见[注册命令](#注册命令) |
| 界面缺失 | 项目 Resources、`Style.asset` 路径和列表、Unity Console 错误 |
| 宏不能保存 | 正文诊断和名称冲突，见[保存宏](#宏编辑) |
| 宏不能运行 | 正文诊断和当前运行状态，见[校验宏](#宏编辑) |
| 异步调用未等待 | 是否使用 `WaitFor(命令调用)`，返回类型是否可等待 |
| 模板修改未生效 | 项目副本是否同步，见[重新导入资源](#重新导入资源) |

版本记录见 [CHANGELOG](../CHANGELOG.md)，依赖和许可见[第三方声明](../Third%20Party%20Notices.md)。

发布时同步版本常量、`package.json`、开发工程版本和文档。显示版本 `v1.0.2` 对应 UPM 版本 `1.0.2`。
