# GameDevTools UI 统一规范

安装、功能用法与终端样式截图见 [使用文档](../Documentation~/Document.md).

本文是控件、模板、风格、字体、本地化、Icon 图文混排和 UI 纹理的统一维护入口. 适用于 Unity 2022.3 和本包的四个工具页面, 不包含独立 GM. 原 UIStyle/UISTYLE_GUIDE.md 和 Icon/README.md 的约定整合到这里, 不在资源子目录维护第二份规范.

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

- DefaultResources 是包内可见的普通目录, 不使用结尾的波浪号. 它是初始化模板, 不是 Resources 特殊目录.
- Editor/StyleInitializer 在项目缺少 Style.asset 时复制运行所需文件到 Assets/Resources/Sanmon/GameDevTools, 为副本分配 GUID 并重映射内部引用. 已有 Style 时只补齐 Icon/Shared 和 UIStyle/Shared 的缺失文件, 不覆盖已有内容. Style 最后写入作为完成标记.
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
| SearchHistoryPopup / Window | 搜索历史弹层和窗口 |
| FloatingLog / Settings / MonitorSettings | 浮标、预览日志及监控设置 |
| PinnedDragPreview | 置顶项拖动预览 |
| GameDevToolLayout.uss | 公共层级比例、弹性布局、滚动和功能区域 |
| Controls.uss | 控件尺寸、边框厚度、图标框和跨风格行为约束 |
| Textures.uss / TextureElement | 公共纹理节点绘制、源图切片、显示参数和缺省行为 |
| 各风格 UITextures.uss | 六种规范素材和同一组 --texture-* 参数 |
| GameDevToolUIStyles.uss | 一套风格的颜色、圆角和可选装饰 |

UXML name 使用 camelCase, class 使用 kebab-case. 必需节点由 View.Require 查询, 改名时同步 C# 和嵌套模板. 隐藏使用 is-hidden, 不删除控制器需要的节点. 池项每次绑定刷新选中、置顶、紧凑等状态, 不保留上一次绑定的数据.

## 控件几何与状态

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

每套主题的 `GameDevToolUIStyles.uss` 顶部 `:root` 统一配置以下字段; Shared 的 `GameDevToolLayout.uss` 提供缺省值. 更改一组变量即可同时更新清单内所有按钮, 无需逐个修改 UXML 或 C#.

| 状态 | 底色 | 边框 | 文字 |
| --- | --- | --- | --- |
| 悬停 | `--icon-button-hover-background` | `--icon-button-hover-border` | `--icon-button-hover-text` |
| 激活 | `--icon-button-selected-background` | `--icon-button-selected-border` | `--icon-button-selected-text` |
| 按下 | `--icon-button-pressed-background` | `--icon-button-pressed-border` | `--icon-button-pressed-text` |

同一主题同一状态必须共用底色, 三种状态底色互相区分, 并与窗口、表面和输入区地板区分. 默认主题状态底色与三类地板的最低相对亮度对比不小于 1.5:1, 边框继续表达主题颜色. 更换主题地板时应同时核对这些变量. Icon 图片保留原色, `*-text` 用于文字回退, 不对图片重新染色.

纯图标框通过 icon-control / icon-indicator 接入统一控件约束. 宏卡片置顶标记是小型行内装饰, 不套用纯图标控件的绘制模式. 图片保留原比例、原色和透明边距, 图文测量、换行、省略和分页不能拆开一个图标 token.

Icon 源图统一为 64 x 64 透明 PNG, Sprite (2D and UI), Single; 关闭 Mipmap 和压缩, Bilinear、Clamp. 使用 Resources.Load<Sprite>, 不生成替代材质、字体图集或重复图标资源.

## UI 纹理与控件图片

四个默认风格共用六种纹理槽位、同一组字段和同一替换规格. UI 纹理不放进 Icon 目录或 icon.* 本地化注册表, 不随字体与语言切换. 图片均位于 UIStyle/风格目录.

### 唯一配置与公共实现

- 每个风格的 UITextures.uss 只声明 :root 下的 --texture-* 字段, 由该风格 GameDevToolUIStyles.uss 导入. 四个默认配置的字段集合完全一致, 无素材时显式填写 none.
- Shared/Textures.uss 由公共 Layout 导入, 负责槽位映射、位置、平铺、染色和状态; Shared UXML 负责节点层级与 picking-mode. 风格不复制这些选择器、不直接写纹理 background-image、切片或命中区.
- TextureElement 统一显示图片及九宫格, 内部 --image / --image-border-size 和 --header-* 只供公共样式绑定, 不作为风格配置字段. HeaderPattern 统一处理标题纹样的平铺与渐隐.
- 主窗口、帮助、搜索历史窗口、搜索历史弹层、命令悬停详情和浮标设置使用公共边框/表面槽位. 标题槽位用于主窗口及有标题的公共弹窗. 浮标徽章与窗口缩放握柄各自有固定槽位.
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
