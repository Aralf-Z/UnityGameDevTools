# Changelog

## [Unreleased]

### Repository

- 将仓库根目录恢复为标准 Unity 开发工程，包源码嵌入 Packages/com.sanmon.gamedevtools。
- 增加可直接运行的 Development 场景和打开场景菜单，保留原有包资产 GUID 与测试。
- Git 包安装地址新增 ?path=/Packages/com.sanmon.gamedevtools；旧开发工程缓存保留在本机忽略目录。

### Changed

- 选项页与浮标设置在日志文字透明度下方新增快捷设置, 沿用搜索历史的双按钮布局; 浮标弹窗的标题与两个按钮同行, 按钮使用 12 字号、20 高的紧凑样式. 清空快捷1/2即时保存并同步两处入口与浮标, 空槽禁用清空按钮.
- 宏快捷项新增统一的快捷方式 Icon, 采用透明底、无外围方框的白色蓝边圆头斜向箭头, 与置顶、复制的图标和文字左对齐; 覆盖提示复用上下文菜单框体, 移除弹窗装饰纹理并按实际内边距测量.
- 内置宏与已保存自定义宏的右键菜单新增快捷1/快捷2，绑定后在最小化浮标上方显示可执行按钮；已占用槽位悬浮显示覆盖宏名，支持中英文、跨运行保存、自定义宏改名保留和删除清理。
- 移除帮助窗口 Esc 关闭、Tab/Shift+Tab 焦点切换、方向键翻页和 Enter 跳页，保留鼠标目录、分页、跳页与关闭；同步清理中英文帮助正文和 tooltip 中的键盘提示。
- 右键操作菜单最小宽度缩至原来的 2/3，统一增大中英文 Icon 与文字间距；修复透明悬浮背景，四套默认风格使用公共菜单高亮规则与各自状态配色。
- 修复浮标及选项页性能 Toggle 输入区收缩为零导致勾选框不可见的问题；公共控件统一保留 22×22 勾选区，浮标日志开关的标签与勾选框同行。
- 除 CommandLine 外，包命名空间统一到 Sanmon.GameDevTools 及对应目录；GameUI 类型、脚本和关联资源去掉旧前缀，已有 UI 资源在编辑器原位迁移并保留 GUID 与自定义样式。
- UI 纹理统一到公共槽位和 Textures.uss，四个默认风格使用同一 UITextures.uss 字段结构；统一图片命名、25% 边框切片、导入与替换规格。
- 修复赛博默认 HeaderPattern.png 左右平铺接缝，仅修正边缘 28 个像素，保留原图尺寸、其余像素和资源 GUID。
- Schema 改名为 Style；界面样式统一命名为 UIStyle，不保留旧名称兼容。
- 默认资源集中为包内可见的 DefaultResources 模板，首次打开项目时复制到 Assets/Resources/Sanmon/GameDevTools；运行时使用项目副本，Markdown 规范不复制到 Resources。
- UI 改为按游戏渲染区域以 1920×1080 基准等比例缩放，移除显示器 DPI 对控件大小的影响；统一模板样式入口及公共控件几何。
- 控件、主题、字体、本地化、Icon 图文混排与 UI 纹理规范合并到 DefaultResources/README.md。
- 修正宏代码区内部滚动视口高度收缩导致正文和行号被裁掉的问题，保留单一滚动范围与独立输入区样式。
- 移除自动资源追加，已有 Style 仅对空 UI 样式和语言列表警告；首次使用 MapleMono，支持外部字体和完全无字体时使用 UI Toolkit 默认字体。
- 移除 UniTask 兼容及依赖，宏执行改用标准 Task 与 Unity 协程。
- 同步中英文宏语法说明、帮助文案、诊断字段和安装说明。
- 保留 Task、Task<T>、IEnumerator 等待、非缩放时间延迟与取消行为，新增宏执行回归测试。

## [0.1.0] - 2026-11-25

### Added

- UPM 包清单，包名为 `com.sanmon.gamedevtools`。
- Runtime、Editor 和 Editor 测试程序集定义。
- 安装、快速接入、开发、测试与第三方许可说明。
- 跨程序集命令、属性、参数解析器和资源加载回归测试。

### Changed

- 将源码与资源整理到 Runtime 和 Editor，保留原有资源 GUID。
- 将 Unity 开发工程迁至 `Samples~/DevelopmentProject`，本地引用仓库根包。
- 命令扫描支持使用方运行时程序集。
- Style 更新器自动定位包目录，避免修改 Git/Registry 包缓存。

本版本尚未提交或推送到远程，也未创建 Git 版本标签。
