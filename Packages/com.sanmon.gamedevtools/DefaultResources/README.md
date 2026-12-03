# GameDevTools UI 统一规范

## 资源目录与分发

```text
DefaultResources/
  README.md                         本规范, 仅供开发和维护
  Style.asset                       风格、字体、语言目录
  Font/                             字体与其许可文件
  Icon/
    Shared/                         公共内联图标
    Terminal/
    Cyberpunk/
    CelShaded/
  Localization/
    zh/                             ui.json、macro.json、help.json
    en/
  UIStyle/
    Shared/                         全部公共 UXML、布局、控件 USS、PanelSettings 和 TSS
    Terminal/
    Cyberpunk/
    CelShaded/
```

- 控制器 Inspector 的“重新导入资源”手动使用 DefaultResources 覆盖全部同路径资源及导入设置, 并补齐缺失文件. 已有 GUID 和模板之外的额外文件保留; Style.asset 的风格、字体和语言列表也会恢复为模板配置.
- Markdown 文档及其 meta 不复制到项目 Resources; 字体许可文本继续随字体复制. 已有 Style 的风格或语言列表为空时仅警告, 不扫描、补齐或自动登记.
- 运行时通过 ResourceLoader 只读取项目资源副本. 包内模板不得成为场景、运行时资源或打包配置的依赖, 也不放入 Resources 或 StreamingAssets. 它仍随 UPM 包分发, 不作为第二份运行资源进入 Player.
- 包内 Editor 目录是组织约定; 编辑器程序集由 Editor 平台 asmdef 限定. 不用文件夹名称代替资源依赖检查.
- 移动图片、模板或文档时同时移动 meta 并保留 GUID. 项目副本和包内模板的 GUID 分别维护, 不盲目覆盖 meta.

## 游戏窗口缩放

公共设计基准为 1920 x 1080. 控件与纹理的逻辑显示尺寸使用 UI Toolkit 面板单位; 源图规格单独使用图片像素, 不与逻辑显示尺寸混用.

| 设置 | 统一值 |
| --- | --- |
| PanelScaleMode | ScaleWithScreenSize |
| referenceResolution | 1920 x 1080 |
| PanelScreenMatchMode | Expand |
| scale | 1 |
| 缩放系数 | min(游戏渲染宽 / 1920, 游戏渲染高 / 1080) |

### 源图规格、1080p 逻辑尺寸与比例适配

所有素材均遵循以下三层基准, Icon 也参与相同的整体缩放:

| 层次 | 单位与含义 | 示例 |
| --- | --- | --- |
| 源图规格 | PNG 文件本身的像素宽高、透明区域和切片区域, 决定素材清晰度与可用构图 | Icon 源图为 64 x 64px; 浮标徽章源图允许 64-2048px 的正方形 |
| 1080p 逻辑显示尺寸 | 在 1920 x 1080 游戏渲染区域中使用的面板单位, 由公共槽位或配置决定 | Icon 控件框 24 x 24, 浮标徽章显示区 56 x 56, 默认边框厚度 12 |
| 比例适配规则 | 源图如何绘制到逻辑显示区域, 包括 contain、平铺、九宫格和随容器伸缩 | 标题装饰保持源图比例 contain; 边框源图四边各取 25% 切片 |

USS 中的 128px 长度和纹理字段中无 px 单位的 256 等逻辑数值, 都按 1080p 面板单位解释. 源图规格表中的 px 专指 PNG 像素; 25% 切片比例专指源图区域. 替换为更高分辨率的源图不会自动扩大控件、边框厚度、平铺尺寸或命中区.

先按各槽位的比例规则得到逻辑显示结果, 再随整个面板统一缩放. 实际渲染像素尺寸约等于逻辑显示尺寸乘以缩放系数; 边界和线宽可能经过像素取整. 不为单张图片再次叠加源图倍率、显示器分辨率或 DPI 倍率.

| 游戏渲染区域 | 整体缩放系数 | 24 x 24 逻辑图标框 | 56 x 56 逻辑徽章框 | 厚度 12 的逻辑边框 |
| --- | --- | --- | --- | --- |
| 1280 x 720 | 约 0.667 | 约 16 x 16 渲染像素 | 约 37.33 x 37.33 渲染像素 | 约 8 渲染像素 |
| 1920 x 1080 | 1 | 24 x 24 渲染像素 | 56 x 56 渲染像素 | 12 渲染像素 |
| 2560 x 1440 | 约 1.333 | 约 32 x 32 渲染像素 | 约 74.67 x 74.67 渲染像素 | 约 16 渲染像素 |
| 3840 x 2160 | 2 | 48 x 48 渲染像素 | 112 x 112 渲染像素 | 24 渲染像素 |

例如 256 x 256px 的 FloatingBadge.png 在 1080p 游戏中适配 56 x 56 逻辑区域, 在 4K 游戏中适配约 112 x 112 渲染像素的区域. Icon 的 64 x 64px 源图和 WindowResize 的 64 x 64px 源图同样不代表它们在界面中显示为 64 x 64.

同为 16:9 时, 1280 x 720 是约 0.667 倍, 1920 x 1080 是 1 倍, 2560 x 1440 是约 1.333 倍, 3840 x 2160 是 2 倍. 字体、图标、线宽、命中区和全部页面一起缩放, 不按控件分别计算比例. 非 16:9 采用相同等比系数, 额外空间由现有弹性布局分配.

基准取自游戏实际渲染区域, 包括编辑器 Game View 或 PanelSettings 的目标纹理. 不读取显示器分辨率或 Screen.dpi 来放大 UI; 4K 显示器上的 1080p 游戏画面仍按 1 倍显示. Game View 自己的预览缩放属于编辑器显示操作, 不改变这套逻辑尺寸.

Factory 创建临时 PanelSettings 时统一设置以上参数, 使仍保存旧 DPI 设置的项目也能使用新基准. 模板面板和开发工程面板保持同值. 不修改宿主的其他 UI 面板. 窗口拖动、缩放预览和提交继续以当前面板坐标工作, 不再叠加显示器倍率.

## 模板和样式职责

运行时根空间为 Sanmon.GameDevTools, GameUI 代码统一使用 Sanmon.GameDevTools.GameUI, Extension 使用 Sanmon.GameDevTools.Extension, 编辑器使用 Sanmon.GameDevTools.Editor. CommandLine 保留原有 RedSaw.CommandLineInterface. GameUI 类型与脚本文件使用无旧前缀名称, 例如 Factory、View、ResourceLoader、TextureElement、HeaderPattern; UXML 的 dev 命名空间对应 Sanmon.GameDevTools.GameUI.

已有工程更新包时, Editor/ResourceNames 在初始化阶段原位更新旧公共模板文件名、UXML 类型/节点名、样式选择器和纹理字段, 保留对应 meta/GUID 与用户自定义样式, 不覆盖 Style 中的风格、字体或语言列表. 迁移后统一使用 Controls.uss、Textures.uss、--texture-* 等当前名称; 正式运行时不维护另一套旧名加载分支. 调用方脚本同时更新 using 与类型引用.

全部 UXML 放在 UIStyle/Shared. 每份模板都引用同目录的 GameDevToolLayout.uss 和 Controls.uss, 独立预览和运行时实例使用同一套控件几何. 不按风格复制页面或控件模板.

样式顺序固定为公共 TSS、公共布局、所选风格 USS、公共控件约束. Factory.NormalizeThemeSheets 维护这一顺序, InstantiateTemplate 统一接入本地化、字体、透明度和生命周期.

| 入口 | 职责 |
| --- | --- |
| GameDevTool.uxml | 主窗口、标题栏、页脚、侧栏、浮标、帮助槽位和缩放握柄 |
| GameDevToolConsole.uxml | 日志、类型过滤、补全、命令输入、堆栈详情 |
| GameDevToolCheat.uxml | 分类和搜索、命令列表、宏网格、预设、手动参数、最近日志 |
| GameDevToolMacro.uxml | 宏列表、编辑表单、代码编辑器、语法帮助和运行控制 |
| GameDevToolOptions.uxml | 有界滚动容器和设置分区 |
| CommandButton / Category / Details / Parameter | 命令行、分类、悬停详情、参数输入 |
| MacroButton / MacroGrid / PresetButton | 宏卡片、网格和参数预设 |
| MacroShortcutHint | 宏快捷槽的覆盖提示, 使用公共表面和对话框纹理槽位, 不接收鼠标输入 |
| ListItem | 列表行和补全条目 |
| HelpWindow | 模态帮助、目录、正文和分页 |
| SearchHistoryPopup | 下拉选项与可删除历史列表 |
| FloatingLog / Settings / MonitorSettings | 浮标、预览日志及监控设置 |
| PinnedDragPreview | 置顶项拖动预览 |
| GameDevToolLayout.uss | 公共层级比例、弹性布局、滚动和功能区域 |
| Controls.uss | 控件尺寸、边框厚度、图标框和跨风格行为约束 |
| Textures.uss / TextureElement | 公共纹理节点绘制、源图切片、显示参数和缺省行为 |
| 各风格 UITextures.uss | 六种规范素材和同一组 --texture-* 参数 |
| GameDevToolUIStyles.uss | 一套风格的颜色、圆角和可选装饰 |

UXML name 使用 camelCase, class 使用 kebab-case. 必需节点由 View.Require 查询, 改名时同步 C# 和嵌套模板. 隐藏使用 is-hidden, 不删除控制器需要的节点. 池项每次绑定刷新选中、置顶、紧凑等状态, 不保留上一次绑定的数据.

## 控件几何与状态

本节按“控件子类型 -> 风格共享分组 -> 组内风格类型 -> 位置与用途别名”维护 UI 风格规范. 按钮、输入框、复选框、折叠标题、滑条、滚动条、列表、分页、图片和拖动区域分别登记; 独立文本另设类型和分组. 子类型按界面职责划分, 原生组件类型用于定位实现, 例如纯 Icon Toggle 使用图标按钮风格, 带勾选框的 Toggle 使用复选框风格.

类型与统一约定必须写明几何、适用状态及每种状态允许改变的外观; 文本还必须写明字号、加粗、斜体、对齐、换行和省略. 分组用于统一或共享背景、边框、颜色、字体、状态反馈等明确属性, 组内再按风格类型细分. 同组不同类型共享已声明的部分, 各类型保留自己的状态语义; 组内例外必须在该组写明, 不为单个位置另加无登记的风格.

按钮文字、按钮内的 Label、卡片按钮名称、下拉入口当前值和箭头随所属按钮统一, 不进入独立文本分类. 图钉、拖动图案、折叠箭头等即使由 Label 实现也按图标职责登记. 独立文本的类型与分组只讨论按钮之外的标题、字段标签、正文、说明、状态、日志和代码等文本.

### 类型与统一约定

#### 公共几何

共同尺寸在 Controls.uss 的 --control-height、--toggle-size、--icon-size、--icon-button-width、--scrollbar-size、--menu-row-height、--context-menu-min-width、--body-font-size 变量中维护, 不在风格中重新定义. 列表行、卡片和多行编辑器是明确的尺寸角色, 不强制压成普通单行按钮.

| 控件或角色 | 统一约定 |
| --- | --- |
| 普通 Button | 最小高度 30, padding 2 / 8, 边框 1; 单行默认居中, 操作顺序和点击行为由控制器决定 |
| 纯 Icon Button / Toggle | 32 x 30, padding 2, 边框 1, 内部图标框 24 x 24 |
| TextField / IntegerField / 动态参数输入 | 单行输入区最小高度 30, padding 2 / 8, 边框 1; 标签与输入区分开布局 |
| Toggle | 整行最小高度 30, 勾选标记 22 x 22; 纯 Icon Toggle 使用上面的图标控件角色 |
| Foldout | 标题命中行最小高度 30, 文字和箭头保持同行, 内容按原层级展开 |
| Slider / SnappingSliderInt | 使用 dev-horizontal-slider; 内部交互区域 24 高、轨道 4 高、滑块 16 x 16, 轨道和滑块中心对齐; 整数和预设索引统一使用 SnappingSliderInt, 点击后吸附到最近刻度, 同一刻度内重复点击也保持对齐 |
| ScrollView / ListView | 视口有界, 滚动内容 min-width / min-height 为 0; 垂直轨道宽 16, 水平轨道高 16 |
| 分页 | 统一 Pager, 按钮 32 x 30, 直接输入与按钮同行; 分页与滚动不互相替代 |
| 选项下拉选择器 | 统一 30 高, 子 Label 不用自己的 margin / padding 撑高按钮 |
| 原生菜单 | 由 Factory.PrepareMenu 统一主题、字体与图标; 菜单项最小高度 32, 只保留外层主题边框 |
| 列表行 | 命令虚拟行仍按 46 高维护, 控件不能撑大已声明的 fixed-item-height |
| 宏和预设卡片 | 使用共用网格与容量计算, 尺寸滑块改变卡片规格; 禁止复制另一份分页或缩放公式 |
| 宏置顶标记 | 24 x 24 装饰框内使用 14 字号的行内图标, 不接收指针; 拖动手柄单独接收输入 |
| 最小宏卡片 | is-compact 状态为左右标记预留空间; 普通置顶卡片为内部工具区预留上方空间 |
| 宏代码编辑器 | 原生多行 TextField 编辑, 单一有效 ScrollView; 内部视口沿高度拉伸, 输入区 padding 8 且不叠加内边框; 原生文字透明, 高亮、光标、选区和行号按同一测量结果定位 |
| Label | 正文基准 15; 标题、说明、代码和计数沿用各自公共角色字号, 由实际文本测量换行和省略 |
| 窗口缩放握柄 | 24 x 24 命中区, 子纹理忽略指针; 拖动先预览, 松手提交 |
| 浮标宏快捷按钮 | 宽度随浮标命中区 76 对齐, 每行 30 高、字号 12、间隔 4; 位于浮标上方, 空槽不显示 |

#### 控件状态风格

下表中的状态是每类控件需要定义的风格范围, 只有业务存在该状态时才启用. 原生伪状态和现有 selected、is-hidden 等 class 沿用当前实现; ReadOnly、Error、Dragging 等语义不表示新增同名 class. 常态必须明确背景、边框、文字或图案颜色. 键盘聚焦应可辨识; 纯 Icon 按钮仅获焦时仍沿用后文的透明底框约定, 不冒充选中状态.

| 控件子类型 | 风格类型 | 必须明确的状态及统一约定 |
| --- | --- | --- |
| 按钮及按钮组合 | 见下方按钮风格类型表 | Normal、Hover、Focus、Active、Disabled 为基础; 按类型增加 Selected、Checked 或 Open. 明确各态背景、边框、文字及 Icon, 按钮文字默认正体, 字重和对齐随组登记 |
| 文本输入框 | 普通单行型、搜索型、参数型、页码单行型、代码多行型 | Normal、Hover、Focus、ReadOnly、Disabled; 有校验时定义 Error. 输入底色、边框、光标、文字选区和占位色分别明确; 只读保留可读及复制语义, 不直接当作禁用 |
| 整数输入框 | 容量设置型 | Normal、Hover、Focus、Disabled、非法输入状态. 复用单行输入框底色和边框, 数字格式、范围与约束由配置决定 |
| 复选框 | 文字复选框型 | 未勾选、Checked 分别定义 Normal、Hover、Focus、Active、Disabled. 勾选底色、边框和勾选图案独立设置; 标签正体, 禁用仍可辨识勾选结果 |
| 折叠标题 | 宏分组型、帮助目录型 | Closed、Open 分别定义 Normal、Hover、Focus、Active、Disabled. 明确箭头和标题颜色, 展开仅改变所属内容可见性; 标题文字随折叠控件处理 |
| 连续数值滑条 | 透明度型、灵敏度型 | Normal、Hover、Focus、Dragging、Disabled. 分别定义轨道、滑块、滑块边框和禁用配色, 保持中心对齐 |
| 离散数值滑条 | 字号型、卡片尺寸型、数量型、曲线基准型、百分比型 | 复用数值滑条全部状态, 另外明确刻度、当前档位和默认档位标记. 统一 SnappingSliderInt 的吸附行为 |
| 滚动容器与滚动条 | 纵向型、横向型、代码单滚动型 | 容器定义 Normal、Empty; 滚动条定义 Normal、Hover、Focus、Dragging、Disabled. 横纵方向共享轨道和滑块状态配色, 内容尺寸及滚动方向按组保留 |
| 列表 | 命令选择型、补全候选型、日志选择型 | Normal、Hover、Focus、Selected、Disabled、Empty. 明确行底色、边框、选中反馈和空态, 虚拟行回收时重置状态 |
| 分页器 | 普通分页型、帮助分页型 | Normal、Focus、Disabled; 子按钮和输入框分别继承其类型状态. 单页禁用翻页与跳转, 帮助分页保持鼠标跳转约定 |
| 内容图片 | 预设图片型、详情图片型 | 有图、无图; 保持源图比例, 无图隐藏图片槽位并按公共布局回收空间, 不添加按钮状态 |
| 状态图标 | 置顶标记型、浮标标识型 | 未置顶/置顶、无素材/有素材; 不接收指针, 不添加 Hover 或 Active |
| 拖动控件与交互区域 | 置顶手柄型、窗口移动型、窗口缩放型、浮标移动型、弹层关闭型 | 可拖动区域定义 Normal、Hover、Dragging, 按用途定义停靠和拖动预览; 弹层关闭区域定义显示/隐藏和点击命中, 不添加拖动状态. 手柄、命中区、预览分别处理, 子装饰不拦截输入 |
| 监控绘图区 | 帧耗时曲线型 | 无采样、采样中、暂停采样; 明确基准线、曲线、峰值和刻度配色, 不接收输入 |
| 装饰与表面 | 表面型、边框型、标题型、徽章型、缩放图案型 | 有素材、无素材; 浮标素材另定义 Hover、Docked 染色. 通过公共纹理字段绘制, 装饰不扩大控件命中区 |

Disabled 覆盖 Hover、Focus、Active 与拖动高亮, 保留 Selected / Checked 的可辨识语义. 按钮按 Active > Selected / Checked / Open > Hover > Normal 处理状态冲突, Focus 在该状态上表达键盘焦点. Error 优先表达输入错误, 不覆盖光标和文字选区. ReadOnly 不显示可编辑反馈. 状态变化不改变边框宽度、内边距、字号、字重或相邻布局; 帮助目录已登记的选中加粗是文字风格例外, 仍须按选中宽度预留空间.

#### 按钮风格类型

基础态指 Normal、Hover、Focus、Active、Disabled. 风格类型使用完整名称. 列表/表单可删除型属于按钮组合, 主体和删除分别命中; 复选框型与折叠标题型按前表独立登记, 不再混入按钮类型表. 按钮文字默认 15 号、不加粗、不斜体; 普通动作和卡片居中, 列表主体、下拉当前值及菜单项左对齐. 字号、加粗和对齐的组内例外写在下方分组, 各态保持同一字形. 同组按钮文字共享字体、字号、字重、对齐和 Icon 间隔, 不在独立文本表重复登记.

| 按钮风格类型 | 必须定义的状态 | 统一约定 |
| --- | --- | --- |
| Icon普通型 | 基础态 | 单一 Icon 执行动作, 常态透明底框, Hover/Active 显示公共反馈 |
| Icon开关型 | 基础态、Checked 或 Selected/Open | 同一 Icon 表示开关结果, 激活后保持反馈; 浮标设置入口的紧凑例外见分组 |
| Icon切换型 | 基础态、两种动作状态 | 两种状态替换 Icon, 使用 Button 切换动作, 不使用勾选背景 |
| Icon可禁用型 | 基础态、可用/不可用 | 无可用操作时原生禁用, 不接收鼠标、键盘提交或聚焦 |
| 文本普通型 | 基础态 | 普通文字动作, 可含辅助 Icon; 执行命令使用此类型 |
| 文本页签型 | 基础态、Selected | 同组单选, 保留选中反馈; 普通、悬停、选中、按下四态明确区分 |
| 文本可禁用型 | 基础态、可用/不可用 | 不满足条件时原生禁用; 新建等长期可用项仍共享同组风格 |
| 文本开关型 | 基础态、Open/Closed 或 Selected | 表示内容的打开/收起或溢出项选中, 关闭后恢复实际状态 |
| 文本卡片型 | 基础态、运行可用/不可用、Pinned、Compact | 文字可换行, 文本区域随卡片尺寸改变并水平/垂直居中; 置顶、紧凑状态预留标记空间 |
| 图文卡片型 | 基础态、有图/无图 | 无图采用文本卡片型; 有图时图在上、文字在下且文字单行, 保持图片比例 |
| 列表选择型 | 基础态、Selected | 点击后保留列表选中项, 选中状态与 Hover 区分 |
| 列表可删除型 | 主体基础态、行 Hover、删除按钮基础态 | 左侧选择、右侧删除两个按键; 悬停行显示删除, 主体始终预留删除区域 |
| 表单可删除型 | 主体基础态、Selected、行 Hover、删除按钮基础态 | 主体和删除组成一行, 两个按键回调互不触发; 自定义宏和输入历史使用此类型 |
| 颜色选择型 | 基础态、Selected | 展示色块及名称, 选中反馈不替换色块本义 |
| 下拉选择型 | 基础态、Open/Closed | 入口展示当前值, 当前值及箭头随入口处理, 不重复统计为独立文本 |
| 下拉选项型 | 基础态、当前项 | 展示候选值, 明确当前项反馈; 普通选择列表不显示历史删除/清空操作 |
| 菜单项型 | 基础态、可用/不可用 | Icon 与文字共用一行, 右键操作菜单共享 hover 背景/边框/文字, 保留图标间隔 |

#### 独立文本风格类型

以下字号均为 1080p 逻辑单位. “不加粗、不斜体”对应正体 normal, “加粗、不斜体”对应 bold; 当前没有独立斜体或粗斜体类型, 不根据主题、语言或 Hover 临时添加. 字体统一使用当前提交字体. 表内列出规范基准, 紧凑尺寸及同组差异在位置表中明确; 这份分类本身不表示已完成所有运行时外观验收.

| 文本风格类型 | 字号 | 加粗 | 斜体 | 对齐、换行与状态约定 |
| --- | --- | --- | --- | --- |
| 窗口标题型 | 18 | 是 | 否 | 左对齐、单行省略; 紧凑窗口 13, 不因 Hover 改字形 |
| 设置分区标题型 | 18 | 是 | 否 | 左对齐、单行, 与分区分隔线共享间距 |
| 普通分区标题型 | 15 | 是 | 否 | 左对齐; 默认单行, 已有 wrap 角色允许换行 |
| 当前内容标题型 | 16 | 否 | 否 | 左对齐、单行省略, 展示当前命令或宏区域名称 |
| 名称强调型 | 15 | 是 | 否 | 左对齐、按完整行换行或省略, 用于悬停详情名称 |
| 帮助功能标题型 | 18 | 否 | 否 | 左对齐、可换行, 分页片段后缀沿用同一字形 |
| 正文型 | 15 | 否 | 否 | 左上对齐、按测量换行; 可选择正文保留选区颜色 |
| 字段标签型 | 15 | 否 | 否 | 左对齐, 与对应输入区分开; 数值更新仅替换值, 不改变字形 |
| 辅助说明型 | 13 | 否 | 否 | 使用 muted, 左对齐、可换行; 单行操作提示按组省略 |
| 设置说明型 | 12 | 否 | 否 | 使用 muted, 左对齐、可换行, 与本分区字段共享宽度 |
| 状态提示型 | 13 | 否 | 否 | 左对齐、可换行, 空闲/运行/成功/失败保持字形, 通过语义色和文字区分 |
| 诊断正文型 | 15 | 否 | 否 | 左上对齐、保留换行, 普通/警告/错误只改语义色, 不以斜体标错 |
| 元数据型 | 12 | 否 | 否 | 左对齐、可换行, 时间/类型/次数共享分隔格式 |
| 计数标题型 | 15 | 是 | 否 | 左对齐、单行, 数量和加载进度共享标题字形 |
| 页码计数型 | 12 | 否 | 否 | muted、居中、单行, 当前页和总页数使用同一字形; 与 16 号跳转输入区分 |
| 代码正文型 | 15 | 否 | 否 | 左上对齐、保留空格及显式换行, 宏语法高亮只改颜色 |
| 代码行号型 | 与代码正文一致 | 否 | 否 | 右对齐、逐行对应正文, 与高亮及光标共享测量 |
| 日志正文型 | 默认 15, 可调 12-18 | 否 | 否 | 左上对齐、按日志行测量换行, 类型/警告/错误保留语义色 |
| 日志预览型 | 12 | 否 | 否 | 左对齐、单行测量省略, 浮标和作弊器分别保留原文及透明度入口 |
| 页脚信息型 | 13 | 否 | 否 | 单行, 快捷键提示在左、版本在右; 紧凑窗口 11 |
| 搜索占位型 | 15 | 否 | 否 | 左对齐、单行、忽略指针; 命令/预设的紧凑搜索组为 12 |
| 帮助路径型 | 13 | 否 | 否 | muted、左对齐、单行省略 |
| 空态说明型 | 13 | 否 | 否 | muted、左对齐, 按容器允许换行; 既有日志空态仍使用日志类型 |
| 浮标标识型 | 14 | 是 | 否 | 居中、单行, 仅用于 DEV 标识, 图案前缀另归状态图标 |
| 监控标签与数值型 | 12 | 否 | 否 | 标签左对齐、数值右对齐、单行, 无采样占位沿用同一字形 |
| 曲线刻度型 | 10 | 否 | 否 | 右上对齐、单行, 不接收输入 |
| 快捷覆盖提示型 | 15 | 否 | 否 | 左上对齐、按实测换行, 不接收输入 |
| 拖动名称型 | 15 | 否 | 否 | 左对齐、单行省略, 与拖动图案分开测量 |

独立文本默认只有显示/隐藏状态; 按用途增加空态、加载、运行、成功、警告、错误或无采样状态. 可选择文本单独定义选区背景与文字对比度, 不将文字选区当作控件 Selected 状态. 文本本身不增加 Hover、Active 或 Disabled 外观; 属于输入框的字段标签可随整个字段禁用而弱化, 内容仍可读. 独立文本不得继承父按钮的状态规则.

### 状态配色与公共参数

浮标设置和选项页的实时 FPS、平均 FPS、1% Low、帧耗时曲线共用 FloatingMonitorSettings.uxml 中的原生 Toggle. 勾选输入区与标记均保留 22 x 22 的最小逻辑尺寸, 不参与收缩; 输入区使用 auto flex-basis, 防止被原生字段布局压为零宽或零高. 浮标“显示最新日志”也使用同一角色, 标签与勾选框同行; 滑块继续使用上下排列的标签和输入区. 各套风格只配置勾选框颜色和圆角, 纯 Icon Toggle 保留独立的 32 x 30 图标角色. 所有尺寸按游戏窗口缩放, 不按显示器 DPI 计算.

Toggle、数值滑条和滚动条的状态配色由 Controls.uss 统一应用, 各风格在 GameDevToolUIStyles.uss 的 :root 中分别配置下列变量. 不再将三类控件绑定到同一个 --theme-accent, 也不在文件尾部追加固定颜色覆盖变量. 勾选图案通过 --dev-opacity-image-tint 单独染色, 背景、边框与图案均接入现有透明度设置.

| 用途 | 可独立修改的主题变量 |
| --- | --- |
| Toggle 选中态 | --toggle-checked-background、--toggle-checked-border、--toggle-checkmark、--toggle-checked-hover-background |
| 数值滑条 | --slider-track、--slider-thumb、--slider-thumb-border、--slider-thumb-hover、--slider-thumb-active、--slider-disabled-track、--slider-disabled-thumb |
| 横向与纵向滚动条 | --scrollbar-track、--scrollbar-thumb、--scrollbar-thumb-border、--scrollbar-thumb-hover、--scrollbar-thumb-active、--scrollbar-disabled-thumb |

Terminal 使用深绿勾选底色、亮绿勾选图案和柔和绿滑块; Cyberpunk 使用暗金勾选底色、黄勾选图案与金色数值滑块, 大面积滚动条使用较暗的铜金色; CelShaded 保留绿底选中、蓝色数值滑块, 使用墨色勾选图案和较柔和的蓝色滚动条. 滑块悬停时提亮, 实际拖动时由原生 drag-container 的 :active 状态应用 active 颜色, 键盘聚焦时提亮边框. 禁用态覆盖悬停、聚焦与拖动配色, Toggle 保留禁用勾选语义, 图案改用 --dev-muted, 边框沿用 --dev-border. 调色不改变尺寸或输入行为; 修改工程 Assets/Resources/Sanmon/GameDevTools/UIStyle 下对应风格可直接生效, 包内 DefaultResources 同步维护分发默认值.

右键操作菜单使用 context-action-menu 角色: 内容最小宽度为 93.333, 即原 140 的 2/3; 每行最小高度 32, 左右 padding 各 5 加预留的 1px 透明边框, 外层 padding 4 并保留主题边框. 取消置顶等较长译文可按实测内容略微扩宽, 不截掉图标或文字. 选项选择菜单保留原来的宽度与勾选栏. 所有原生菜单的 Hover 使用公共 Controls.uss 规则, 与同主题下拉框保持相近反馈: Terminal / Cyberpunk 使用深色底、主题色细边框和原文字颜色, CelShaded 使用黄底、墨色细边框和文字. 通过 --menu-hover-background / --menu-hover-text / --menu-hover-border 配置整行背景、文字与边框, 同时接入 --dev-opacity-* 透明度标记; 内层 item-content 保持透明, 避免重复叠加背景. 常态预留边框并等量缩减 padding, 悬停时不改变行高和图文位置. 各套默认风格只提供状态颜色, 不复制菜单结构和交互.

Normal、Hover、Focus、Active、Selected、Checked、Disabled 和错误状态只改变视觉反馈, 不改变控件尺寸或推动相邻内容. 保留键盘焦点、鼠标命中、文本选择和禁用语义. 不通过额外透明控件截获输入.

以上边框厚度是设计面板单位. Unity 会按目标渲染区域的物理像素对齐边框; 在非整数缩放下, resolvedStyle 中的边框值可能与声明值有小幅差异. 检查布局尺寸和像素对齐结果, 不为抵消这次取整再额外叠加 DPI 或缩放倍率.

### 宏浮标快捷槽

Cheat 宏卡片和宏编辑列表中, 内置宏与已保存自定义宏的右键菜单在置顶、复制之后提供“快捷1”和“快捷2”. 两项共用 Shared/shortcut.png, 经 {icon.shortcut} 与两个半角空格接入原生菜单图文混排, 与置顶、复制的图标及文字分别左对齐. 未保存草稿不提供分配入口. 槽位已有宏时, 悬停对应菜单项通过 MacroShortcutHint 显示“将覆盖‘宏名’”; 空槽不显示提示. 提示复用上下文菜单的 context-menu-frame 背景、边框和 padding, 不叠加弹窗装饰纹理. 提示不截获鼠标, 按实测字体换行, 宽度 140-280, 根据框体实际 padding 与边框测量, 菜单侧边间距 8, 定位保持在游戏视口内. 文字、字体或视口宽度不变时复用测量结果.

选项页和浮标设置弹窗在日志文字透明度下方提供“快捷设置”行, 复用搜索历史的 history-actions 布局, 依次显示“清空快捷1”和“清空快捷2”. 浮标弹窗通过 floating-shortcut-setting 将标题与两个按钮排列在同一行, 标题在左、按钮在右且不换行, 使用独立的紧凑译文适配中英文; 通过 macro-shortcut-actions 角色将按钮设为 12 字号、20 高、padding 0 / 4, 高度贴近 15 字号标题的文字行高; 选项页保持普通 Button 几何. 两处由 FloatingSettingsControls 按各自前缀绑定同一 Config 清空接口, 立即保存并同步浮标显示与按钮状态; 空槽使用原生禁用状态阻止鼠标、键盘提交和聚焦, macro-shortcut-actions 的禁用配色覆盖残留的 Hover / Active / Focus 高亮; 关闭日志预览不禁用已绑定快捷的清空按钮. 清空不删除宏正文. 释放设置控件时解除点击与配置事件订阅.

settings.floatingMacroShortcuts 固定保存两个宏 ID, 空字符串表示未设置. 内置宏沿用稳定的 attribute:命令名:宏名 ID, 不复制正文到自定义宏存档; 载入时保留 ID, 待命令注册完成后从 MacroSystem 的完整宏库解析名称与执行内容. 分配即时保存, 自定义宏改名继续绑定同一 ID; 删除自定义宏与清空其槽位在同一次存档写入中完成, 不影响内置宏槽位, 旧存档缺失字段时补为空槽. 最小化时在浮标上方显示已设置宏的名称按钮, 长名称按公共 TextDisplay 省略并在 tooltip 中保留完整名称. 点击通过同一 MacroSystem 执行宏, 保持浮标模式; 已有宏运行时禁用快捷按钮. 上沿停靠为按钮预留空间, 日志上移时避开整个快捷区.

以上尺寸均为 1080p 逻辑单位, 随游戏窗口统一缩放. 各套风格使用同一组节点、Controls / Layout 规则和纹理字段, 不增加风格分支. macro.shortcut.slot、macro.shortcut.overwrite、macro.shortcut.run 在 zh/en 中同步维护, 宏名保持原数据. 扩展公共节点或新增模板时需同时合并到项目运行资源, 不只更新 C# 或覆盖用户的 Style 列表.

Options 标签和设置内容按 40% / 60% 分配. Cheat 左右栏固定 1:3, 分界线仅作视觉分隔. Macro 狭窄时使用已有抽屉和横向滚动策略. 不给风格添加独立的布局算法.

### 历史下拉列表

输入历史和搜索历史在各自的下拉列表中管理. 选项页移除历史容量、查看历史和清空历史控件, 历史容量继续使用已有配置或默认值, 不重置历史记录. 旧的独立历史查看窗口及其绑定已移除.

控制台输入框左侧使用 icon.searchHistory 打开输入历史; 命令、预设和宏网格沿用原搜索历史入口, 三处搜索共用记录, 与输入历史相互独立. 输入历史按最新在前显示. 点击文字只回填输入框, 不提交命令; 点击右侧 Icon 只删除该行, 不触发选择. 删除 Icon 与自定义宏删除相同, 只在悬浮该行时显示, 主体文字始终为右侧删除区域预留空间.

历史列表底部提供“清空历史”, 只清空该入口对应的历史. 按钮贴齐下拉框右下角, 上边线与底栏分隔线重合, 右边和底边与外框重合; 不保留外侧间隙, 宽度按当前语言的文字和内边距自然计算, 右侧固定并向左伸展. 删除和清空即时保存, 原位刷新且保留弹层与其余记录的顺序; 空列表保留空态与禁用的清空按钮. 外部历史变更同步到打开的列表, 已回收行的旧回调不能选择或删除新记录. 点入口、点外部或 Esc 关闭并恢复输入焦点. 普通风格、字体、语言、快捷键下拉菜单不显示删除和清空控件.

### 分组、组内类型与位置

每个分组先声明共享风格, 再按风格类型列出成员. 同组有多种类型时分行登记, 组名相同的行仍共享该组公共规则. 不通过列举页面功能代替共享属性, 也不将类型与分组拆成互不关联的清单.

位置均相对 UIStyle/Shared. `文件.uxml#name` 定位具名节点, `文件.uxml .class` 定位无名节点; 同 class 有多个实例时补充宿主或本地化键. `宿主 -> 动态节点` 表示运行时创建, 必须同时记录创建类. 用途别名写在括号中, 例如 `GameDevTool.uxml#closeWindow`（标题栏关闭）. 别名只用于规范和沟通, 不修改 UXML name 或代码查询. 共享模板同时列出使用宿主, 不按运行时条目数量复制规范.

#### 按钮及按钮组合分组

| 分组 | 组内风格类型 | 共享风格及明确例外 | 位置与用途别名 |
| --- | --- | --- | --- |
| 标题栏组 | Icon普通型 | 共享 32 x 30 命中区、24 图标框、透明常态和 Hover/Active 配色 | `GameDevTool.uxml#helpWindow`（标题栏帮助）<br>`GameDevTool.uxml#minimizeWindow`（标题栏最小化）<br>`GameDevTool.uxml#closeWindow`（标题栏关闭） |
| 主页签组 | 文本页签型 | 共享四态背景/边框/文字、16 号正体和居中对齐, 单选且边框不位移 | `GameDevTool.uxml#consoleTab`（控制台页签）<br>`GameDevTool.uxml#cheatTab`（作弊器页签）<br>`GameDevTool.uxml#macroTab`（宏编辑页签）<br>`GameDevTool.uxml#optionTab`（选项页签） |
| 分区帮助组 | Icon普通型 | 共享 help-button 的图标、尺寸和状态反馈 | `GameDevToolConsole.uxml#helpConsole`（控制台帮助）<br>`GameDevToolConsole.uxml#helpStack`（堆栈帮助）<br>`GameDevToolCheat.uxml#helpCheatCommands`（命令列表帮助）<br>`GameDevToolCheat.uxml#helpCheatDetails`（当前命令/预设/宏帮助）<br>`GameDevToolMacro.uxml#helpMacroLibrary`（宏库帮助）<br>`GameDevToolMacro.uxml#helpMacroEditor`（宏编辑帮助）<br>`GameDevToolMacro.uxml#helpMacroSyntax`（宏语法帮助） |
| 分区帮助组 | Icon普通型 | 继续共享同一 help-button 风格 | `GameDevToolOptions.uxml#helpInterfaceSettings`（界面设置帮助）<br>`GameDevToolOptions.uxml#helpToolSettings`（工具设置帮助）<br>`GameDevToolOptions.uxml#helpConsoleSettings`（控制台设置帮助）<br>`GameDevToolOptions.uxml#helpCheatSettings`（作弊器设置帮助）<br>`GameDevToolOptions.uxml#helpFloatingOptions`（浮标选项帮助）<br>`FloatingSettings.uxml#helpFloatingSettings`（浮标弹窗帮助） |
| 弹窗关闭组 | Icon普通型 | 共享关闭图标、window-control-button 几何和状态配色 | `HelpWindow.uxml#closeHelp`（帮助关闭）<br>`FloatingSettings.uxml#closeFloatingSettings`（浮标设置关闭） |
| 公共分页按钮组 | Icon可禁用型 | 共享五个图标、32 x 30 几何、禁用和状态配色, 页码算法由 Pager 共享 | 各分页宿主 -> `#pagePreviousTen`（前十页）<br>各分页宿主 -> `#pagePrevious`（上一页）<br>各分页宿主 -> `#pageNext`（下一页）<br>各分页宿主 -> `#pageNextTen`（后十页）<br>各分页宿主 -> `#pageJump`（跳转）<br>由 Pager 创建, 宿主见分页器分组 |
| 控制台日志功能组 | Icon开关型 | 两段 console-log-functions 共享 Icon 的 Hover/Active, 开关另保留 Checked/Selected | `GameDevToolConsole.uxml#consoleIconsToggle`（日志图标开关）<br>`GameDevToolConsole.uxml#consoleTimestampsToggle`（时间戳开关）<br>`GameDevToolConsole.uxml#consoleFilterDev`（工具日志筛选）<br>`GameDevToolConsole.uxml#consoleFilterLog`（普通日志筛选）<br>`GameDevToolConsole.uxml#consoleFilterWarning`（警告筛选）<br>`GameDevToolConsole.uxml#consoleFilterError`（错误筛选） |
| 控制台日志功能组 | Icon切换型 | 与本组共享 Hover/Active, 动作状态只替换折叠/展开 Icon | `GameDevToolConsole.uxml#consoleCollapse`（相同日志折叠切换） |
| 控制台日志功能组 | Icon普通型 | 与本组共享 Hover/Active, 无持续选中底框 | `GameDevToolConsole.uxml#clearOutput`（清空控制台日志） |
| 控制台新日志组 | 文本普通型 | 共享数量格式、常态和点击反馈; 无待读日志时隐藏 | `GameDevToolConsole.uxml#consoleNewLogs`（新日志提示） |
| 控制台详情展开组 | Icon切换型 | 共享两种方向 Icon 和展开/收起反馈 | `GameDevToolConsole.uxml#toggleConsoleLogDetails`（日志详情开合） |
| 控制台详情操作组 | 文本可禁用型 | 共享复制图文间隔与禁用反馈 | `GameDevToolConsole.uxml#copyConsoleLogStack`（复制日志堆栈） |
| 命令Tag组 | 文本页签型 | 共享 tag-filter-button 的四态、12 号正体、边框和间距 | `GameDevToolCheat.uxml#commandTags` -> `#tagFilterAll`（命令全部）<br>`GameDevToolCheat.uxml#commandTags` -> `#tagFilterItem`（命令分类项）<br>`CommandCategory.uxml#categoryButton`（公共分类按钮模板）保留同类约定<br>动态节点由 TagFilterBar 创建 |
| 预设Tag组 | 文本页签型 | 共享命令 Tag 的四态参数, 组内单选 | `GameDevToolCheat.uxml#presetTags` -> `#tagFilterAll`（预设全部）<br>`GameDevToolCheat.uxml#presetTags` -> `#tagFilterItem`（预设分类项）<br>由 TagFilterBar 创建 |
| Tag更多入口组 | 文本开关型 | 命令/预设更多入口共享字号、四态及展开反馈 | `GameDevToolCheat.uxml#commandTags` -> `#tagFilterMore`（命令更多）<br>`GameDevToolCheat.uxml#presetTags` -> `#tagFilterMore`（预设更多）<br>由 TagFilterBar 创建 |
| Tag更多选项组 | 文本开关型 | 共享行内 Tag 的普通/悬停/选中/按下配色和内边距 | `SearchHistoryPopup.uxml#searchHistoryPopup` -> `#tagOverflowGrid .tag-overflow-button`（更多分类项）, 由 TagOverflowPopup 创建<br>来自命令/预设 Tag 宿主 |
| 命令列表按钮组 | 列表选择型 | 共享 command-button 四态、选中字形和图文布局 | `CommandButton.uxml#commandButton`（命令选择）<br>实例位于 `GameDevToolCheat.uxml#commandList`<br>`GameDevToolCheat.uxml#showMacros`（固定自定义宏入口）共享此组风格 |
| 命令执行组 | 文本普通型 | 共享执行动作的背景、边框、加粗居中文字和状态反馈 | `GameDevToolCheat.uxml#executeCommand`（手动执行命令） |
| 预设执行组 | 图文卡片型 | 共享网格、尺寸档位、图上文下和按钮状态, 无图使用文本卡片规则 | `PresetButton.uxml#presetButton`（参数预设执行）<br>`PresetButton.uxml#presetIcon`（预设配图, 位于预设按钮内）<br>`PresetButton.uxml#presetName`（预设按钮名称, 位于预设按钮内）<br>实例位于 `GameDevToolCheat.uxml#presetGrid` |
| 宏执行组 | 文本卡片型 | 共享卡片底色、居中文字、换行、尺寸档位、Pinned/Compact 留白 | `MacroButton.uxml#macroButton`（宏卡片执行）<br>`MacroButton.uxml#macroButtonName`（宏按钮名称）<br>实例位于 `MacroGrid.uxml#macroGrid`, 由 `GameDevToolCheat.uxml#macroGridHost` 引用 |
| 宏停止组 | 文本可禁用型 | 共享停止动作的可用/禁用和文字状态 | `MacroGrid.uxml#stopMacroGrid`（宏网格停止） |
| 搜索历史入口组 | Icon开关型 | 共享搜索历史图标、几何、Hover/Active 与弹层打开时的 Selected | `GameDevToolCheat.uxml#commandSearchHistory`（命令搜索历史）<br>`GameDevToolCheat.uxml#presetSearchHistory`（预设搜索历史）<br>`MacroGrid.uxml#macroGridSearchHistory`（宏搜索历史） |
| 输入历史入口组 | Icon开关型 | 共享搜索历史入口图标和状态规则, 绑定独立输入历史数据 | `GameDevToolConsole.uxml#consoleInputHistory`（控制台输入历史） |
| 历史记录行组 | 列表可删除型 | 搜索历史行共享主体字体、行高、Hover/Active 和右侧删除预留区 | `SearchHistoryPopup.uxml#searchHistoryScroll` -> `.history-dropdown-row > .search-history-entry`（搜索历史回填）<br>`SearchHistoryPopup.uxml#searchHistoryScroll` -> `.history-entry-delete`（删除搜索历史）<br>由 DropdownPopup 创建 |
| 历史记录行组 | 表单可删除型 | 输入历史行共享本组背景、间距和删除规则; 主体只回填, 删除不触发回填 | `SearchHistoryPopup.uxml#searchHistoryScroll` -> `.history-dropdown-row > .search-history-entry`（输入历史回填）<br>`SearchHistoryPopup.uxml#searchHistoryScroll` -> `.history-entry-delete`（删除输入历史）<br>由 DropdownPopup 创建. 原搜索历史表单与搜索历史条目是同一组实例, 不重复登记 |
| 历史清空组 | 文本可禁用型 | 输入/搜索历史共享右下贴边、自然文字宽度和空态禁用 | `SearchHistoryPopup.uxml#clearPopupHistory`（清空当前历史） |
| 宏功能组 | 文本可禁用型 | 共享 macro-action-button 的字体、几何、Hover/Active/Disabled; 新建通常可用 | `GameDevToolMacro.uxml#newMacro`（新建宏）<br>`GameDevToolMacro.uxml#copyMacro`（复制宏）<br>`GameDevToolMacro.uxml#saveMacro`（保存宏）<br>`GameDevToolMacro.uxml#runMacro`（运行宏）<br>`GameDevToolMacro.uxml#stopMacroEditor`（宏编辑停止） |
| 宏自定义组 | 表单可删除型 | 共享行底色、选中反馈、文字前的草稿标记和右侧删除留白 | `GameDevToolMacro.uxml#customMacroList` -> `.macro-library-row .macro-library-button`（自定义宏选择）<br>`GameDevToolMacro.uxml#customMacroList` -> `.macro-library-delete`（删除自定义宏）<br>由 MacroPanel 创建 |
| 宏内置组 | 列表选择型 | 共享宏库主体文字、行高和 Selected; 不显示删除区域 | `GameDevToolMacro.uxml#builtInMacroList` -> `.macro-library-button`（内置宏选择）, 由 MacroPanel 创建 |
| 宏语法导航组 | 列表选择型 | 八种语法共享导航行字号、内边距和选中反馈 | `GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（命令与参数导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（字符串与转义导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（注释导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（循环开始导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（循环结束导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（等待一帧导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（等待秒数导航）<br>`GameDevToolMacro.uxml#macroKeywords` -> `.macro-keyword`（等待命令导航）<br>由 MacroHelp 创建 |
| 宏语法颜色组 | 颜色选择型 | 六色共享色块几何、名称字体和 Selected 边框, 色块保留各自颜色 | `GameDevToolMacro.uxml#macroColor0`（淡蓝）<br>`GameDevToolMacro.uxml#macroColor1`（淡绿）<br>`GameDevToolMacro.uxml#macroColor2`（淡黄）<br>`GameDevToolMacro.uxml#macroColor3`（浅橙）<br>`GameDevToolMacro.uxml#macroColor4`（淡紫）<br>`GameDevToolMacro.uxml#macroColor5`（正文白） |
| 宏颜色重置组 | 文本普通型 | 共享普通动作字形和状态, 不使用色块选中外观 | `GameDevToolMacro.uxml#resetMacroColor`（恢复宏默认颜色） |
| 界面选择组 | 下拉选择型 | 三个入口共享 30 高、字号、当前值与箭头布局和展开反馈 | `GameDevToolOptions.uxml#uiStyle`（UI 风格选择）<br>`GameDevToolOptions.uxml#uiFont`（字体选择）<br>`GameDevToolOptions.uxml#uiLanguage`（语言选择）<br>`GameDevToolOptions.uxml#uiStyleName`（UI 风格当前值）<br>`GameDevToolOptions.uxml#uiFontName`（字体当前值）<br>`GameDevToolOptions.uxml#uiLanguageName`（语言当前值）<br>`GameDevToolOptions.uxml#uiStyle .ui-style-arrow`（UI 风格下拉箭头）<br>`GameDevToolOptions.uxml#uiFont .ui-style-arrow`（字体下拉箭头）<br>`GameDevToolOptions.uxml#uiLanguage .ui-style-arrow`（语言下拉箭头）<br>内部当前值和箭头随所属按钮统一 |
| 快捷键选择组 | 下拉选择型 | 修饰键/主键共享界面选择器风格, 同行显示 | `GameDevToolOptions.uxml#shortcutModifier`（开关键修饰键）<br>`GameDevToolOptions.uxml#shortcutKey`（开关键主键）<br>`GameDevToolOptions.uxml#shortcutModifierName`（修饰键当前值）<br>`GameDevToolOptions.uxml#shortcutKeyName`（主键当前值）<br>`GameDevToolOptions.uxml#shortcutModifier .ui-style-arrow`（修饰键下拉箭头）<br>`GameDevToolOptions.uxml#shortcutKey .ui-style-arrow`（主键下拉箭头）<br>内部当前值和箭头随所属按钮统一 |
| 下拉选项组 | 下拉选项型 | 风格/字体/语言/快捷键候选共享字体、行高、Hover/Active 和当前项反馈 | `SearchHistoryPopup.uxml#searchHistoryScroll` -> `.search-history-entry`（选择器候选项）, 由 DropdownPopup 创建<br>入口为上述两组, 删除和清空区域隐藏 |
| 浮标设置入口组 | Icon开关型 | 使用 moreVertical 图标和 0.65 局部缩放; 常态透明、Hover 反馈, 弹窗打开不持续显示 Selected 底框 | `GameDevTool.uxml#floatingSettingsButton`（浮标三点设置） |
| 浮标快捷宏组 | 文本可禁用型 | 两槽共享 76 x 30、12 号正体、单行省略、运行禁用; 空槽隐藏 | `GameDevTool.uxml#floatingMacroShortcut1`（浮标快捷宏1）<br>`GameDevTool.uxml#floatingMacroShortcut2`（浮标快捷宏2） |
| 浮标快捷清理组 | 文本可禁用型 | 两处共享清空图文和 Disabled 配色; 选项页普通 Button, 弹窗为 12 号/20 高紧凑例外 | `GameDevToolOptions.uxml#floatingClearShortcut1`（选项清空快捷1）<br>`GameDevToolOptions.uxml#floatingClearShortcut2`（选项清空快捷2）<br>`FloatingSettings.uxml#floatingPopupClearShortcut1`（浮标弹窗清空快捷1）<br>`FloatingSettings.uxml#floatingPopupClearShortcut2`（浮标弹窗清空快捷2） |
| 帮助目录组 | 列表选择型 | 共享帮助行字号、层级缩进和选中底色; Selected 加粗例外已登记, 预留完整宽度 | `HelpWindow.uxml#helpNavigation` -> `.help-tree-entry`（帮助功能条目）, 由 HelpNavigation 创建 |
| 右键菜单组 | 菜单项型 | 共享 context-action-menu 行高、Icon 后两个半角空格、Hover 背景/边框/文字 | 原生 `.context-action-menu`（右键置顶）<br>原生 `.context-action-menu`（右键取消置顶）<br>原生 `.context-action-menu`（右键复制）<br>原生 `.context-action-menu`（右键绑定快捷1）<br>原生 `.context-action-menu`（右键绑定快捷2）<br>宿主为命令列表、预设、宏卡片及宏库按钮, 由 ContextMenu/ContextMenu.Shortcuts 创建<br>快捷项仅用于可分配的宏 |

原“宏Tag组”保留为待接入规范: 接入时使用文本页签型并共享命令/预设 Tag 的四态与间距. 当前 MacroGrid.uxml 没有宏 Tag 宿主, MacroGrid 也未创建 TagFilterBar, 不登记不存在的节点或别名.

#### 输入、复选框、折叠和滑条分组

| 控件子类型 / 分组 | 组内风格类型 | 共享风格及明确例外 | 位置与用途别名 |
| --- | --- | --- | --- |
| 文本输入框 / 控制台输入组 | 普通单行型 | 共享单行输入底色、边框、光标/选区, 左侧命令提示与输入区同行 | `GameDevToolConsole.uxml#commandInput`（控制台命令输入） |
| 文本输入框 / 搜索输入组 | 搜索型 | 三处共享搜索底色、边框、焦点、占位字形与历史按钮间距; 命令/预设组保留紧凑字号 | `GameDevToolCheat.uxml#commandSearch`（命令搜索）<br>`GameDevToolCheat.uxml#presetSearch`（预设搜索）<br>`MacroGrid.uxml#macroGridSearch`（宏搜索） |
| 文本输入框 / 命令参数组 | 参数型 | 所有动态参数共享输入几何、标签布局、Focus/Disabled, 标签显示别名或声明名 | `CommandParameter.uxml#parameterInput`（命令参数输入）<br>实例位于 `GameDevToolCheat.uxml#parameterFields`, 由 CheatPanel 创建 |
| 文本输入框 / 宏编辑字段组 | 普通单行型 | 名称/描述共享字体、输入背景、边框和只读/禁用反馈 | `GameDevToolMacro.uxml#macroName`（宏名称输入）<br>`GameDevToolMacro.uxml#macroDescription`（宏描述输入） |
| 文本输入框 / 宏编辑字段组 | 代码多行型 | 共享本组输入配色, 独立保留 8 padding、无内层叠框、原生透明文字与测量对齐的光标/选区 | `GameDevToolMacro.uxml#macroBody`（宏正文输入）, 高亮见独立文本组 |
| 整数输入框 / 控制台容量组 | 容量设置型 | 两项共享整数输入几何、边框、焦点和字段标签风格 | `GameDevToolOptions.uxml#commandQueryCacheCapacity`（命令查询缓存容量）<br>`GameDevToolOptions.uxml#alternativeCommandCount`（命令查询上限） |
| 复选框 / 快捷键行为组 | 文字复选框型 | 共享原生勾选框几何、Checked 颜色、标签正体与禁用反馈 | `GameDevToolOptions.uxml#minimizeOnShortcut`（开关键最小化开关） |
| 复选框 / 控制台设置开关组 | 文字复选框型 | 五项共享勾选标记、标签字体、行高和全部开关状态 | `GameDevToolOptions.uxml#consoleShowLogIcons`（设置日志图标）<br>`GameDevToolOptions.uxml#consoleShowTimestamps`（设置时间戳）<br>`GameDevToolOptions.uxml#consoleCollapseLogs`（设置折叠日志）<br>`GameDevToolOptions.uxml#recordFailedCommand`（记录失败命令）<br>`GameDevToolOptions.uxml#outputVmExceptionStack`（输出解析错误调用栈） |
| 复选框 / 浮标显示设置组 | 文字复选框型 | 日志开关共享 22 x 22 勾选区、同行标签和 Checked/Disabled 配色 | `GameDevToolOptions.uxml#floatingShowLogs`（选项浮标日志开关）<br>`FloatingSettings.uxml#floatingPopupShowLogs`（浮标弹窗日志开关） |
| 复选框 / 浮标显示设置组 | 文字复选框型 | 监控四项共享本组勾选区、字形和配色; 弹窗两列排列, 选项页沿设置行排列 | `GameDevToolOptions.uxml#floatingRealtimeFps`（选项实时 FPS）<br>`GameDevToolOptions.uxml#floatingAverageFps`（选项平均 FPS）<br>`GameDevToolOptions.uxml#floatingLowFps`（选项 1% Low）<br>`GameDevToolOptions.uxml#floatingFrameTimeGraphToggle`（选项帧耗时曲线）<br>`FloatingMonitorSettings.uxml#floatingRealtimeFps`（弹窗实时 FPS）<br>`FloatingMonitorSettings.uxml#floatingAverageFps`（弹窗平均 FPS）<br>`FloatingMonitorSettings.uxml#floatingLowFps`（弹窗 1% Low）<br>`FloatingMonitorSettings.uxml#floatingFrameTimeGraphToggle`（弹窗帧耗时曲线）, 由 `FloatingSettings.uxml#floatingMonitorSettings` 引用 |
| 折叠标题 / 宏分组标题组 | 宏分组型 | 自定义/内置共享标题字形、箭头、命中行和开合状态 | `GameDevToolMacro.uxml Foldout > #customMacroList`（宏自定义折叠标题）<br>`GameDevToolMacro.uxml Foldout > #builtInMacroList`（宏内置折叠标题）<br>定位两个列表各自的父 Foldout |
| 折叠标题 / 帮助目录分组 | 帮助目录型 | 共享标题字形、展开箭头、Hover/Focus, 按层级保留缩进 | `HelpWindow.uxml#helpNavigation` -> `.help-tree-branch`（帮助分组/主题标题）, 其中 `.help-tree-group` 为顶层, 由 HelpNavigation 创建 |
| 连续数值滑条 / 界面数值设置组 | 透明度型 | 共享轨道、滑块、Focus/Dragging/Disabled 和上下标签布局 | `GameDevToolOptions.uxml#panelOpacity`（整体透明度） |
| 连续数值滑条 / 界面数值设置组 | 灵敏度型 | 与本组共享轨道和状态, 数值标签保留两位小数 | `GameDevToolOptions.uxml#wheelScrollSensitivity`（滚轮灵敏度） |
| 离散数值滑条 / 控制台字号组 | 字号型 | 共享滑条状态, 七刻度、默认中刻度加长, 隐藏标签和普通 Tooltip | `GameDevToolConsole.uxml#consoleFontSize`（日志与堆栈字号） |
| 离散数值滑条 / 卡片尺寸组 | 卡片尺寸型 | 两处共享滑条几何、吸附、刻度和尺寸档位的解释 | `GameDevToolCheat.uxml#presetButtonSize`（预设卡片尺寸）<br>`MacroGrid.uxml#macroButtonSize`（宏卡片尺寸） |
| 离散数值滑条 / 日志预览数量组 | 数量型 | 共享吸附与预览数量配置, 就地工具栏标签为 12 号紧凑例外 | `GameDevToolCheat.uxml#cheatLogLineCount`（作弊器预览行数）<br>`GameDevToolOptions.uxml#cheatPreviewLogLines`（选项预览行数） |
| 离散数值滑条 / 浮标数值设置组 | 数量型 | 两处共享标签布局、滑条状态、日志条数档位和日志关闭时的禁用规则 | `GameDevToolOptions.uxml#floatingLogLines`（选项浮标日志条数）<br>`FloatingSettings.uxml#floatingPopupLogLines`（弹窗浮标日志条数） |
| 离散数值滑条 / 浮标数值设置组 | 百分比型 | 日志背景/文字共享滑条与百分比格式, 两个透明度独立保存 | `GameDevToolOptions.uxml#floatingBackgroundOpacity`（选项日志背景透明度）<br>`GameDevToolOptions.uxml#floatingTextOpacity`（选项日志文字透明度）<br>`FloatingSettings.uxml#floatingPopupBackgroundOpacity`（弹窗日志背景透明度）<br>`FloatingSettings.uxml#floatingPopupTextOpacity`（弹窗日志文字透明度） |
| 离散数值滑条 / 浮标数值设置组 | 百分比型 | 监控背景共享本组滑条状态和百分比格式, 不随日志开关禁用 | `GameDevToolOptions.uxml#floatingMonitorBackgroundOpacity`（选项监控背景透明度）<br>`FloatingMonitorSettings.uxml#floatingMonitorBackgroundOpacity`（弹窗监控背景透明度） |
| 离散数值滑条 / 浮标数值设置组 | 曲线基准型 | 两处共享基准档位、轨道/滑块/刻度和数值标签 | `GameDevToolOptions.uxml#floatingFrameTimeBaseline`（选项曲线基准）<br>`FloatingMonitorSettings.uxml#floatingFrameTimeBaseline`（弹窗曲线基准） |

#### 列表、滚动、分页及图形交互分组

| 控件子类型 / 分组 | 组内风格类型 | 共享风格及明确例外 | 位置与用途别名 |
| --- | --- | --- | --- |
| 列表 / 命令列表容器组 | 命令选择型 | 共享有界视口、46 高虚拟行和选择状态, 行内按钮沿用命令列表按钮组 | `GameDevToolCheat.uxml#commandList`（命令列表） |
| 列表 / 补全候选组 | 补全候选型 | 共享候选字体、行距、Hover/Selected 和隐藏规则 | `GameDevToolConsole.uxml#suggestionList`（命令补全列表）<br>`ListItem.uxml#itemText`（补全候选正文, 位于补全列表内） |
| 列表 / 日志行组 | 日志选择型 | 共享日志行选中反馈、类型图标和折叠计数位置, 正文换行高度按测量 | `GameDevToolConsole.uxml#outputList` -> `.console-log-row`（日志选择行）, 由 ConsoleViewport 创建<br>正文使用 `ListItem.uxml#itemText`（日志正文） |
| 滚动容器 / 控制台滚动组 | 纵向型 | 共享视口底色、边框、滚动条状态, 日志与堆栈分别保存阅读位置 | `GameDevToolConsole.uxml#outputList`（日志滚动区）<br>`GameDevToolConsole.uxml#consoleStackScroll`（堆栈滚动区） |
| 滚动容器 / 作弊器内容滚动组 | 纵向型 | 共享右栏有界视口、内容最小尺寸和滚动反馈 | `GameDevToolCheat.uxml#presetScroll`（预设滚动区）<br>`GameDevToolCheat.uxml .details-scroll`（命令参数滚动区）<br>`MacroGrid.uxml#macroGridScroll`（宏网格滚动区） |
| 滚动容器 / 宏工作区滚动组 | 纵向型 | 共享滚动条、内容底色和视口约束, 各区域保留独立滚动值 | `GameDevToolMacro.uxml .macro-library-scroll`（宏库滚动区）<br>`GameDevToolMacro.uxml .macro-diagnostics-scroll`（诊断滚动区）<br>`GameDevToolMacro.uxml .macro-keywords-scroll`（语法导航滚动区）<br>`GameDevToolMacro.uxml#macroHelpDetailsScroll`（语法说明滚动区） |
| 滚动容器 / 宏工作区滚动组 | 横向型 | 共享本组滚动条, 窄窗口仍维持三栏 | `GameDevToolMacro.uxml#macroColumnsScroll`（宏三栏横向滚动区） |
| 滚动容器 / 宏工作区滚动组 | 代码单滚动型 | 共享滚动条配色, 唯一有效 ScrollView, 原生内部滚动条隐藏 | `GameDevToolMacro.uxml#macroSourceScroll`（宏代码滚动区） |
| 滚动容器 / 设置与弹窗滚动组 | 纵向型 | 共享滚动条配色和有界视口, 不共享业务滚动位置 | `GameDevToolOptions.uxml#optionsScroll`（选项滚动区）<br>`HelpWindow.uxml#helpNavigation`（帮助目录滚动区）<br>`SearchHistoryPopup.uxml#searchHistoryScroll`（历史/选项下拉滚动区） |
| 滚动条 / 公共滚动条组 | 纵向型 | 共享 track/thumb/border 的 Normal、Hover、Focus、Dragging、Disabled, 垂直轨道宽 16 | 上述 ScrollView 及 ListView 的原生纵向滚动条（公共纵向滚动条）, 隐藏时不额外创建替代滚动条 |
| 滚动条 / 公共滚动条组 | 横向型 | 共享本组全部状态配色, 水平轨道高 16, 只改变几何方向 | 上述 ScrollView 及 ListView 的原生横向滚动条（公共横向滚动条）, 隐藏时不额外创建替代滚动条 |
| 分页器 / 公共分页器组 | 普通分页型 | 共享页码、输入字号 16、按钮、间距和禁用逻辑 | `GameDevToolCheat.uxml#presetPager`（预设分页器）<br>`MacroGrid.uxml#macroPager`（宏网格分页器）<br>`SearchHistoryPopup.uxml#searchHistoryPopup` -> `#tagOverflowPager`（更多 Tag 分页器）, 由 TagOverflowPopup 创建 |
| 分页器 / 公共分页器组 | 帮助分页型 | 共享本组外观和容量测量, 保留 submitWithEnter: false | `HelpWindow.uxml#helpPager`（帮助分页器） |
| 文本输入框 / 分页跳转输入组 | 页码单行型 | 各分页宿主共享数字输入、居中 16 号正体、Focus/Disabled | 上述分页宿主 -> `#pageJumpInput`（分页跳转页码）, 由 Pager 创建 |
| 内容图片 / 业务图片组 | 预设图片型 | 共享等比适配和有图/无图规则, 保留卡片图片槽位尺寸 | `PresetButton.uxml#presetIcon`（预设配图） |
| 内容图片 / 业务图片组 | 详情图片型 | 与本组共享等比适配和无图隐藏, 保留详情图片槽位尺寸 | `CommandDetails.uxml#hoverDetailIcon`（悬停详情配图） |
| 状态图标 / 置顶标记组 | 置顶标记型 | 共享图钉、标记框和隐藏规则, 宏卡片内图钉保留 14 号行内图标例外 | `CommandButton.uxml#commandPinned`（命令置顶标记）<br>`MacroButton.uxml#macroPinned`（宏置顶标记） |
| 拖动控件 / 置顶拖动组 | 置顶手柄型 | 共享 dragHandle、24 图标框、Hover/Dragging 和预览, 仅置顶项接收拖动 | `CommandButton.uxml#commandDragHandle`（命令排序手柄）<br>`MacroButton.uxml#macroDragHandle`（宏排序手柄）<br>`PinnedDragPreview.uxml .pinned-drag-preview-icon`（排序预览图案） |
| 交互区域 / 窗口操作组 | 窗口移动型 | 标题区域共享拖动反馈, 标题双击恢复居中 | `GameDevTool.uxml#windowHeader`（主窗口标题拖动区） |
| 交互区域 / 窗口操作组 | 窗口缩放型 | 共享本组预览/提交反馈, 24 x 24 命中区, 子图片不接收指针 | `GameDevTool.uxml#windowResizeHandle`（窗口缩放角）<br>`GameDevTool.uxml#windowResizePreview`（窗口缩放预览）<br>`GameDevTool.uxml#windowResizeImage`（缩放角图案） |
| 交互区域 / 浮标操作组 | 浮标移动型 | 共享 76 x 56 命中区、Hover、Dragging、Docked, 与右上设置按钮分开命中 | `GameDevTool.uxml#floatingTool`（工具浮标） |
| 交互区域 / 帮助弹层组 | 弹层关闭型 | 共享弹层遮罩、输入隔离和对话框边界; 只有背景空白点击关闭 | `HelpWindow.uxml#helpBackdrop`（帮助外部关闭区域） |
| 交互区域 / 帮助弹层组 | 窗口移动型 | 共享本组输入隔离和对话框边界, 标题接收拖动且不触发外部关闭 | `HelpWindow.uxml#helpHeader`（帮助标题拖动区） |
| 监控绘图区 / 浮标监控组 | 帧耗时曲线型 | 共享曲线、基准线、峰值和刻度规则, 只读且不接收输入 | `GameDevTool.uxml#floatingFrameTimeGraph`（浮标帧耗时曲线） |
| 状态图标 / 浮标标识组 | 浮标标识型 | 共享无图片时的徽章图案与前缀, 不接收指针 | `GameDevTool.uxml .floating-badge-prefix`（浮标前缀）<br>`GameDevTool.uxml .floating-badge-frame`（浮标默认徽章框）<br>`GameDevTool.uxml .floating-badge-mark-a`（浮标默认徽章图案 A）<br>`GameDevTool.uxml .floating-badge-mark-b`（浮标默认徽章图案 B） |
| 装饰与表面 / 公共纹理组 | 表面型 | 共享 SurfaceTexture 槽位、平铺、透明度及无图回退 | `GameDevTool.uxml#window .texture-surface`（主窗口表面）<br>`GameDevTool.uxml#floatingSettings .texture-surface`（浮标设置表面）<br>`HelpWindow.uxml .texture-surface`（帮助窗口表面）<br>`SearchHistoryPopup.uxml .texture-surface`（历史/选项弹层表面） |
| 装饰与表面 / 公共纹理组 | 边框型 | 与本组共享纹理/透明度入口, 边框使用 WindowFrame 九宫格和统一切片 | `GameDevTool.uxml#window .texture-frame`（主窗口边框）<br>`GameDevTool.uxml#commandHoverDetails .texture-frame`（悬停详情边框）<br>`GameDevTool.uxml#floatingSettings .texture-frame`（浮标设置边框）<br>`HelpWindow.uxml .texture-frame`（帮助窗口边框）<br>`SearchHistoryPopup.uxml .texture-frame`（历史/选项弹层边框） |
| 装饰与表面 / 公共纹理组 | 标题型 | 与本组共享纹理/透明度入口, 标题纹样平铺与单张装饰使用同一公共槽位 | `GameDevTool.uxml .window-header-pattern`（主窗口标题装饰）<br>`HelpWindow.uxml .window-header-pattern`（帮助窗口标题装饰） |
| 装饰与表面 / 公共纹理组 | 徽章型 | 与本组共享纹理/透明度入口, 徽章等比适配并按 Normal/Hover/Docked 染色 | `GameDevTool.uxml .texture-floating-badge`（浮标徽章图片） |
| 装饰与表面 / 公共纹理组 | 缩放图案型 | 与本组共享纹理/透明度入口, 缩放图案填满握柄但不接收输入 | `GameDevTool.uxml#windowResizeImage`（缩放图片） |

#### 独立文本分组

表内同组文本先共享字体、正斜体和颜色语义, 再按文本风格类型共享字号、字重、对齐、换行与状态. 字段标签按“独立设置行标签”与“原生字段标签”定位; 按钮内的当前值、箭头和名称已在按钮组登记, 不出现在本表.

| 分组 | 组内文本风格类型 | 共享风格及明确例外 | 位置与用途别名 |
| --- | --- | --- | --- |
| 窗口标题文本组 | 窗口标题型 | 共享标题色、18 号加粗正体、单行省略, 紧凑窗口 13 | `GameDevTool.uxml#windowTitle`（主窗口标题） |
| 设置标题文本组 | 设置分区标题型 | 五个标题共享 18 号加粗正体、标题色和分隔间距 | `GameDevToolOptions.uxml#interfaceSettingsTitle`（界面设置标题）<br>`GameDevToolOptions.uxml#toolSettingsTitle`（工具设置标题）<br>`GameDevToolOptions.uxml#consoleSettingsTitle`（控制台设置标题）<br>`GameDevToolOptions.uxml#cheatSettingsTitle`（作弊器设置标题）<br>`GameDevToolOptions.uxml#floatingSettingsTitle`（浮标设置标题） |
| 区域标题文本组 | 普通分区标题型 | 共享 15 号加粗正体和标题色, 有 wrap 的语法详情标题允许换行 | `GameDevToolConsole.uxml .section-title` 中 `ui.Console.label18.text`（日志堆栈标题）<br>`GameDevToolMacro.uxml .section-title` 中 `ui.Macro.label1.text`（宏库标题）<br>`GameDevToolMacro.uxml .section-title` 中 `ui.Macro.label21.text`（语法关键字标题）<br>`GameDevToolMacro.uxml .section-title` 中 `ui.Macro.label24.text`（语法颜色标题）<br>`GameDevToolMacro.uxml#macroHelpTitle`（语法详情标题）<br>`FloatingSettings.uxml .section-title`（浮标设置标题）<br>`HelpWindow.uxml .dialog-title`（帮助窗口标题）<br>`CommandDetails.uxml#hoverDetailsTitle`（悬停详情标题） |
| 当前内容文本组 | 当前内容标题型 | 共享 16 号正体、单行和标题层级 | `GameDevToolCheat.uxml#commandDescription`（当前命令/宏区域标题） |
| 当前内容文本组 | 名称强调型 | 与本组共享内容标题色, 详情名称使用 15 号加粗正体并可换行 | `CommandDetails.uxml#hoverDetailName`（悬停对象名称） |
| 字段标签文本组 | 字段标签型 | 共享 15 号正体、标签色和输入对齐; 作弊器行数标签为 12 号紧凑例外 | `GameDevToolOptions.uxml .unity-base-field__label` 中 `ui.Options.label5.text`（UI 风格字段标签）<br>`GameDevToolOptions.uxml .unity-base-field__label` 中 `ui.Options.label9.text`（字体字段标签）<br>`GameDevToolOptions.uxml .unity-base-field__label` 中 `options.language`（语言字段标签）<br>`GameDevToolOptions.uxml#shortcutSettingLabel`（开关键标签）<br>`GameDevToolOptions.uxml#floatingShortcutActionsLabel`（选项快捷设置标签）<br>`FloatingSettings.uxml#floatingPopupShortcutActionsLabel`（弹窗快捷设置标签）<br>TextField/IntegerField/Toggle/Slider/SnappingSliderInt 的原生字段标签按对应控件位置定位: 参数名、宏名称/描述、容量、显示开关、数值设置标签<br>`GameDevToolConsole.uxml .console-stack-caption`（堆栈正文标签） |
| 说明文本组 | 辅助说明型 | 共享 muted、13 号正体, 有界区域按测量换行 | `GameDevToolCheat.uxml .parameter-hint`（参数语法说明）<br>`MacroGrid.uxml .muted.wrap` 中 `ui.MacroGrid.label1.text`（宏网格操作说明）<br>`CommandDetails.uxml#hoverDetailKind`（悬停对象类型/未选中提示） |
| 说明文本组 | 辅助说明型 | 共享本组 muted 和正体, 工具栏提示保持单行省略 | `GameDevToolConsole.uxml#consoleInputHint`（控制台输入操作提示） |
| 说明文本组 | 设置说明型 | 与本组共享 muted 和正体, 设置区使用 12 号并保留段落间距 | `GameDevToolOptions.uxml .settings-section-hint` 中 `ui.Options.label4.text`（界面即时生效说明）<br>`GameDevToolOptions.uxml .settings-section-hint` 中 `options.tool.hint`（开关键行为说明）<br>`GameDevToolOptions.uxml .settings-section-hint` 中 `ui.Options.label18.text`（控制台即时生效说明） |
| 正文文本组 | 正文型 | 共享 15 号正体、左上对齐和实测换行, 字段描述保留原换行 | `CommandDetails.uxml#hoverDetailBody`（悬停详情正文）<br>`GameDevToolMacro.uxml#macroHelpDescription`（宏语法说明正文）<br>`HelpWindow.uxml#helpBody`（帮助正文） |
| 状态文本组 | 状态提示型 | 共享 13 号正体、状态色和换行, 不随运行状态加粗或斜体 | `GameDevToolCheat.uxml#cheatStatus`（命令加载/提交状态）<br>`GameDevToolMacro.uxml#macroEditorStatus`（宏编辑运行/草稿状态）<br>`MacroGrid.uxml#macroGridStatus`（宏网格运行状态） |
| 状态文本组 | 状态提示型 | 与本组共享字形和弱提示色, 加载状态不抢占正文样式 | `HelpWindow.uxml .help-pagination-status`（帮助页码计算状态） |
| 诊断文本组 | 诊断正文型 | 共享 15 号正体、保留换行和错误/警告语义色 | `GameDevToolMacro.uxml#macroDiagnostics`（宏校验诊断）<br>`GameDevTool.uxml#macroPage` -> `.macro-initialization-error`（宏编辑初始化失败说明）, 由 View.Macro 创建 |
| 元数据文本组 | 元数据型 | 共享 12 号正体、时间/类型/次数分隔格式和换行 | `GameDevToolConsole.uxml#consoleLogMetadata`（选中日志元数据） |
| 计数文本组 | 计数标题型 | 共享 15 号加粗正体、标题色和单行数量格式 | `GameDevToolConsole.uxml#consoleTitle`（日志接收计数）<br>`GameDevToolCheat.uxml#commandCount`（命令数量/加载计数） |
| 计数文本组 | 页码计数型 | 与本组共享数字清晰度, 页码使用 12 号正体、muted、居中 | 各分页宿主 -> `#pageInfo`（当前页/总页数）, 由 Pager 创建 |
| 代码文本组 | 代码正文型 | 共享 15 号正体、原始空格/换行和语法色, 不随语法设置字重或斜体 | `GameDevToolMacro.uxml#macroBody` -> `#macroHighlight`（宏代码高亮正文）, 由 MacroHighlight 创建<br>`GameDevToolMacro.uxml#macroHelpExample`（宏语法示例） |
| 代码文本组 | 代码行号型 | 共享本组字号、正体和逐行测量, 行号右对齐 | `GameDevToolMacro.uxml#macroLineNumbers`（宏代码行号） |
| 日志文本组 | 日志正文型 | 日志/堆栈共享 consoleFontSize、正体和选区规则, 保留各自类型语义色 | `ListItem.uxml#itemText` 在 `GameDevToolConsole.uxml#outputList` 内（控制台日志正文）<br>`GameDevToolConsole.uxml#consoleLogStack` -> `.console-stack-text`（日志堆栈正文/无堆栈说明）, 由 ConsoleDetails 创建 |
| 日志文本组 | 日志预览型 | 与本组共享日志语义色, 两处预览固定 12 号正体和单行省略; 浮标透明度独立 | `GameDevToolCheat.uxml#cheatLatestLog0`（作弊器最新日志1）<br>`GameDevToolCheat.uxml#cheatLatestLog1`（作弊器最新日志2）<br>`GameDevToolCheat.uxml#cheatLatestLog2`（作弊器最新日志3）<br>`FloatingLog.uxml#floatingLogText`（浮标日志预览）<br>浮标日志实例位于 `GameDevTool.uxml#floatingPreviewLines` |
| 日志文本组 | 元数据型 | 共享日志计数的正体和弱化色, 图标不作为文本处理 | `GameDevToolConsole.uxml#outputList` -> `.console-log-count`（折叠日志次数）, 由 ConsoleViewport 创建 |
| 补全文本组 | 正文型 | 共享 15 号正体, 保留候选单行和所属列表的 Selected 对比度 | `ListItem.uxml#itemText` 在 `GameDevToolConsole.uxml#suggestionList` 内（补全候选正文） |
| 空态文本组 | 空态说明型 | 共享 muted、13 号正体和容器内边距, 不显示按钮反馈 | `GameDevToolCheat.uxml#presetEmpty`（无匹配预设）<br>`SearchHistoryPopup.uxml#searchHistoryScroll` -> `.search-history-empty`（无输入历史/无搜索历史/无选项）, 由 DropdownPopup 创建<br>日志“暂无日志”仍归日志预览型 |
| 帮助标题文本组 | 帮助路径型 | 共享 muted、13 号正体、单行省略 | `HelpWindow.uxml#helpAreaTitle`（帮助所属分区） |
| 帮助标题文本组 | 帮助功能标题型 | 与本组共享帮助标题层级, 功能标题使用 18 号正体并可换行 | `HelpWindow.uxml#helpFeatureTitle`（当前帮助功能标题） |
| 页脚文本组 | 页脚信息型 | 共享 muted、13 号正体、单行, 紧凑窗口统一 11 | `GameDevTool.uxml#shortcutHint`（窗口快捷键提示）<br>`GameDevTool.uxml#version`（工具版本） |
| 搜索占位文本组 | 搜索占位型 | 三处共享正体、占位色和指针穿透, 命令/预设组 12 号, 宏搜索 15 号 | `GameDevToolCheat.uxml#commandSearch` -> `.search-placeholder`（命令搜索占位）<br>`GameDevToolCheat.uxml#presetSearch` -> `.search-placeholder`（预设搜索占位）<br>`MacroGrid.uxml#macroGridSearch` -> `.search-placeholder`（宏搜索占位）<br>由 SearchField 创建 |
| 浮标文本组 | 浮标标识型 | 共享 14 号加粗正体和居中, 素材徽章显示时按公共规则隐藏 | `GameDevTool.uxml .floating-icon`（浮标 DEV 标识） |
| 浮标监控文本组 | 监控标签与数值型 | FPS/AVG/LOW 和数值共享 12 号正体、单行及数值更新格式 | `GameDevTool.uxml .floating-fps-title` 中 FPS（实时 FPS 标签）<br>`GameDevTool.uxml .floating-fps-title` 中 AVG（平均 FPS 标签）<br>`GameDevTool.uxml .floating-fps-title` 中 LOW（低帧 FPS 标签）<br>`GameDevTool.uxml#floatingRealtimeValue`（实时 FPS 数值）<br>`GameDevTool.uxml#floatingAverageValue`（平均 FPS 数值）<br>`GameDevTool.uxml#floatingLowValue`（1% Low 数值） |
| 浮标监控文本组 | 曲线刻度型 | 与本组共享监控颜色语义, 刻度独立 10 号正体、右上定位 | `GameDevTool.uxml#floatingFrameTimeScale`（帧耗时曲线刻度） |
| 快捷覆盖文本组 | 快捷覆盖提示型 | 共享 15 号正体、覆盖宏名格式、实测换行和指针穿透 | `MacroShortcutHint.uxml#macroShortcutHintText`（快捷槽覆盖说明） |
| 拖动预览文本组 | 拖动名称型 | 共享 15 号正体、单行省略和图文间距, 不继承拖动图案的加粗 | `PinnedDragPreview.uxml#pinnedDragPreviewName`（置顶排序预览名称） |

扩展控件或文本时, 先复用已有分组和风格类型; 确需新增时, 同时补齐状态/字形约定、组内共享属性、UI 文件位置和用途别名. 包内 DefaultResources 与开发工程运行资源按资源同步规则维护; 本 Markdown 仅保留在包内. 规范调整与运行时实现修改分别记录验证范围, 不将文件定位检查当作布局或状态的运行验证.

## 风格可以变更什么

| 范围 | 允许的入口 | 保持统一的部分 |
| --- | --- | --- |
| 配色 | --dev-background / surface / input / border / text / muted / accent, 各公共状态颜色 | 功能、状态含义和文字可读性 |
| 表面 | 背景图、边框颜色、圆角、公共装饰槽位 | 层级、命中区、控件高度、边框厚度和间距 |
| 字体 | Style.fonts 或宿主 RegisterFont, Options 独立选择 | 公共字号角色、测量和省略流程; 风格不强制替换用户字体 |
| 语言 | Style.languages 和语言包, Options 独立选择 | 模板节点、命令名、用户输入及业务数据 |
| Icon | Icon/风格目录下覆盖同名图片, 缺失回退 Shared | 图标文件键、控件框、原始比例和图文布局算法 |
| UI 纹理 | UIStyle/风格目录下六种规范素材, 只在 UITextures.uss 配置公共字段 | 公共装饰槽位、窗口和按钮的实际点击区域 |
| 布局与缩放 | 仅修改公共模板、Layout / Controls 和对应 C# | 每套风格不建立另一份模板、PanelSettings、分页或分辨率分支 |

风格文件不覆盖 --control-height 等控件几何变量, 不设置独立 PanelSettings、DPI 或字体资源, 不改变页面比例、滚动策略、控件排序和数据绑定. 纹理仅配置规范开放的 --texture-* 参数. 不使用 Unity 2022.3 不支持的网页 CSS 属性, 如 gap、z-index、伪元素、渐变和阴影. 标题花纹渐隐由公共 HeaderPattern 绘制.

新增风格在 Style.asset.uiStyles 手动登记 name 和完整路径, 如 UIStyle/Cyberpunk. RequestUIStyle 接收路径, 不接收主题短名. 验证时读取 Factory.ActiveUIStyle, 不把请求参数当作实际生效值. 有效保存选择优先, 否则依配置顺序选择可加载项, 不硬编码默认主题.

## 字体

- Style.fonts 记录展示名称与相对工具资源根目录的路径, 例如 Font/MapleMono-NF-CN-Medium. 展示名称不参与本地化.
- 字体由 Factory 统一加载和应用, 主题、菜单、浮层和图文测量使用同一份已提交字体. 切换字体不重建窗口、模板或池项.
- 初次使用列表中首个可用字体, 有效保存选择优先; 全部不可用时使用 UI Toolkit 默认字体. 不为某个主题指定另一个强制字体.
- 宿主通过 GameDevToolsController.RegisterFont(name, font) 注册外部字体, 配置以 external: 键保存. 已保存字体稍后注册时可以恢复, 不覆盖用户当前的其他有效选择.
- 换行、省略、光标、语法高亮和帮助分页使用 FontMetrics、TextDisplay 及统一图文测量. 不以字符数量或显示器 DPI 猜测文本宽高.
- 保留字体许可与 Notices 目录, 字体替换不能删除第三方许可说明.

## 本地化

Style.languages 手动维护 code、name、path. 路径如 Localization/zh, 每个语言目录包含 ui.json、macro.json、help.json. 语言包采用相同的 entries 结构:

```json
{
  "entries": [
    { "key": "ui.sample.label", "value": "示例" },
    { "key": "ui.sample.count", "value": "数量: {count}" },
    { "key": "icon.pin", "value": "pin" },
    { "key": "ui.sample.pin", "value": "{icon.pin} 置顶" }
  ]
}
```

- 固定工具文案使用 @loc:键, 动态文案使用 Localization 的稳定键和占位符. 数字和动态名称作为参数传入, 不拼接另一份不可翻译句子.
- 首个可加载语言包作为缺词回退. 修改文案同步维护现有语言, 不把缺词变成布局或控制流分支.
- 不翻译命令原文、日志、堆栈、宏正文、参数值和用户输入. 保留的宏快捷方式原生 tooltip 使用纯文本, 不把 Icon 标记直接交给原生文字渲染.
- 新模板通过 Factory.InstantiateTemplate 接入 LocalizedBindings. 本地化后的文字发生变化时, 继续经过统一字体和图文测量流程.
- 右键菜单的置顶、取消置顶、复制继续使用稳定键 ui.ContextMenu.Show.2、ui.ContextMenu.Show、ui.ContextMenu.Show.3, 同时维护 zh/ui.json 和 en/ui.json. 两种语言均将 Icon 标记与译文放在同一条文案中, 图标后使用两个半角空格作为间隔, 不在 C# 硬编码图标或拼接译文. 打开菜单时读取当前语言.

控制台输入提示右侧的字号滑块复用 `SnappingSliderInt` 和设置页 `dev-horizontal-slider` 样式. 范围由 Config 的 `MIN_CONSOLE_FONT_SIZE` / `MAX_CONSOLE_FONT_SIZE` 定义, 默认 `DEFAULT_CONSOLE_FONT_SIZE=15`, 当前范围 12–18、步长 1, 默认位于中点; 七条刻度中的较长中间刻度表示默认值. 仅调整日志正文与堆栈正文, 不放大整套 UI 或图标. 修改时保留日志筛选、选中项和阅读锚点, 池项与测量行同步字号后按原有预算重排. 设置保存在 `settings.consoleFontSize`, 停止拖动后合并保存, 离开控制台或关闭工具时立即保存; 旧存档缺少字段时使用默认值, 越界数值载入时约束到范围内.

字号滑条只显示滑条与刻度, 不显示常驻标题或悬浮提示. 普通控件不设置悬浮提示; 保留左侧命令/预设/宏悬停详情, 宏快捷槽覆盖提示及宏快捷方式相关提示.

## Icon 图文混排

Icon 表示可插入工具文案的语义图标. 文件名只使用英文字母、数字、下划线和连字符, 区分大小写. 语言包中的 icon.* 值是文件键, 不是图片路径或翻译.

命令、预设和宏网格的搜索历史入口使用 icon.searchHistory, 图形为历史列表和放大镜; 控制台日志筛选与日志行继续使用 icon.log. Shared、Terminal、Cyberpunk、CelShaded 均提供独立的 searchHistory.png, zh 和 en 的图标登记及帮助说明同步维护.

置顶后的命令和宏拖动手柄及拖动预览使用 icon.dragHandle; 浮标设置按钮使用 icon.moreVertical. 稳定的 ui.* 文案键通过 {icon.dragHandle} 和 {icon.moreVertical} 引用图标, zh 和 en 同步登记. 手柄和预览使用 icon-indicator 的 24 x 24 图标框, 浮标设置使用 icon-control 的 32 x 30 按钮和 24 x 24 图标框, 在浮标内按 0.65 的局部比例缩小显示, 隐藏常态边框并保持右上对齐和悬停反馈.

例如主题 UIStyle/Terminal 的 pin 查找顺序是 Icon/Terminal/pin.png、Icon/Shared/pin.png, 均缺失时显示 pin 文本. 不跨主题借图.

| 模式与使用场景 | 源图规格 | 1080p 逻辑显示尺寸 | 比例适配规则 |
| --- | --- | --- | --- |
| Inline: 正文、标题、Foldout、混合图文和装饰标记 | 64 x 64px 透明 PNG | 跟随当前逻辑字号, 1em 方框; 例如字号 15 时为 15 x 15 | 保持图标原比例适配方框, 与文字共同参与整体面板缩放 |
| Control: 纯图标按钮、Toggle 文本、明确的独立图标控件 | 64 x 64px 透明 PNG | 固定 24 x 24 图标框; 纯图标按钮外框为 32 x 30 | 保持图标原比例适配图标框, 不按源图的 64px 直接显示 |
| Auto: 动态文字的一般入口 | 64 x 64px 透明 PNG | 按识别结果使用上述 Inline 或 Control 尺寸 | 单图标 Button / Toggle 识别为 Control, 其余按 Inline |

动态文案使用 MixedText.SetText, 不把内部的图标 token 直接写入原生 text. 需要取得原文时使用 MixedText.GetText. Foldout 使用 SetFoldoutText, 保持 Inline. 输入框内容不解析为 Icon.

现有纯 Icon Button / Toggle 在 UXML 中显式添加 icon-button, 分页按钮在创建时添加同一角色, 不通过文案检测决定底框行为. 常态只显示 Icon, 背景和四边框透明; 悬停时显示主题底框, 激活的 Toggle 使用 :checked、筛选和弹层入口使用 selected 持续高亮. 失去悬停且未激活时恢复透明, 仅获焦不保留底框. 保留边框宽度和命中区, 避免状态切换时位移; 浮标设置入口保留原有 0.65 缩放的紧凑样式, 常态无边框, 悬停沿用主题反馈; 不加入 icon-button 状态角色, 不随弹窗打开持续高亮.

纯 Icon 状态统一在 `UIStyle/Shared/Controls.uss` 定义, 仅作用于显式 `icon-button` 角色. 普通按钮使用悬停、按下两种反馈; 开关按钮额外使用激活状态. 优先级为按下 > 激活 > 悬停 > 透明常态, 已激活时悬停保持激活底色, 按下使用独立配色, 松开恢复实际状态. 禁用时不响应状态配色. 不按控件类型、页面或帮助/分页入口另设状态底色; 浮标设置入口沿用前述紧凑样式例外.

主页签 `side-tab`、作弊器的 `tag-filter-button` 与 `command-button` 在同一公共表中统一为普通、悬浮、选中、按下四态, 包括预设区及溢出菜单中的 Tag 和固定宏入口. 普通态使用主题 `--dev-surface` / `--dev-border` / `--dev-text`, 其余三态复用下表的主题配色. 优先级为按下 > 选中 > 悬浮 > 普通; 选中后悬浮保持选中配色, 松开恢复实际选中状态. 四种底色互不相同, 同一状态在各类按钮之间保持一致; 禁用时不响应状态配色, 状态切换不改变几何或产生位移. 主页签各状态保持相同边框宽度, 避免选中后文字偏移.

每套主题的 `GameDevToolUIStyles.uss` 顶部 `:root` 统一配置以下字段; Shared 的 `GameDevToolLayout.uss` 提供缺省值. 更改一组变量即可同时更新清单内所有按钮, 无需逐个修改 UXML 或 C#.

| 状态 | 底色 | 边框 | 文字 |
| --- | --- | --- | --- |
| 悬停 | `--icon-button-hover-background` | `--icon-button-hover-border` | `--icon-button-hover-text` |
| 激活 | `--icon-button-selected-background` | `--icon-button-selected-border` | `--icon-button-selected-text` |
| 按下 | `--icon-button-pressed-background` | `--icon-button-pressed-border` | `--icon-button-pressed-text` |

同一主题同一状态必须共用底色, 三种状态底色互相区分, 并与窗口、表面和输入区地板区分. 深色主题状态底色与三类地板的最低相对亮度对比不小于 1.5:1, 边框继续表达主题颜色. 赛璐璐悬浮使用明黄色 `--cel-yellow`, 以色相和墨色边框区分浅色表面; 选中使用蓝色, 按下使用绿色. 更换主题地板时应同时核对这些变量. Icon 图片保留原色, `*-text` 用于文字回退, 不对图片重新染色.

纯图标框通过 icon-control / icon-indicator 接入统一控件约束. 宏卡片置顶标记是小型行内装饰, 不套用纯图标控件的绘制模式. 图片保留原比例、原色和透明边距, 图文测量、换行、省略和分页不能拆开一个图标 token.

Icon 源图统一为 64 x 64 透明 PNG, Sprite (2D and UI), Single; 关闭 Mipmap 和压缩, Bilinear、Clamp. 使用 Resources.Load<Sprite>, 不生成替代材质、字体图集或重复图标资源.

## UI 纹理与控件图片

四个默认风格共用六种纹理槽位、同一组字段和同一替换规格. UI 纹理不放进 Icon 目录或 icon.* 本地化注册表, 不随字体与语言切换. 图片均位于 UIStyle/风格目录.

### 唯一配置与公共实现

- 每个风格的 UITextures.uss 只声明 :root 下的 --texture-* 字段, 由该风格 GameDevToolUIStyles.uss 导入. 四个默认配置的字段集合完全一致, 无素材时显式填写 none.
- Shared/Textures.uss 由公共 Layout 导入, 负责槽位映射、位置、平铺、染色和状态; Shared UXML 负责节点层级与 picking-mode. 风格不复制这些选择器、不直接写纹理 background-image、切片或命中区.
- TextureElement 统一显示图片及九宫格, 内部 --image / --image-border-size 和 --header-* 只供公共样式绑定, 不作为风格配置字段. HeaderPattern 统一处理标题纹样的平铺与渐隐.
- 主窗口、帮助、历史下拉列表、命令悬停详情和浮标设置使用公共边框/表面槽位. 标题槽位用于主窗口及有标题的公共弹窗. 浮标徽章与窗口缩放握柄各自有固定槽位.
- 本次将赛博风格 PanelFrame.png 统一改名为 WindowFrame.png, InterfacePattern.png 改名为 HeaderPattern.png; 移动同时保留各自 meta 的 GUID, 不保留旧名或第二套字段.
- 放入图片后, 在 UITextures.uss 的对应 image 字段填写 url("文件名.png"). 文件名与用途固定; 放入目录本身不会自动启用素材. 不修改公共模板即可替换已有槽位的素材与参数.

### 可替换素材与统一规格

以下是全部可替换 UI 纹理. 同一槽位在各套默认风格及新增风格中遵守同一规格, 不按风格设置例外. 源图规格使用图片像素; 1080p 逻辑显示尺寸使用面板单位, 随上文的整体缩放系数换算为渲染像素. 源图分辨率不参与控件布局, 无需为了匹配不同屏幕而放大原图或生成重复资源.

| 文件名 | 源图规格 | 1080p 逻辑显示尺寸 | 比例适配规则 |
| --- | --- | --- | --- |
| SurfaceTexture.png | 正方形, 每边 64-512px; 四边可无缝衔接 | 单块默认 128 x 128, 由 surface-width / height 配置; 覆盖范围随所属容器变化 | 按逻辑平铺尺寸重复绘制, 不把一张图拉伸到整个窗口; 两个参数的比例决定单块显示比例 |
| WindowFrame.png | 正方形, 每边 64-2048px, 边长可被 4 整除; 四边各 25% 为切片区 | 整体随窗口或弹层尺寸变化; window / dialog 的 border-size 默认 12、offset 默认 0 | 四边各取 25% 做九宫格; 角部与边框厚度按逻辑参数显示, 边条和中间区域随容器延展; offset 只改变装饰范围 |
| HeaderPattern.png | 宽高各 64-2048px, 横向纹样必须首尾连续 | 单块默认 256 x 64, 两端渐隐默认 32; 由 header-tile-width / height / fade 配置 | 按配置的宽高比例绘制单块并横向平铺, 不自动锁定源图宽高比; 标题槽位变化时调整可见范围与平铺次数 |
| HeaderDecoration.png | 宽 256-2048px、高 64-512px, 横向构图, 四周至少 8px 透明安全区 | 无独立固定宽高, 使用标题槽位当前可用的逻辑区域 | 保持源图宽高比, 居中 contain; 自动停用平铺纹样, 不扩大标题槽位 |
| FloatingBadge.png | 正方形, 每边 64-2048px; 透明背景, 轮廓不超出源图画布 | 固定 56 x 56 显示区, 整个浮标命中区为 76 x 56 | 保持源图比例居中 contain; 显示区、命中区和右侧设置按钮分别维护 |
| WindowResize.png | 固定 64 x 64px, 透明背景, 四周至少 4px 安全区 | 固定 24 x 24 握柄区域 | 填满正方形握柄区域, 不平铺; 纹理不改变命中区、不增加三角底板、不承担 Icon 图文混排功能 |

表中默认值来自 Shared/Textures.uss. 风格可在 UITextures.uss 修改已开放的逻辑参数, 例如赛博默认标题单块 256 x 48; 这些仍是 1080p 逻辑尺寸, 与源图像素宽高无关. 比例适配规则由公共实现固定, 不因风格改变.

WindowFrame 的四角绘制在四个 25% x 25% 角区; 中间 50% x 50% 可透明或使用可拉伸底色, 不放固定比例的文字、徽记和细节. 四边条带只绘制可延展线条. source slice = 导入后边长 / 4, slice scale = border-size / source slice; 64px 与 96px 边框使用同一规则, 不需要风格声明源图像素切片值.

例如 border-size 为 12 时, 64 x 64px 源图取 16px 切片、slice scale 为 0.75; 96 x 96px 源图取 24px 切片、slice scale 为 0.5. 两者在 1080p 下均使用厚度 12 的逻辑边框, 在 4K 游戏画面中均约为 24 渲染像素. 25% 的源图切片比例不等于窗口宽高的 25%.

全部素材统一为带 Alpha 的 8 位 RGBA PNG, 轮廓以外不添加不透明底板; WindowFrame 的中间区域可以使用上述可拉伸底色. 关闭颜色索引导出和有损压缩. 不在纹理中绘制需要本地化的文字或交互按钮. Icon 图片的 Sprite 规格由前一节单独定义, 不混用导入类型.

### 统一导入规格

Editor/TextureAssetImporter 对工具项目资源和包内默认模板下的上述六种规范文件名使用同一导入设置:

| 设置 | 统一值 |
| --- | --- |
| Texture Type / Shape | Default / 2D |
| sRGB / Alpha Source / Alpha Is Transparency | 开启 / Input Texture Alpha / 开启 |
| Mipmap / Read-Write / Streaming Mipmaps | 关闭 / 关闭 / 关闭 |
| Non Power of 2 | None, 保留原始尺寸 |
| Filter / Wrap | Bilinear / Clamp, 所有风格相同; 表面平铺由 UI Toolkit 的背景绘制负责 |
| Max Size / Compression / Crunch | 2048 / None / 关闭 |
| 平台单独覆盖 | 不设置; 使用上述公共规格 |

源图尺寸允许范围不等于必须使用最大尺寸, 也不会自动放大小图. 现有默认素材保留原画与 Alpha, 统一文件名、导入参数和显示规则. 替换时保留已有 meta/GUID; 新增可选素材由 Unity 生成新 GUID.

### 各套风格共用字段

所有字段均以 --texture- 开头, 下表省略此前缀. image 字段只能使用规范文件名的相对 url 或 none; 其他字段为美术显示参数, 不更改布局与命中区.

| 字段 | 类型 / 默认值 | 作用 |
| --- | --- | --- |
| surface-image | image / none | SurfaceTexture.png |
| surface-width / surface-height | 正长度 / 128px、128px | 单个表面贴图的逻辑平铺尺寸 |
| surface-tint | Color / white | 表面染色 |
| window-frame-image | image / none | WindowFrame.png, 窗口与弹层共用 |
| window-frame-border-size | 正数 / 12 | 主窗口边框逻辑厚度, 无 px 单位 |
| window-frame-offset | 长度 / 0px | 主窗口边框四边偏移, 负值向外扩展 |
| dialog-frame-border-size / dialog-frame-offset | 正数 / 12、长度 / 0px | 公共弹窗、详情与浮标设置的边框参数 |
| frame-tint | Color / white | 边框染色 |
| header-pattern-image | image / none | HeaderPattern.png |
| header-tile-width / header-tile-height | 正数 / 256、64 | 标题平铺宽高, 无 px 单位 |
| header-fade | 正数 / 32 | 标题两端渐隐宽度, 无 px 单位 |
| header-decoration-image | image / none | HeaderDecoration.png; 优先于平铺纹样 |
| header-tint | Color / white | 标题纹样与单张装饰的公共染色 |
| floating-badge-image | image / none | FloatingBadge.png |
| floating-badge-tint / floating-badge-hover-tint / floating-badge-docked-tint | Color / white | 浮标普通、悬停、停靠染色 |
| window-resize-image | image / Shared 的默认图 | WindowResize.png; 四个默认配置各引用本风格同名图 |
| window-resize-tint | Color / white | 缩放握柄染色 |

例如只替换边框时, 在风格的 UITextures.uss 中修改已有字段:

```css
:root {
    --texture-window-frame-image: url("WindowFrame.png");
    --texture-window-frame-border-size: 12;
    --texture-window-frame-offset: 0px;
    --texture-dialog-frame-border-size: 12;
    --texture-dialog-frame-offset: 0px;
}
```

字段缺省时使用 Shared 中的默认值; none 表示明确关闭, 不跨风格借图. 缩放握柄字段缺省时使用 Shared/WindowResize.png, 显式 none 时不绘制图片但命中区仍保留. 浮标有图片时公共实现隐藏矢量徽章, 移除图片或切换到无素材风格时自动恢复; 不留下上一风格的素材或隐藏状态. 透明度统一经过 --dev-opacity-* 系统, 不在素材节点上再乘父级 opacity.

新增用途必须先扩展公共槽位、公共字段、本表和验证, 再让风格填写素材与参数. 不新增风格专用 C# 分支、模板、切片算法或同用途的第二种文件名. 实现遵循 Unity 2022.3 的 [USS 自定义变量](https://docs.unity3d.com/2022.3/Documentation/Manual/UIE-USS-CustomProperties.html)与[背景图片和切片](https://docs.unity3d.com/2022.3/Documentation/Manual/UIB-styling-ui-backgrounds.html)接口.

## 透明度、输入和性能

- 使用已有 --dev-opacity-* 标记区分文字、表面、边框和图片颜色, 不简单叠加父节点 opacity. 普通文字保持现有最低 0.6 规则; 浮标日志背景与文字独立设置.
- 原生菜单位于主窗口层级之外, 由 PrepareMenu 单独同步字体、主题和透明度. 右键操作菜单只在 context-action-menu 中隐藏勾选栏, 下拉选择菜单保留选择状态.
- 主工具菜单关闭经 NavigationBlocker.CloseMenu, 不让取消事件误触底层输入. 模态帮助保持原有输入隔离, 宏与日志继续推进.
- 帮助窗口通过目录、分页按钮、页码跳转按钮、关闭按钮和窗口外部点击操作, 不登记 Esc、Tab / Shift+Tab 或方向键快捷回调. 帮助专用 Pager 使用 submitWithEnter: false, 页码输入提示读取 ui.Pager.input.pointer; Enter 不触发跳页. 正文仍支持选择和复制, 关闭后的原焦点与光标恢复仍由 FocusSnapshot 管理. 共享分页器其他调用默认支持 Enter 提交, 使用原 ui.Pager.input 提示.
- 共享池项、虚拟列表、延迟准备和分帧预算继续保留. 不为统一样式重建所有按钮, 不每帧扫描全部资源或重新解析语言包.

## 修改与验证

1. 先判断变更属于公共结构、控件几何、视觉主题、字体、语言、Icon 或 UI 纹理, 修改对应唯一入口.
2. 公共模板和运行资源同时维护包内 DefaultResources 与开发工程项目副本; 保留各自 meta. 已初始化的其他工程不会被自动覆盖.
3. 统一规范只保留在本目录, 不再复制 Markdown 到项目 Resources. 更新包 README 和相关路径, 避免旧目录引用.
4. 核对四个页面和各套主题, 包含滚动、菜单、字体与语言切换、混排、宏编辑、窄窗口、置顶和窗口缩放; 源图另行核对尺寸、RGBA 格式、透明安全区和平铺接缝, 不只确认文件名与宽高.
5. 使用 720p、1080p、1440p、4K 和非 16:9 渲染区域检查比例. 同为 16:9 时逻辑尺寸一致, 1080p 不因显示器 DPI 改变尺寸.
6. 验证实际生效的字体、语言和 ActiveUIStyle, 检查控件边框、文本内容和指针命中, 不只看配置值.
7. 可在独立项目副本中用 Unity 批处理和目标 RenderTexture 验证, 避免占用用户正在工作的编辑器和其他显示器. 需要人工界面检查时使用主显示器. 临时验证脚本和捕获文件放在 Temp, 不留在运行时代码中.
8. 编译和资源导入通过后检查构建依赖: Player 使用项目副本, 不包含包内 DefaultResources 模板和本规范. 记录实际完成的验证, 不把静态阅读当作运行证据.
