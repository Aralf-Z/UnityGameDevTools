# Game Dev Tools

**v1.0.0.alpha1 · 正式 Alpha 测试版**（UPM：`1.0.0-alpha1`）

基于 UI Toolkit 的 Unity 运行时开发工具。用命令、参数预设和宏快速调试游戏，也可以在最小化浮标旁执行常用宏、查看日志与帧率。

![终端样式的 Game Dev Tools](Packages/com.sanmon.gamedevtools/Documentation~/Images/console-terminal.png)

## 简单特性

- **Console**：命令补全、属性读写、输入历史、日志筛选与折叠、堆栈查看和复制。
- **Cheat**：分类搜索、参数表单、业务预设、命令置顶和可保存的搜索历史。
- **Macro**：内置宏、游戏内宏编辑、循环、异步等待、编译诊断和停止执行。
- **浮标**：拖动停靠、最近日志、双快捷宏、FPS / 平均 FPS / 1% Low / 帧耗时曲线。
- **外观**：四套样式、字体切换、中英文本地化、窗口缩放及透明度设置。

## 安装与使用

Unity 基线为 **2022.3**，开发工程使用 **2022.3.62f3**。在 Package Manager 中通过 Git URL 安装远程分支：

```text
https://github.com/Aralf-Z/UnityGameDevTools.git?path=/Packages/com.sanmon.gamedevtools#master
```

本地安装选择 `Packages/com.sanmon.gamedevtools/package.json`。场景中添加 `Sanmon.GameDevTools.GameDevToolsController`，启用旧 Input Manager 或 Both，进入 Play Mode 后默认按反引号键打开。自定义 asmdef 需引用 `GameDevTools.Runtime`。

Git URL 读取远程内容，本地修改推送后才可安装；固定版本应使用已存在的标签或提交 SHA。

使用方法与 API 见 [Document](Packages/com.sanmon.gamedevtools/Documentation~/Document.md)，完整功能基线见 [CHANGELOG](Packages/com.sanmon.gamedevtools/CHANGELOG.md)。

## 第三方依赖

| 项目 | 用途 / 许可 |
| --- | --- |
| [UnityCommandLineInterface](https://github.com/529324416/UnityCommandLineInterface) | 命令内核的学习来源及衍生代码，MIT，保留上游署名 |
| [Newtonsoft Json](https://github.com/JamesNK/Newtonsoft.Json) | 设置与本地化 JSON；UPM 自动安装 `com.unity.nuget.newtonsoft-json` 3.2.2，MIT |
| [Maple Mono](https://github.com/subframe7536/maple-font) | 随包默认字体 Maple Mono NF CN Medium，SIL OFL 1.1 |
| Unity UI Toolkit / IMGUI | `com.unity.modules.uielements`、`com.unity.modules.imgui` 1.0.0，Unity 内置模块 |

不依赖 UniTask；宏使用标准 Task 和 Unity 协程。开发工程中的 uGUI、IDE 与测试包服务于演示或验证，不属于工具包的直接依赖。

完整声明及许可证见 [第三方声明](Packages/com.sanmon.gamedevtools/Third%20Party%20Notices.md)。

## 项目历史与修改建议

一开始是学习 [UnityCommandLineInterface](https://github.com/529324416/UnityCommandLineInterface) 项目，写了一些扩展，使用 uGUI 实现；后来用 AI 以 UI Toolkit 重写了已有功能，再后来逐步发展出宏、浮窗等模块。

欢迎按自己的项目需要任意修改、扩展和使用，分发时保留 MIT 及第三方许可要求的声明。建议使用 AI 修改自己想要的特性：把相关模块、目标行为和现有资源规范一起交给 AI，再在自己的工程中验证效果。

## 本地开发

用 Unity Hub 打开仓库根目录，运行 `Assets/Scenes/SurvivorDemo.unity`；源码位于 `Packages/com.sanmon.gamedevtools`。演示场景说明见 [SurvivorDemo](Packages/com.sanmon.gamedevtools/Documentation~/SurvivorDemo.md)，资源定制见 [UI 规范](Packages/com.sanmon.gamedevtools/DefaultResources/README.md)。

许可：[MIT](LICENSE)。
