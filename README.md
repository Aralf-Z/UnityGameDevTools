# Game Dev Tools

**v1.0.0**（UPM：`1.0.0`）

基于 UI Toolkit 的 Unity 运行时开发工具。用命令、参数预设和宏快速调试游戏，也可以在最小化浮标旁执行常用宏、查看日志与帧率。

![终端样式的 Game Dev Tools](Packages/com.sanmon.gamedevtools/Documentation~/Images/console-terminal.png)

## 简单特性

- **控制台**：命令补全、属性读写、输入历史、日志筛选与折叠、堆栈查看和复制。
- **作弊器**：分类搜索、参数表单、业务预设、命令置顶和可保存的搜索历史。
- **宏**：内置宏、游戏内宏编辑、循环、异步等待、编译诊断和停止执行。
- **浮标**：拖动停靠、最近日志、双快捷宏、FPS / 平均 FPS / 1% Low / 帧耗时曲线。

## 安装与使用

Unity 基线为 **2022.3**，开发工程使用 **2022.3.62f3**。在 Package Manager 中通过 Git URL 安装远程分支：

```text
https://github.com/Aralf-Z/UnityGameDevTools.git?path=/Packages/com.sanmon.gamedevtools#master
```

本地安装选择 `Packages/com.sanmon.gamedevtools/package.json`。场景中添加 `Sanmon.GameDevTools.GameDevToolsController`，启用旧 Input Manager 或 Both。Inspector 中“开关键启用”默认勾选，进入 Play Mode 可按反引号键打开；可调用 `GameDevToolsController.Instance.SetShortcutEnabled(false)` 设置按键开关是否启用。自定义 asmdef 需引用 `GameDevTools.Runtime`。

详细步骤、代码示例和截图见 [Document](Packages/com.sanmon.gamedevtools/Documentation~/Document.md)，版本功能基线见 [CHANGELOG](Packages/com.sanmon.gamedevtools/CHANGELOG.md)，UI 定制见 [资源规范](Packages/com.sanmon.gamedevtools/DefaultResources/README.md)。

## 第三方依赖

| 项目 | 用途 / 许可 |
| --- | --- |
| [UnityCommandLineInterface](https://github.com/529324416/UnityCommandLineInterface) | 命令内核的学习来源及衍生代码，MIT |

## 项目历史与修改建议

一开始是学习 [UnityCommandLineInterface](https://github.com/529324416/UnityCommandLineInterface) 项目，写了一些扩展，使用 uGUI 实现，后来用 AI 以 UI Toolkit 重写了已有功能，再后来逐步发展出宏、浮窗等模块。

欢迎按自己的项目需要任意修改、扩展和使用，分发时保留 MIT 及第三方许可要求的声明。建议使用 AI 修改自己想要的特性：把相关模块、目标行为和现有资源规范一起交给 AI，再在自己的工程中验证效果。

许可：[MIT](LICENSE)。
