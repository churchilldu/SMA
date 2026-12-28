# SuperMemoAssistant.Plugins.Dictionary

Dictionary 插件查询所选单词并显示其释义,你可以用这些释义创建 SuperMemo 主题。插件无需设置:不需要账号,也不需要 API 密钥。

## 网络访问

词典在线查询单词(Wiktionary)。它需要联网,你查询的单词会发送到 Wiktionary 和 dictionaryapi.dev。除此之外不发送任何内容:没有账号、没有标识符,也没有使用数据。如果电脑没有联网,查询窗口会提示。

## 查询单词

1. 在 SuperMemo 中,选中元素里的一个单词。
2. 按 Ctrl+Alt+D(“Look up the selected word”)。可以在插件设置中更改热键。
3. 查询窗口显示释义、词性、例句,以及已知的发音(IPA)。
4. 点击 **Extract**(或按 Alt+X),用释义创建主题。按 Enter 或 Esc 关闭窗口。

PDF 插件对你在 PDF 中选中的单词使用同一个词典。

## 来源

| 来源 | 用途 | 密钥 |
| --- | --- | --- |
| [Wiktionary](https://en.wiktionary.org)(Wikimedia REST API) | 释义和例句,这是主要来源。 | 无 |
| [Free Dictionary API](https://dictionaryapi.dev)(dictionaryapi.dev) | 发音(IPA)。当 Wiktionary 没有英语条目或没有响应时,也提供释义。仅限英语。 | 无 |
| [Oxford Dictionaries API](https://developer.oxforddictionaries.com) | 可选。只有在设置中填写了 Oxford app ID 和 key 时才优先使用。Oxford 以付费套餐出售此 API。 | 你自己的 |

如果找不到释义,插件会显示 “No definition found for” 加上该单词。如果某个服务出错,提示会说明,详细信息写入 SMA 日志。查询结果保存在内存中直到 SMA 关闭,所以再次查询同一个单词不会再次联网。

## 释义的许可

Wiktionary 的内容采用[知识共享署名-相同方式共享许可(CC BY-SA)](https://creativecommons.org/licenses/by-sa/4.0/)。查询窗口以及由它创建的每个主题都会显示一行 “Source: Wiktionary (CC BY-SA ...)”,并链接到条目和许可。主题的 SuperMemo 参考信息也会注明来源并链接到条目。分享这些主题时请保留此署名。

## 设置

| 设置 | 含义 |
| --- | --- |
| Layout | 所创建主题的 SuperMemo 布局。 |
| Default Extract Priority (%) | 所创建主题的优先级。 |
| Oxford app ID / Oxford app key (optional) | 留空即使用 Wiktionary。只有在你有付费的 Oxford Dictionaries API 套餐时才填写。 |
| Default dictionary | 查询的语言。英语的各地区(英式、美式)使用相同的英语条目。 |
| Root Element | 所创建主题的父元素。 |
| Render template (mustache) | 释义的 HTML。来源行添加在模板之后。 |
