# GameDevTools UI 资源规范

本文用于维护 GameDevTools 的 UI Toolkit 模板、控件、文案和素材。调整公共结构与交互时查阅模板、控件和文本规范。更换主题、语言、字体或图片时，从各自的资源入口开始。

## 目录结构

```text
DefaultResources/
├─ README.md                         UI 资源规范
├─ Style.asset                       风格、字体、语言目录
├─ Font/                             字体和 Notices/ 许可文件
├─ Icon/
│  ├─ Shared/                       公共语义图标与回退素材
│  ├─ Terminal/                     终端风格图标
│  ├─ Cyberpunk/                    赛博朋克风格图标
│  └─ CelShaded/                    赛璐璐风格图标
├─ Localization/
│  ├─ zh/                           ui.json、macro.json、help.json
│  └─ en/                           ui.json、macro.json、help.json
└─ UIStyle/
   ├─ Shared/                       UXML、公共 USS、TSS、PanelSettings
   ├─ Terminal/                     主题 USS、纹理配置与图片
   ├─ Cyberpunk/
   └─ CelShaded/
```

- `DefaultResources` 随包分发。运行时由 `ResourceLoader` 从项目副本 `Assets/Resources/Sanmon/GameDevTools/` 加载。场景和 Player 使用项目副本中的引用。Markdown 及其 `.meta` 留在包内，字体许可随资源复制。
- 项目缺少 `Style.asset` 时，编辑器导入默认资源。已有 `Style.asset` 时，`StyleInitializer` 只补齐 `Icon/Shared` 与 `UIStyle/Shared` 中缺失的文件。风格或语言列表为空时会发出警告，条目由维护者登记。
- Inspector 的「重新导入资源」会覆盖同路径内容和导入设置，包括 `Style.asset` 中的列表。导入保留项目已有 GUID 和模板之外的文件。保留自定义内容时，按需合并包内模板与项目副本。移动或原位替换已有资产时保留各自的 `.meta`，由导入器重映射模板引用。旧模板命名由 `ResourceNames` 原位迁移。

## 模板与样式

| 入口 | 职责 |
| --- | --- |
| `GameDevTool.uxml` | 主窗口、页签、标题栏、页脚、浮标与浮层宿主 |
| `GameDevToolConsole.uxml`、`GameDevToolCheat.uxml` | 控制台日志、命令输入与补全，以及作弊器的命令、预设和宏网格 |
| `GameDevToolMacro.uxml`、`GameDevToolOptions.uxml` | 宏库、代码编辑与语法帮助，以及风格、语言和各功能设置 |
| `Command*.uxml`、`MacroButton.uxml`、`MacroGrid.uxml`、`PresetButton.uxml`、`ListItem.uxml` | 命令行、分类、详情、参数、宏和预设卡片、可复用列表项 |
| `HelpWindow.uxml`、`SearchHistoryPopup.uxml`、`Floating*.uxml`、`MacroShortcutHint.uxml`、`PinnedDragPreview.uxml` | 帮助、下拉与历史列表、浮标日志与设置、快捷槽提示和置顶拖动预览 |
| `GameDevToolTheme.tss`、`GameDevToolPanel.asset` | UI Toolkit 基础主题与工具面板设置 |
| [GameDevToolLayout.uss](UIStyle/Shared/GameDevToolLayout.uss)、[Controls.uss](UIStyle/Shared/Controls.uss) | 公共布局与滚动，控件几何、状态和原生控件约束 |
| [Textures.uss](UIStyle/Shared/Textures.uss)、[Opacity.uss](UIStyle/Shared/Opacity.uss) | 公共纹理槽位和透明度；通过公共布局表导入 |
| 各风格的 `GameDevToolUIStyles.uss`、`UITextures.uss` | 配色、圆角和可选装饰；主样式表导入同目录的纹理配置 |

- UXML 统一放在 `UIStyle/Shared/`，引用 `GameDevToolLayout.uss` 和 `Controls.uss`。运行时依次使用公共 TSS、布局 USS、当前风格 USS 和控件 USS。`Factory.NormalizeThemeSheets` 管理主题挂载，`Factory.InstantiateTemplate` 接入本地化和挂载生命周期。
- 主窗口 `#windowHeader`、帮助窗口 `#helpHeader` 和浮标设置 `#floatingSettingsHeader` 共用 `.header`、`.title`、`.window-heading` 与 `.window-controls`。主窗口和帮助窗口使用 `.window-header-pattern` 装饰，浮标设置标题栏不挂载纹样或装饰纹理节点。主题在同一套规则中配置标题栏底色、分隔线、标题字色和纹理。标题栏贴齐各自窗框内沿，帮助与浮标设置的正文内边距分别设在 `.help-columns` 和 `.floating-settings-form`。
- UXML `name` 使用 camelCase，`class` 使用 kebab-case。`dev` 对应 `Sanmon.GameDevTools.GameUI`。必需节点由 `View.Require` 查询，改名时同步 C#、USS 选择器和嵌套模板。用 `is-hidden` 切换可见性，复用列表项时重新绑定选中、置顶等状态。
- 新风格在 `Style.asset` 的 `uiStyles` 中登记 `name` 和相对资源根目录的 `path`，例如 `UIStyle/Cyberpunk`。`RequestUIStyle` 接收路径，实际生效值见 `Factory.ActiveUIStyle`。有效的保存值优先，其次按 `uiStyles` 的登记顺序加载可用风格。公共控件尺寸、命中区、布局、分页与交互逻辑由共享模板和代码维护。使用 Unity 2022.3 支持的 USS 属性。
- 工具面板以 1920 × 1080 为基准，使用 `ScaleWithScreenSize`、`Expand`，`scale` 为 1。整体缩放系数为 `min(渲染宽 / 1920, 渲染高 / 1080)`，取游戏实际渲染区域。USS 尺寸与纹理显示尺寸均为面板单位，PNG 规格用源图像素。24 × 24 的逻辑图标框在 1080p 约为 24 × 24 渲染像素，在 4K 约为 48 × 48。
- 透明度使用 `--dev-opacity-*` 表达表面、边框、图片和文字的透明度。普通文字沿用 0.6 下限，浮标日志另有背景与文字设置。原生菜单由 `Factory.PrepareMenu` 同步当前风格、字体、图标和透明度。
- 控制台筛选工具栏独占整行。`#consoleColumns` 仅包含日志框、堆栈侧栏和开合箭头，堆栈打开时上下边缘与日志框对齐；窄窗口的堆栈仅覆盖日志区域。命令输入下移至底行，缩短后在右侧留出字号滑条，两者均不随堆栈开合缩窄。底行不显示补全、执行和历史操作提示。

### 背景配色分组

| 分组 | 共用范围 |
| --- | --- |
| 窗体外层 | 主窗底板和分区之间露出的区域。标题栏和底栏的覆写方式见下文 |
| 内容面 | 设置卡片、详情面板、浮标设置、菜单、历史浮层以及常态按钮和下拉按钮 |
| 输入与槽位 | 文本输入、列表、滚动槽和控件凹槽 |
| 日志与编辑区 | 控制台、堆栈、宏编辑区和日志预览。日志与输入可共用底色，浅色主题也可为日志与代码设独立的深色底板 |
| 交互与强调 | 普通控件按悬停、选中或勾选、按下复用反馈色。主要操作、计数和禁用按各自语义配置 |

同一组在一个主题内复用底色变量，各主题自行选择色值。主题验收同时检查背景层次和文字可读性。

#### 底板、标题栏与底栏

| 部位 | 主题覆写入口 | 赛博朋克 | 赛璐璐 |
| --- | --- | --- | --- |
| 主窗底板 | 在当前主题的 `GameDevToolUIStyles.uss` 中调整窗口表面实际引用的变量。共享默认入口为 `--dev-background`，主题可在 `.theme-window-surface` 指定底色 | 窗体深底 `#0D0E17` | `--cel-frame` 暖灰 `#C7B9A2` |
| 内容底板 | 设置卡片、详情面板等复用内容面色。要单独改某个分区，就覆写它在主题中的选择器，例如 `.settings-section` | `--dev-surface` 深紫灰 `#1C141D` | `--cel-surface` 浅暖灰 `#DDD4C4` |
| 标题栏 | 由主题的 `.header` 设置底色，主窗口、帮助窗口和浮标设置共用这一条规则 | 透明填充，露出窗体深底 | `--cel-header-background` 金黄 `#F1C40F` |
| 浮标设置内底与浮标 | 分别由主题的 `.floating-settings` 和 `.floating-tool` 设置底色 | 浮标设置用内容面色，浮标单独设色 | 两处共用标题栏底色 `--cel-header-background` |
| 底栏 | 由主题的 `.footer` 设置底色，赛璐璐使用 `.footer.muted` | 透明填充，露出窗体深底 | `--cel-footer-background` 蓝色 `#4EA8DE` |

标题栏与底栏可以各自设色，也可以共用窗体底色。覆写单处底色时，把修改落在该部位使用的变量或选择器上。主题中新增背景规则时，沿用 `--dev-opacity-background`、`--dev-opacity-background-set` 与 `background-color` 的写法，使底色随面板透明度调整。

赛璐璐浮标的常态与停靠外框、内部分隔线和 DEV 文字共用标题栏墨色 `--cel-ink`。悬停时外框使用主题焦点色 `--cel-focus`。

## 控件规范

类别描述一个对象的操作方式，分组记录成员共用的外观属性。两个维度独立。例如主页签属于导航，命令 Tag 与预设 Tag 都属于筛选。这三种对象与命令列表行共用四态配色。调整组属性时保留各成员的类别、交互和专属尺寸。

下表用 `模板#name` 或 `模板 .class` 定位节点，模板名省略 `.uxml`，均相对于 `UIStyle/Shared/`。由代码创建的对象注明生成类。

### 控件分类

| 类别 | 具体对象 | 几何与行为 |
| --- | --- | --- |
| 动作 | `GameDevTool#helpWindow`、`#minimizeWindow`、`#closeWindow`，各分区 `.help-button`；`GameDevToolConsole#clearOutput`、`#copyConsoleLogStack`、`#consoleNewLogs`；`GameDevToolCheat#executeCommand`；宏新建、复制、保存、运行、停止及浮标快捷宏 | 普通按钮最小高 30，内边距上下 2、左右 8，边框 1。图标按钮为 32 × 30，图标框 24 × 24。禁用时沿用原生交互语义 |
| 开关与展开 | `GameDevToolConsole#consoleIconsToggle`、`#consoleTimestampsToggle`、`#consoleFilterDev` 等四种筛选、`#consoleCollapse`、`#toggleConsoleLogDetails`；控制台输入与命令、预设、宏搜索的历史入口 | 开关用勾选或选中反馈表达状态。日志折叠和详情开合用替换图标提示下一步动作。浮标设置 `#floatingSettingsButton` 使用紧凑图标入口 |
| 页签、筛选与选择 | `GameDevTool .side-tab`；`GameDevToolCheat#commandTags`、`#presetTags` 中的 Tag 和更多项（`TagFilterBar`、`TagOverflowPopup`）；`CommandButton#commandButton`、`GameDevToolCheat#showMacros`；宏库 `.macro-library-button`、语法 `.macro-keyword`、配色 `#macroColor0` 至 `#macroColor5`、帮助 `.help-tree-entry` | 页签、Tag 和列表选择各自保留选择规则。宏库、语法和帮助选择项分别由 `MacroPanel`、`MacroHelp`、`HelpNavigation` 创建。主页签为 96 × 34 |
| 下拉与行操作 | `GameDevToolOptions#uiStyle`、`#uiFont`、`#uiLanguage`、`#shortcutModifier`、`#shortcutKey`；`SearchHistoryPopup` 的 `.search-history-entry`、`.history-entry-delete`、`#clearPopupHistory`；`GameDevToolMacro .macro-library-delete`；原生右键菜单 | 下拉入口高 30，当前值、箭头随入口布局。历史行和自定义宏行预留独立删除区。历史主体只回填，删除只作用于该行。删除按钮在行悬停或按钮获焦时可见 |
| 输入 | `GameDevToolConsole#commandInput`；命令、预设和宏搜索框；`CommandParameter#parameterInput`；`GameDevToolMacro#macroName`、`#macroDescription`、`#macroBody`；设置页容量 `IntegerField`；`Pager` 的 `#pageJumpInput` | 单行输入最小高 30，边框 1，标签与输入区各自布局。代码编辑用 `#macroSourceScroll` 承担滚动，输入内边距 8，高亮、光标、选区与行号使用同一测量结果 |
| 复选框与折叠 | 选项页及浮标设置的日志、FPS 和帧耗时 `Toggle`；宏库分组 `Foldout`、帮助 `.help-tree-branch` | 带勾选标记的复选框最小行高 30，标记 22 × 22。折叠标题的文字与箭头同行，最小行高 30 |
| 数值滑条 | `GameDevToolOptions#panelOpacity`、`#wheelScrollSensitivity`；`#consoleFontSize`、`#presetButtonSize`、`#macroButtonSize`、日志行数、浮标透明度与曲线基准 | `.dev-horizontal-slider` 的交互区高 24、轨道高 4、滑块 16 × 16，中心对齐。整数和档位使用 `SnappingSliderInt` 吸附 |
| 列表、滚动与分页 | `GameDevToolConsole#outputList`、`#suggestionList`，`GameDevToolCheat#commandList`；预设、宏、设置、帮助和历史的滚动区；预设、宏、帮助和 Tag 溢出的 `Pager` | 保持有界视口，滚动内容的最小宽高可收缩至 0，横纵滚动条厚 16。命令虚拟行高 46，补全虚拟行高 24。分页按钮 32 × 30，与页码输入同行，单页禁用。帮助靠按钮提交跳页 |
| 卡片与内容图片 | `MacroButton#macroButton`，`PresetButton#presetButton`、`#presetIcon`、`#presetName`，`CommandDetails#hoverDetailIcon` | 宏与预设使用共享网格和容量计算。卡片允许名称换行，有图预设采用图上文下。置顶和紧凑宏卡片为图钉及工具区预留空间 |
| 手势与装饰 | `GameDevTool#windowHeader`、`#windowResizeHandle`、`#floatingTool`；命令与宏的置顶拖动手柄、`PinnedDragPreview`、`HelpWindow#helpBackdrop`；浮标曲线、徽章和窗口装饰 | 缩放握柄命中区 24 × 24，浮标命中区 76 × 56。实际手柄接收拖动，图钉标记、拖动预览、曲线和纹理子节点忽略指针。窗口缩放先预览，松手提交 |

### 控件分组

| 分组 | 成员 | 共享属性与例外 |
| --- | --- | --- |
| 纯图标按钮组 | 标题栏及分区帮助、最小化、关闭，控制台图标开关与日志操作，历史入口，分页按钮 | `.icon-button` 共享 32 × 30 外框、24 × 24 图标框和状态配色。常态底框透明。`#floatingSettingsButton` 只用 `.icon-control`，按 0.65 局部缩放，保留独立悬停效果 |
| 控制台工具栏按钮组 | `#consoleIconsToggle`、`#consoleTimestampsToggle`、`#consoleCollapse`、`#clearOutput`、`#consoleFilterDev`、`#consoleFilterLog`、`#consoleFilterWarning`、`#consoleFilterError` | 八个按钮归为同一外观组，统一使用 `.console-toolbar-button`。左右功能区共享外框尺寸、圆角、边框、间距及各状态配色，动作和开关保留各自语义。赛博朋克全部采用左侧显示开关的 4 px 圆角；终端与赛璐璐按各自风格统一为直角。圆角由主题的 `--console-toolbar-button-radius` 指定，选中与未选中仅改变状态反馈，不改变轮廓 |
| 四态配色组 | `.side-tab`、`.tag-filter-button`、`.command-button`，包括 Tag 更多选项及固定宏入口 | 共享常态、悬停、选中、按下的底色、边框与文字色。各成员保留自己的内边距、字号和业务动作 |
| 文本动作组 | 宏新建、复制、保存、运行、停止，历史清空及其他普通动作 | 共享普通按钮反馈。`.macro-action-button` 和 `.history-clear-button` 共用禁用处理。执行命令文字加粗。浮标清空快捷槽按钮为 12 号、高 20 |
| 选项与历史行组 | 普通下拉选项、输入历史、搜索历史的 `.search-history-entry`，以及独立删除按钮 | 共享行布局及悬停反馈，可删除历史行另留删除区。右键动作菜单按 `.context-action-menu` 保留外层边框，行最小高 32，宽度随译文测量 |
| 分页组 | `#presetPager`、`#macroPager`、`#helpPager`、`#tagOverflowPager` 中的翻页、跳转按钮、输入和读数 | 共用 `Pager` 的导航、状态和布局。`#pageInfo` 为 12 号，`#pageJumpInput` 为 16 号 |
| 数值滑条组 | 连续滑条、字号、卡片尺寸、行数、透明度和基准档位滑条 | 共享轨道与滑块几何以及 `--slider-*` 配色，离散滑条保留各自刻度与吸附逻辑 |
| 帮助导航组 | `.help-tree-branch` 与 `.help-tree-entry` | 折叠和选择共享导航行的悬停、聚焦反馈，选择条目另有选中字重 |
| 勾选组 | 选项与浮标中的普通复选框 | 共享勾选框几何和 `--toggle-*` 配色 |
| 滚动条组 | 各滚动容器的横向与纵向滚动条 | 共享轨道、滑块尺寸规则和 `--scrollbar-*` 配色 |
| 网格卡片组 | 宏卡片和预设卡片 | 共享网格规格及卡片排版，分别处理配图和置顶空间。纯文本名称按实际文本区宽高换行，单行居中、多行左对齐；先扣除边框、内边距和置顶工具区留白，超过剩余区域时才省略，不设固定字数上限。配图预设的名称保留单行，按实际宽度省略 |
| 浮标快捷组 | `GameDevTool#floatingMacroShortcut1`、`#floatingMacroShortcut2` | 宽高 76 × 30、12 号、间隔 4，空槽隐藏，长名称省略，有宏运行时禁用 |

四态优先级为按下、选中或勾选、悬停、常态。公共配色由风格 `GameDevToolUIStyles.uss` 中的 `--icon-button-hover-*`、`--icon-button-selected-*`、`--icon-button-pressed-*` 提供，菜单悬停另用 `--menu-hover-*`。同一主题的三种反馈底色应彼此区分。深色风格的反馈底色与窗口、表面、输入区的相对亮度对比度至少为 1.5:1。状态切换保持边框宽度、内边距、字形和命中区。键盘焦点沿用控件的焦点反馈，纯图标按钮仅获焦时保持透明底框。禁用覆盖可用态的悬停与按下反馈，保留勾选结果的可辨识度。输入框保留可读的占位、光标和文字选区，滑条和滚动条保留聚焦、拖动与禁用反馈。

## 文本规范

文本按用途分类，按共享字形、颜色或测量规则分组。例如帮助路径、参数说明和页码分别属于标题、说明和读数，同时可归入弱提示组。按钮名称、卡片文字、下拉当前值及箭头按所属控件维护。图钉、拖动图案和折叠箭头按图标职责处理。

### 文本分类

字号为逻辑单位。公共文本使用正体，字重、字号和对齐以表中角色及主题例外为准。正文默认从左上开始排版。

| 类别 | 具体对象 | 字号与排版 |
| --- | --- | --- |
| 窗口与区块标题 | `GameDevTool#windowTitle`、`HelpWindow#helpHeader .title`、`FloatingSettings#floatingSettingsHeader .title`，选项页五个 `.settings-section-title`，控制台堆栈、宏库、宏语法、浮标设置和悬停详情标题 | 窗口标题默认 18 加粗，紧凑主窗口 13，赛璐璐常规标题为 22。三处标题共用主题字色和字重。选项区块标题 18 加粗，其余区块标题 15 加粗。普通标题单行，`#macroHelpTitle` 允许换行 |
| 当前内容标题 | `GameDevToolCheat#commandDescription`、`CommandDetails#hoverDetailName`、`HelpWindow#helpAreaTitle`、`#helpFeatureTitle` | 当前命令 16 单行省略，详情名称 15 加粗并按可用高度换行或省略。帮助路径 13 单行省略，功能标题 18 可换行，赛璐璐功能标题加粗 |
| 字段标签 | 风格、字体、语言、开关键、快捷设置标签，宏名称和描述、动态参数、容量、复选框与滑条标签 | 公共字号 15。设置行标签单行省略，作弊器预览日志行数标签用 12 |
| 正文和候选 | `HelpWindow#helpBody`、`CommandDetails#hoverDetailBody`、`GameDevToolMacro#macroHelpDescription`、补全列表中的 `ListItem#itemText` | 正文 15，实测换行，帮助正文可选可复制。补全候选单行实测省略，选择时保持文字可读 |
| 说明与占位 | 参数说明、宏网格说明；搜索框的 `.search-placeholder`（`SearchField`） | 普通说明 13。命令、预设搜索占位 12，宏搜索占位 15，均为单行 |
| 状态、空态与诊断 | `#cheatStatus`、`#macroGridStatus`、`#macroEditorStatus`、`.help-pagination-status`；`#presetEmpty`、`.search-history-empty`、`#macroDiagnostics` 与宏初始化错误 | 辅助状态通常可换行，宏编辑状态右对齐。帮助分页进度在分页区居中。历史空态单行实测省略，诊断保留换行与警告、错误语义色 |
| 计数与读数 | `#consoleTitle`、`#commandCount`、`#pageInfo`、`#consoleLogMetadata`、`.console-log-count`；FPS/AVG/LOW、对应三项数值和 `#floatingFrameTimeScale` | 日志和命令计数 15 加粗。页码 12 居中，日志元数据 12 可换行。监控标签与数值 12，标签左对齐、数值右对齐，曲线刻度 10 |
| 代码 | 宏编辑器 `#macroHighlight`（`MacroHighlight`）、`#macroLineNumbers` 和示例 `#macroHelpExample` | 公共字号 15。编辑正文保留空格与显式换行，行号右对齐并逐行对应，示例允许自动换行。语法高亮以颜色区分 |
| 日志与预览 | 日志列表中的 `ListItem#itemText`、`.console-stack-text`；`#cheatLatestLog0` 至 `#cheatLatestLog2`、`FloatingLog#floatingLogText` | 日志与堆栈正文实测换行，默认 15，可调 12–18。浮标与作弊器日志预览固定 12，单行省略 |
| 页脚、标识与临时提示 | `GameDevTool#shortcutHint`、`#version`、浮标 `.floating-icon`，`MacroShortcutHint#macroShortcutHintText`、`PinnedDragPreview#pinnedDragPreviewName` | 页脚 13，紧凑时 11，快捷键在左、版本在右。DEV 标识 14 加粗居中，终端风格为 13。快捷覆盖提示 15 可换行，拖动预览名称单行省略 |

### 文本分组

| 分组 | 成员 | 共享属性 |
| --- | --- | --- |
| 窗口标题组 | 主窗口、帮助窗口与浮标设置标题 | 共用 `.title` 的主题字色、字重和字号，紧凑主窗口按公共规则缩小 |
| 区块标题强调组 | 设置、宏库、悬停详情、命令与日志计数 | 共用标题层级和强调字重，各保留字号和可换行规则 |
| 弱提示组 | 帮助路径、参数说明、选项页界面分区说明、历史空态、分页读数、页脚 | 使用弱化色，字号与单行或多行规则随对象 |
| 正文排版组 | 帮助正文、悬停详情正文、宏语法说明和快捷槽覆盖提示 | 共享当前字体与有界区域的实测换行。可选正文保留文本选区 |
| 日志组 | 控制台日志、堆栈、日志元数据和两处日志预览 | 共享日志语义色和文本可读性规则。字号调节只作用于控制台日志和堆栈正文 |
| 代码组 | 编辑正文、高亮、行号和语法示例 | 共用代码字形。正文、高亮、光标和行号对齐到同一测量结果 |
| 紧凑单行组 | 补全候选、当前命令标题、日志预览、拖动预览名称 | 按实测宽度省略，保留原始数据供复制、提示或详情使用 |

### 字体与测量

在 `Style.asset` 的 `fonts` 中登记显示名及不带扩展名的资源键，例如 `Font/MapleMono-NF-CN-Medium`。优先使用有效的已保存选项，其次用首个可用目录字体，再回退到 UI Toolkit 默认字体。宿主可用 `GameDevToolsController.RegisterFont(name, font)` 登记外部字体，配置键以 `external:` 开头。替换随包字体时同步维护 `Font/Notices/` 中的许可。

`Factory` 向窗口、菜单和浮层应用当前字体。普通文本和图文混排的换行与末尾省略由 UI Toolkit/TextCore 原生完成，控件始终保留完整文本，不将截断后的字符串写回原文。原生末尾省略使用 U+2026 `…`，字体或其后备字体需包含该字形。`TextDisplay` 只维护原生省略样式及卡片单行居中、多行左对齐；`FontMetrics` 用于帮助分页等仍需测量的布局失效。正文保留原始字形，以语义颜色和状态文案表达警告、错误、运行与空态。

## 本地化规范

- 在 `Style.asset` 的 `languages` 中按顺序登记 `code`、`name`、`path`。每个语言目录包含 `ui.json`、`macro.json` 和 `help.json`，使用 `entries` 数组。同一语言中，键在三个模块内唯一。首个可加载语言包是缺词回退，两处均缺词时使用调用方提供的回退文案或键本身。
- 固定 UXML 文案使用 `@loc:键`，例如 `text="@loc:ui.Window.windowTitle.text"`。常规文案在代码中调用 `Localization.Get`，有变量的文案调用 `Localization.Format`，例如 `Localization.Format("macro.shortcut.slot", ("slot", slot + 1))`。各语言保持相同的命名占位符，译文自行安排参数位置。
- `{ui.floating}` 等词条引用展开一层。`{Config_*}` 使用代码登记的配置值。`help.json` 用 `\n\n` 分段，帮助正文使用纯文本和内部关键词链接，工具开关键 `{ToolKey}` 在分页前替换为当前设置。
- 帮助关键词使用 `[文字](help:Topic.序号)` 跳转，例如 `[开关键](help:ToolSettings.1)`。目标为稳定主题标识和从 1 开始的条目序号，中英文保持相同目标。正文先去除链接标记再分页，显示与复制不包含标记。
- 工具界面与帮助文案可以翻译。命令、日志、堆栈、宏正文、参数值和用户输入保留原文。切换语言后由 `LocalizedBindings` 和各业务控制器刷新文案，显示层重新测量。原生 tooltip 使用纯文本。

例如 `Localization/zh/ui.json` 中的快捷槽词条。英文保留同一个 `{slot}` 参数，对应文案为 `{icon.shortcut}  Shortcut {slot}`。

```json
{
  "entries": [
    { "key": "icon.shortcut", "value": "shortcut" },
    { "key": "macro.shortcut.slot", "value": "{icon.shortcut}  快捷{slot}" }
  ]
}
```

## 图文混排规则

`icon.*` 的值是区分大小写的文件键，只使用英文字母、数字、下划线和连字符。语言包文案用 `{icon.键名}` 引用语义图标。以终端主题的 `pin` 为例，按 `Icon/Terminal/pin.png`、`Icon/Shared/pin.png` 的顺序查找，两处都缺失时显示 `pin` 文本。

| 模式 | 用途 | 逻辑尺寸 |
| --- | --- | --- |
| Inline | 正文、标题、折叠标题和文案中的图标 | 随字号使用 1 em 方框 |
| Control | 纯图标按钮、纯图标 Toggle 和显式独立图标角色 | 24 × 24 图标框，按钮外框由控件规范确定 |
| Auto | 动态文案 | 单图标 Button、Toggle 或已有独立图标角色采用 Control，其余采用 Inline |

- 动态混排使用 `MixedText.SetText`，折叠标题使用 `MixedText.SetFoldoutText`。显示层将 `<icon=键名>` 转为原生 `<sprite name="键名">`，不拆分 Image/Label 子节点，不手工截断富文本。`MixedText.GetText` 返回完整业务文案，业务原值由数据层保存。普通文字中的泛型等标记保持字面量。帮助分页与显示共用原生图文测量。
- `NativeSpriteAssetImporter` 在 Editor 中按已登记风格合并 Shared 和主题 PNG，主题同名图标覆盖 Shared，在项目副本 `Icon/<主题>/` 生成 `NativeIcons.png`、`NativeIcons.mat` 和 TextCore `NativeIcons.asset`。源 PNG 及其导入设置不变；重新生成保留输出 GUID。域重载时补齐缺失资源，源图标或风格目录变更后重建，构建前确保资源有效。运行时不拼图，不通过反射修改 TextCore；窗口克隆独立 `PanelTextSettings` 并引用主题 SpriteAsset。
- 搜索与输入历史使用 `icon.searchHistory`，日志使用 `icon.log`，置顶拖动手柄使用 `icon.dragHandle`，浮标设置入口使用 `icon.moreVertical`。置顶、取消置顶、复制和宏快捷槽的菜单译文中，图标之后保留两个半角空格。
- 使用 64 × 64 透明 PNG，导入为 Sprite (2D and UI) / Single，使用 Bilinear 和 Clamp，关闭 Mipmap 和压缩。显示时保持图标原色、比例和透明留白。

## UI 和控件素材替换

先按用途选择素材入口。项目定制写入项目资源副本，更新分发默认值时维护包内对应文件。

| 用途 | 替换入口 |
| --- | --- |
| 按钮、菜单、标签和正文中的语义图标 | 按图文混排规格替换 `Icon/<风格>/同名.png`，公共回退图放在 `Icon/Shared/` |
| 预设配图与悬停详情图 | 用 `ParamDefine.iconAsset` 引用项目 `Resources` 中的 Sprite，路径省略扩展名。也可为预设提供 `iconLoader`。`PresetButton#presetIcon` 和 `CommandDetails#hoverDetailIcon` 等比显示，无图时收起图片槽位 |
| 窗口、弹层、标题栏、浮标和缩放握柄 | 图片放在 `UIStyle/<风格>/`，在对应 `UITextures.uss` 中设置规范字段 |

三个默认风格共用以下六种素材。图片为带 Alpha 的 8 位 RGBA PNG，保留透明边距和安全区，可延展区域避免绘制文字与固定比例细节。把规范文件名填入对应字段，例如 `--texture-window-frame-image: url("WindowFrame.png");`。`none` 明确关闭素材。缩放图未配置时使用 `Shared/WindowResize.png`，关闭图片后仍可拖动握柄。浮标图缺失时恢复公共矢量标识。

| 规范文件名 | 源图规格（像素） | 逻辑显示与适配 | `--texture-` 字段 |
| --- | --- | --- | --- |
| `SurfaceTexture.png` | 正方形，边长 64–512，四边可无缝衔接 | 以 128 × 128 为默认单块尺寸，在窗口或公共弹层内平铺 | `surface-image`、`surface-width`、`surface-height`、`surface-tint` |
| `WindowFrame.png` | 正方形，边长 64–2048 且可被 4 整除，四边预留 25% 切片区 | 九宫格随窗口或弹层伸展。边框默认厚 12、偏移 0，四角和边条使用同一切片算法 | `window-frame-image`、`window-frame-border-size`、`window-frame-offset`、`dialog-frame-border-size`、`dialog-frame-offset`、`frame-tint` |
| `HeaderPattern.png` | 宽高各 64–2048，横向首尾可衔接 | 默认按 256 × 64 横向平铺，两端各渐隐 32。赛博朋克风格当前为 256 × 48、渐隐 48 | `header-pattern-image`、`header-tile-width`、`header-tile-height`、`header-fade`、`header-tint` |
| `HeaderDecoration.png` | 宽 256–2048、高 64–512，四周至少 8 透明像素 | 保持比例、居中完整显示，占用现有标题槽位，优先于平铺纹样 | `header-decoration-image`、`header-tint` |
| `FloatingBadge.png` | 透明方图，边长 64–2048，轮廓留在画布内 | 56 × 56 显示区，等比完整显示。浮标命中区为 76 × 56 | `floating-badge-image`、`floating-badge-tint`、`floating-badge-hover-tint`、`floating-badge-docked-tint` |
| `WindowResize.png` | 64 × 64 透明方图，四周至少 4 透明像素 | 填满 24 × 24 的缩放握柄 | `window-resize-image`、`window-resize-tint` |

- `Textures.uss`、`TextureElement` 和 `HeaderPattern` 统一绘制纹理。宽高、偏移等 USS 长度使用 `px`，边框厚度、标题单块宽高和渐隐宽度使用无单位数字。边框取导入后源图边长的四分之一作为切片，逻辑厚度由参数决定。按槽位规定的比例裁切或缩放源图，控件尺寸由面板参数决定。
- 六种 UI 纹理使用 `TextureAssetImporter` 的统一规格。类型为 Default / 2D，开启 sRGB、输入 Alpha 和 Alpha Is Transparency，关闭 Mipmap、Streaming Mipmaps、Read/Write、压缩和 Crunch。NPOT 为 None，Filter 为 Bilinear，Wrap 为 Clamp，Max Size 为 2048，沿用公共平台设置。语义图标使用独立的 Sprite 导入规格。
- 纹理层忽略指针命中。悬停、停靠、透明度、绘制顺序和命中区由共享模板与样式管理。新增素材用途时，先在共享层定义槽位和参数，再由风格提供图片。

## 修改后检查

- 用当前生效的风格、字体和语言检查四页、浮标及弹层。覆盖主题切换、键盘焦点、禁用与选中态，以及列表复用和分页。
- 在各主题下对照主窗口、帮助窗口和浮标设置的标题栏，检查底色、分隔线、文字和纹理一致，并确认标题栏按钮与窗口拖动区域可用。
- 用中英文和长文案检查换行、省略、图文对齐及菜单命中。用 720p、1080p、1440p、4K 和非 16:9 的游戏渲染区域抽查缩放。
- 替换图片后检查透明安全区、平铺接缝、九宫格角部和缺图回退。变更资源分发时检查 Player 引用，确保依赖来自项目资源副本。
