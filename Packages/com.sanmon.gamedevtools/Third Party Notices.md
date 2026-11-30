# 第三方声明 / Third Party Notices

Game Dev Tools 主体代码采用 [MIT](LICENSE)。以下上游代码、字体和 Unity 依赖继续适用各自许可；修改或再分发时应保留相应版权与许可文本。本表对应 `v1.0.0.alpha1`（UPM `1.0.0-alpha1`）。

## UnityCommandLineInterface / RedSaw.CommandLineInterface

- 上游：[529324416/UnityCommandLineInterface](https://github.com/529324416/UnityCommandLineInterface)。
- 作者署名：PrinceBiscuit；部分源码头使用 Prince Biscuit。
- 原始版权声明：`Copyright (c) 2024 PrinceBiscuit`。
- 许可：MIT，原文随包保存在 [Runtime/CommandLine/LICENSE.txt](Runtime/CommandLine/LICENSE.txt)。
- 对应内容：`Runtime/CommandLine/` 中的命令解析、反射访问、补全、控制台基础代码及其修改版本；保留 `RedSaw.CommandLineInterface` 命名空间和已有源码署名。
- 项目关系：本项目最初学习该项目，以 uGUI 编写扩展，之后借助 AI 使用 UI Toolkit 重写已有功能，并继续增加宏、浮窗等模块。上游并不代表或背书本项目。

## Newtonsoft.Json

- 上游：[JamesNK/Newtonsoft.Json](https://github.com/JamesNK/Newtonsoft.Json)。
- 原始版权声明：`Copyright (c) 2007 James Newton-King`。
- 许可：MIT，全文见 [Newtonsoft.Json-LICENSE.txt](Documentation~/Licenses/Newtonsoft.Json-LICENSE.txt)。
- 引入方式：UPM 依赖 `com.unity.nuget.newtonsoft-json` **3.2.2**，该 Unity 包包含 Newtonsoft.Json **13.0.2**；不在本仓库重复嵌入 DLL。
- 用途：工具设置、宏等本地数据及本地化 JSON 序列化。
- Unity 分发包另带自身 LICENSE 与 Third Party Notices，安装后可在 Package Manager 的包信息或该依赖的包目录中查阅。

## Maple Mono NF CN Medium

- 上游：[subframe7536/maple-font](https://github.com/subframe7536/maple-font)。
- 版权声明：`Copyright 2022 The Maple Mono Project Authors`。
- 许可：SIL Open Font License 1.1，完整原文见 [MapleMono-LICENSE.txt](DefaultResources/Font/Notices/MapleMono-LICENSE.txt)。
- 随包字体：`DefaultResources/Font/MapleMono-NF-CN-Medium.ttf`。
- 初始化副本：`Assets/Resources/Sanmon/GameDevTools/Font/MapleMono-NF-CN-Medium.ttf`，许可同时复制到 `Font/Notices/`。
- 字体不因主项目 MIT 许可而变更许可；修改或重新分发字体时继续遵守 OFL 的版权、许可和命名要求。

## Unity 依赖与开发工程

工具包 `package.json` 声明以下直接依赖：

| UPM 包 | 版本 | 用途 |
| --- | --- | --- |
| com.unity.modules.uielements | 1.0.0 | UI Toolkit 运行时界面 |
| com.unity.nuget.newtonsoft-json | 3.2.2 | JSON，第三方 MIT 声明见上文 |
| com.unity.modules.imgui | 1.0.0 | IMGUI 支持 |

Unity 模块与 Unity 自身适用其随附许可及条款，不由本项目重新授权。`Packages/manifest.json` 和 `Packages/packages-lock.json` 记录宿主开发工程的完整依赖，包括 uGUI、IDE 集成、测试和性能工具，以及 Unity 内置模块。它们由 Unity / UPM 安装，不作为本包自带源码再分发；各依赖的版权、LICENSE 和 Third Party Notices 以已安装包中的原文为准。开发工程依赖不等同于工具包直接依赖。

宏执行使用 .NET 标准 Task 和 Unity IEnumerator，不依赖 UniTask。第三方列表更新时，应同时检查 package.json、宿主 manifest / 锁文件、字体资源及本声明。

