# SuperMemoAssistant 20 Community

**English** | [简体中文](README.zh-CN.md)

SuperMemoAssistant (SMA) adds plugins to **SuperMemo 20 (64-bit)**. Import books, PDFs, and web pages for incremental reading, look up words, make image occlusion items, render LaTeX formulas, and run any command by name from a keyboard palette.

## Install

Follow the [installation guide](docs/installation.md). You need Windows x64 and SuperMemo 20, 64-bit; SuperMemo 19.1 is not supported. `Setup.exe` installs the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (x64) if it is missing. If SMA does not support your SuperMemo build, it tells you and does not connect.

## Plugins

These nine plugins come with the installer and update with SMA:

| Plugin | What it does |
| --- | --- |
| Books | Imports EPUB books and Kindle highlights as incremental-reading topics. |
| Dictionary | Looks up the selected word in Wiktionary and creates elements from the definitions. No key needed; needs internet access. |
| Formulation | Checks items against the 20 rules of formulating knowledge and suggests fixes. |
| Image Occlusion | Creates image occlusion items. |
| Import | Imports web pages, browser tabs, and RSS or Atom feeds. |
| LaTeX | Renders LaTeX formulas in elements. |
| [Local API](src/Plugins/SuperMemoAssistant.Plugins.LocalApi/README.md) | A token-protected local HTTP server that lets browser extensions and scripts add elements and navigate. Off by default. |
| PDF | Reads PDF files incrementally and extracts text, images, and page ranges. |
| Writing | Compiles a branch as one Markdown or HTML document, and imports a Markdown outline as a branch of topics. |

Install and update more plugins from **Browse plugins** in SMA ([plugin feed](docs/plugin-feed.md)). Two optional ones are not in the installer:

- [Themes](src/Plugins/SuperMemoAssistant.Plugins.Themes/README.md) restyles SuperMemo's windows, cards, and status bar. It is off until you turn it on. It edits SuperMemo's own files, keeps a backup, and restores the originals when you turn it off.
- [Hide on Close](src/Plugins/SuperMemoAssistant.Plugins.HideOnClose/README.md) makes SuperMemo's close button hide it to the tray instead of exiting.

**Command palette:** press Ctrl+Alt+Shift+P to find and run any SMA or plugin command by name. It shows each command's hotkey and lists only the commands that work in the window you came from. Change hotkeys in the SMA settings (Ctrl+Alt+Shift+O), on the Hotkeys tab.

## Privacy

SMA sends no telemetry: no crash reports, analytics, usage data, or device identifiers. Errors go only to log files in `%UserProfile%\SuperMemoAssistant\Logs`. To report a problem, right-click the SMA tray icon, select "Open logs folder", remove anything private from the log, and attach it to a [GitHub issue](https://github.com/sm18lr88/SMA/issues).

SMA goes online only to check GitHub for updates, to list plugins in "Browse plugins", and for plugin features you use that need it, such as dictionary lookups or web imports.

## Documentation

- [Installation guide](docs/installation.md)
- [Build, test, and release notes](docs/build.md): build with `dotnet build SuperMemoAssistant.slnx`, test with `dotnet test --solution SuperMemoAssistant.slnx`
- [Releases and the plugin feed](docs/plugin-feed.md)
- [Notes for plugin authors](docs/plugin-authors.md)
- [Contributing](CONTRIBUTING.md), including the source layout
- [Changelog](CHANGELOG.md)
- [Project provenance](docs/provenance.md)

## Credits

SMA continues [supermemo/SuperMemoAssistant](https://github.com/supermemo/SuperMemoAssistant) and [supermemo/SuperMemoAssistant.Plugins.PDF](https://github.com/supermemo/SuperMemoAssistant.Plugins.PDF), and keeps their authors' MIT copyright notices. It is an independent community project, not an official upstream release.

## License

SMA and its plugins use the [MIT License](LICENSE) of the original project. Third-party dependencies keep their own licenses. The PDF plugin uses PDFium (BSD-3-Clause) from the `bblanchon.PDFium.Win32` package (Apache-2.0), and its viewer control derives from Apache-2.0 code; see the `NOTICE` file in `src/Plugins/SuperMemoAssistant.Plugins.PDF/libs/SuperMemoAssistant.Pdfium.Wpf`.

Published files do not include the SuperMemo application, collections, personal settings, logs, or private licenses.
