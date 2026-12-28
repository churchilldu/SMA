#nullable enable

using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SuperMemoAssistant.Plugins.Dictionary.Interop;
using SuperMemoAssistant.Plugins.Dictionary.Interop.OxfordDictionaries.Models;

namespace SuperMemoAssistant.Plugins.Dictionary.Providers
{
  /// <summary>
  ///   Runs a lookup over the sources: the optional preferred source (Oxford, when the user set a key),
  ///   then Wiktionary, with dictionaryapi.dev for the IPA and as the fallback for English.
  ///   Results are cached in memory for the session.
  /// </summary>
  internal sealed class DictionaryLookup
  {
    private readonly WiktionaryProvider     _wiktionary;
    private readonly FreeDictionaryProvider _freeDictionary;

    private readonly ConcurrentDictionary<string, EntryResult> _cache = new();

    /// <summary>How long a found Wiktionary result waits for the IPA of dictionaryapi.dev.</summary>
    internal static readonly System.TimeSpan PronunciationWait = System.TimeSpan.FromSeconds(3);

    public DictionaryLookup(WiktionaryProvider wiktionary, FreeDictionaryProvider freeDictionary)
    {
      _wiktionary     = wiktionary;
      _freeDictionary = freeDictionary;
    }

    /// <summary>
    ///   Looks up <paramref name="word" />. Never returns null: a failure is an <see cref="EntryResult" />
    ///   with <see cref="EntryResult.ErrorMessage" /> set. Only throws when <paramref name="ct" /> is cancelled.
    /// </summary>
    /// <param name="word">The selected word.</param>
    /// <param name="language">An Oxford language id ("en-gb", "en-us", "es"...) or a plain code ("en").</param>
    /// <param name="preferred">Optional source tried first (Oxford when configured), or null.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<EntryResult> LookupEntryAsync(string word, string language, IDefinitionProvider? preferred, CancellationToken ct)
    {
      word = word.Trim();

      var lang     = ToLanguageCode(language);
      var cacheKey = $"{preferred?.Name}|{lang}|{word}";

      if (_cache.TryGetValue(cacheKey, out var cached))
        return cached;

      if (preferred != null)
      {
        var preferredResult = await preferred.LookupAsync(word, language, ct).ConfigureAwait(false);

        if (preferredResult.Outcome == LookupOutcome.Found)
          return _cache[cacheKey] = preferredResult.Entry!;
      }

      // Both keyless requests run together: dictionaryapi.dev gives the IPA, or the definitions when Wiktionary has none.
      var wiktionaryTask = _wiktionary.LookupAsync(word, lang, ct);
      var freeTask       = lang == "en" ? _freeDictionary.LookupAsync(word, lang, ct) : null;

      var wiktionary = await wiktionaryTask.ConfigureAwait(false);

      if (wiktionary.Outcome == LookupOutcome.Found)
      {
        // The IPA is a bonus: do not keep the user waiting for a slow dictionaryapi.dev.
        if (freeTask != null
          && await Task.WhenAny(freeTask, Task.Delay(PronunciationWait, ct)).ConfigureAwait(false) == freeTask)
        {
          var pron = await freeTask.ConfigureAwait(false);

          if (pron.Outcome == LookupOutcome.Found)
            AddPronunciations(wiktionary.Entry!, pron.Entry!);
        }

        ct.ThrowIfCancellationRequested();

        return _cache[cacheKey] = wiktionary.Entry!;
      }

      // When Wiktionary has no entry the fallback rarely has one, and dictionaryapi.dev can take long to say so.
      var free = freeTask == null
        ? null
        : wiktionary.Outcome == LookupOutcome.NotFound
          && await Task.WhenAny(freeTask, Task.Delay(PronunciationWait, ct)).ConfigureAwait(false) != freeTask
            ? ProviderResult.NotFound()
            : await freeTask.ConfigureAwait(false);

      if (free?.Outcome == LookupOutcome.Found)
      {
        if (free.Entry!.Results.Any(r => r.LexicalEntries?.Length > 0))
          return _cache[cacheKey] = free.Entry;

        // Only a pronunciation, no definition.
        free = ProviderResult.NotFound();
      }

      var outcomes = free == null ? new[] { wiktionary } : new[] { wiktionary, free };

      // Wiktionary answered, so the internet works: a failing fallback does not change the answer.
      if (wiktionary.Outcome == LookupOutcome.NotFound)
        return _cache[cacheKey] = Failure(DictionaryConst.NotFoundMessage(word));

      if (outcomes.All(o => o.Outcome == LookupOutcome.NotFound))
        // Not-found is cached too: asking again in this session gives the same answer.
        return _cache[cacheKey] = Failure(DictionaryConst.NotFoundMessage(word));

      var failed = outcomes.FirstOrDefault(o => o.Outcome == LookupOutcome.Failed);

      if (failed != null)
        return Failure(DictionaryConst.ServiceErrorMessage(failed.Detail ?? "error"));

      return Failure(DictionaryConst.OfflineMessage + "\n\n" + DictionaryConst.InternetNotice);
    }

    /// <summary>Adds the IPA of dictionaryapi.dev to a Wiktionary result.</summary>
    internal static void AddPronunciations(EntryResult target, EntryResult source)
    {
      var prons = source.Results?.FirstOrDefault(r => r.Pronunciations?.Length > 0)?.Pronunciations;

      if (prons == null || target.Results == null)
        return;

      foreach (var headword in target.Results)
      {
        headword.Pronunciations ??= prons;

        foreach (var lexical in headword.LexicalEntries ?? new LexicalEntry[0])
          lexical.Pronunciations ??= prons;
      }
    }

    /// <summary>"en-gb" -> "en". The keyless sources do not split English by region.</summary>
    internal static string ToLanguageCode(string? language)
    {
      if (string.IsNullOrWhiteSpace(language))
        return "en";

      var dash = language!.IndexOf('-');
      var code = (dash > 0 ? language.Substring(0, dash) : language).Trim().ToLowerInvariant();

      return code.Length == 0 ? "en" : code;
    }

    /// <summary>
    ///   Without an Oxford key there is no lemmatizer: the word is its own lemma. Wiktionary has
    ///   entries for inflected forms ("ran": past tense of run), so the lookup still works.
    /// </summary>
    internal static LemmatronResult IdentityLemma(string word, string language)
    {
      word = word.Trim();

      return new LemmatronResult
      {
        Metadata = new Metadata { Provider = "SuperMemoAssistant" },
        Results = new[]
        {
          new HeadwordLemmatron
          {
            Id       = word,
            Word     = word,
            Language = language,
            Type     = "headword",
            LexicalEntries = new[]
            {
              new LemmatronLexicalEntry
              {
                Text         = word,
                Language     = language,
                InflectionOf = new[] { new InflectionOrCategory { Id = word, Text = word } }
              }
            }
          }
        }
      };
    }

    /// <summary>Attribution line appended to the rendered definition (shown and inserted into elements).</summary>
    internal static string AttributionHtml(Metadata? metadata)
    {
      if (string.IsNullOrWhiteSpace(metadata?.Provider))
        return string.Empty;

      var sb = new StringBuilder("<p class=\"dictionary-source\" style=\"font-size: 0.8em; color: #666\">Source: ");

      AppendLink(sb, metadata!.Provider, metadata.SourceUrl);

      if (string.IsNullOrWhiteSpace(metadata.License) == false)
      {
        sb.Append(" (");
        AppendLink(sb, metadata.License, metadata.LicenseUrl);
        sb.Append(')');
      }

      return sb.Append("</p>").ToString();
    }

    /// <summary>Inserts the attribution before &lt;/body&gt;, or at the end when the template has no body.</summary>
    internal static string AppendAttribution(string html, Metadata? metadata)
    {
      var attribution = AttributionHtml(metadata);

      if (attribution.Length == 0)
        return html;

      var idx = html.LastIndexOf("</body>", System.StringComparison.OrdinalIgnoreCase);

      return idx < 0
        ? html + attribution
        : html.Insert(idx, attribution + "\r\n");
    }

    private static void AppendLink(StringBuilder sb, string text, string? url)
    {
      if (string.IsNullOrWhiteSpace(url))
      {
        sb.Append(WebUtility.HtmlEncode(text));
        return;
      }

      sb.Append("<a href=\"").Append(WebUtility.HtmlEncode(url)).Append("\">").Append(WebUtility.HtmlEncode(text)).Append("</a>");
    }

    private static EntryResult Failure(string message) =>
      new() { ErrorMessage = message, Results = new HeadwordEntry[0] };
  }
}
