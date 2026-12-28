# SuperMemoAssistant.Plugins.Dictionary

The Dictionary plugin looks up the selected word and shows its definitions. You can then create a SuperMemo topic from the definitions. It works without setup: you do not need an account or an API key.

## Internet access

The dictionary looks words up online (Wiktionary). It needs internet access, and the words you look up are sent to Wiktionary and dictionaryapi.dev. Nothing else is sent: no account, no identifier, and no usage data. If your computer is offline, the lookup window says so.

## Look up a word

1. In SuperMemo, select a word in an element.
2. Press Ctrl+Alt+D ("Look up the selected word"). You can change the hotkey in the plugin settings.
3. The lookup window shows the definitions, the part of speech, examples, and the pronunciation (IPA) when it is known.
4. Click **Extract** (or press Alt+X) to create a topic with the definitions. Press Enter or Esc to close the window.

The PDF plugin uses the same dictionary for words that you select in a PDF.

## Sources

| Source | Used for | Key |
| --- | --- | --- |
| [Wiktionary](https://en.wiktionary.org) (Wikimedia REST API) | Definitions and examples. This is the main source. | None |
| [Free Dictionary API](https://dictionaryapi.dev) (dictionaryapi.dev) | Pronunciation (IPA). Also the definitions when Wiktionary has no English entry or does not answer. English only. | None |
| [Oxford Dictionaries API](https://developer.oxforddictionaries.com) | Optional. Used first only if you enter an Oxford app ID and key in the settings. Oxford sells this API as paid plans. | Your own |

If the plugin finds no definition, it shows "No definition found for" the word. If a service fails, the message says so, and the details go to the SMA log. Results are kept in memory until SMA closes, so a second lookup of the same word does not go online again.

## License of the definitions

Wiktionary content is available under the [Creative Commons Attribution-ShareAlike license (CC BY-SA)](https://creativecommons.org/licenses/by-sa/4.0/). The lookup window and each topic that you create from it show a "Source: Wiktionary (CC BY-SA ...)" line with links to the entry and the license. The topic's SuperMemo reference also names the source and links to the entry. Keep this attribution if you share the topics.

## Settings

| Setting | Meaning |
| --- | --- |
| Layout | The SuperMemo layout of the topics that you create. |
| Default Extract Priority (%) | The priority of the topics that you create. |
| Oxford app ID / Oxford app key (optional) | Leave empty to use Wiktionary. Fill in only if you have a paid Oxford Dictionaries API plan. |
| Default dictionary | The language of the lookups. English regions (British, American) use the same English entries. |
| Root Element | The parent of the topics that you create. |
| Render template (mustache) | The HTML of the definitions. The source line is added after the template. |
