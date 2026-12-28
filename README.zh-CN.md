# SuperMemoAssistant 20 Community

[English](README.md) | **简体中文**

> 本文档是英文 [README](README.md) 的中文译本。英文版是主要版本;如两者不一致,以英文版为准。

SuperMemoAssistant(SMA)为 **SuperMemo 20(64 位)** 提供插件:导入图书、PDF 和网页进行渐进阅读,查词,制作图像遮挡卡片,渲染 LaTeX 公式,还可以在命令面板中按名称运行任何命令。

## 安装

请按[安装指南](docs/installation.zh-CN.md)操作。需要 Windows x64 和 64 位的 SuperMemo 20;不支持 SuperMemo 19.1。缺少 [.NET 10 桌面运行时](https://dotnet.microsoft.com/download/dotnet/10.0)(x64)时,`Setup.exe` 会自动安装。如果 SMA 不支持你的 SuperMemo 版本,它会告诉你,并且不会连接。

## 插件

安装程序包含以下九个插件,随 SMA 一起更新:

| 插件 | 功能 |
| --- | --- |
| Books | 将 EPUB 图书和 Kindle 标注导入为渐进阅读主题。 |
| Dictionary | 在 Wiktionary 中查询所选单词,并根据释义创建元素。无需设置或密钥;需要联网。 |
| Formulation | 根据知识表述的 20 条规则检查卡片,并建议如何改进。 |
| Image Occlusion | 创建图像遮挡卡片。 |
| Import | 导入网页、浏览器标签页以及 RSS 或 Atom 订阅。 |
| LaTeX | 在元素中渲染 LaTeX 公式。 |
| [Local API](src/Plugins/SuperMemoAssistant.Plugins.LocalApi/README.md) | 受令牌保护的本机 HTTP 服务器,浏览器扩展和脚本可以借此添加元素并跳转。默认关闭。 |
| PDF | 渐进阅读 PDF 文件,并摘录文字、图像和页面范围。 |
| Writing | 将一个分支编译为一个 Markdown 或 HTML 文档,并把 Markdown 大纲导入为一个主题分支。 |

在 SMA 的 **浏览插件** 中可以安装和更新更多插件([插件源](docs/plugin-feed.zh-CN.md))。其中两个可选插件不在安装程序中:

- [Themes](src/Plugins/SuperMemoAssistant.Plugins.Themes/README.md) 改变 SuperMemo 窗口、卡片和状态栏的外观。你打开它之前,它不会工作。它会修改 SuperMemo 自己的文件,但会保留备份,关闭插件时恢复原文件。
- [Hide on Close](src/Plugins/SuperMemoAssistant.Plugins.HideOnClose/README.md) 让 SuperMemo 的关闭按钮把它隐藏到托盘,而不是退出。

**命令面板:** 按 Ctrl+Alt+Shift+P,可以按名称查找并运行 SMA 或插件的任何命令。面板显示每个命令的快捷键,并且只列出能在你刚才所在窗口中运行的命令。要更改快捷键,请打开 SMA 设置(Ctrl+Alt+Shift+O)的 Hotkeys 选项卡。

## 隐私

SMA 不发送任何遥测数据:没有崩溃报告、分析、使用数据或设备标识符。错误只写入 `%UserProfile%\SuperMemoAssistant\Logs` 中的日志文件。要报告问题,请右键单击托盘中的 SMA 图标,选择“Open logs folder”,删除日志中的隐私信息,然后把它附加到 [GitHub issue](https://github.com/sm18lr88/SMA/issues)。

SMA 只在以下情况联网:在 GitHub 上检查更新、在“浏览插件”中列出插件,以及你使用的、需要联网的插件功能,例如词典查询或网页导入。

## 文档

- [安装指南](docs/installation.zh-CN.md)
- [构建、测试与发布说明](docs/build.md):用 `dotnet build SuperMemoAssistant.slnx` 构建,用 `dotnet test --solution SuperMemoAssistant.slnx` 测试
- [发布与插件源](docs/plugin-feed.zh-CN.md)
- [给插件作者的说明](docs/plugin-authors.zh-CN.md)
- [参与贡献](CONTRIBUTING.zh-CN.md),包括源码结构
- [更新日志](CHANGELOG.zh-CN.md)
- [项目来源与许可](docs/provenance.zh-CN.md)

## 致谢

SMA 延续 [supermemo/SuperMemoAssistant](https://github.com/supermemo/SuperMemoAssistant) 和 [supermemo/SuperMemoAssistant.Plugins.PDF](https://github.com/supermemo/SuperMemoAssistant.Plugins.PDF),并保留原作者的 MIT 版权声明。这是独立的社区项目,不是上游官方版本。

## 许可

SMA 及其插件使用原项目的 [MIT 许可](LICENSE)。第三方依赖保留各自的许可。PDF 插件使用 PDFium(BSD-3-Clause),来自 `bblanchon.PDFium.Win32` 包(Apache-2.0);其查看器控件源自 Apache-2.0 代码,见 `src/Plugins/SuperMemoAssistant.Plugins.PDF/libs/SuperMemoAssistant.Pdfium.Wpf` 中的 `NOTICE` 文件。

发布文件不包含 SuperMemo 程序、集合、个人设置、日志或私人授权。
