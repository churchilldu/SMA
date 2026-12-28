#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Anotar.Serilog;
using SuperMemoAssistant.Plugins.Dictionary.Interop.OxfordDictionaries.Models;

namespace SuperMemoAssistant.Plugins.Dictionary.Providers
{
  /// <summary>
  ///   Definitions from the Wikimedia REST API of the English Wiktionary
  ///   (https://en.wiktionary.org/api/rest_v1/page/definition/{word}). No key needed. Content is CC BY-SA.
  /// </summary>
  internal sealed class WiktionaryProvider : IDefinitionProvider
  {
    public const string ProviderName = "Wiktionary";
    public const string License      = "CC BY-SA 4.0";
    public const string LicenseUrl   = "https://creativecommons.org/licenses/by-sa/4.0/";
    public const string BaseUrl      = "https://en.wiktionary.org/api/rest_v1/page/definition/";

    private readonly HttpClient _http;

    public WiktionaryProvider(HttpClient http)
    {
      _http = http;
    }

    public string Name => ProviderName;

    public async Task<ProviderResult> LookupAsync(string word, string language, CancellationToken ct)
    {
      var title  = ToTitle(word);
      var result = await LookupTitleAsync(title, language, ct).ConfigureAwait(false);

      // Page titles are case-sensitive: a capitalized word at the start of a sentence is usually the lowercase entry.
      var lower = title.ToLowerInvariant();

      if (result.Outcome == LookupOutcome.NotFound && lower != title)
        result = await LookupTitleAsync(lower, language, ct).ConfigureAwait(false);

      return result;
    }

    private async Task<ProviderResult> LookupTitleAsync(string title, string language, CancellationToken ct)
    {
      var (outcome, body, detail) =
        await DictionaryHttp.GetAsync(_http, ProviderName, BaseUrl + Uri.EscapeDataString(title), ct).ConfigureAwait(false);

      switch (outcome)
      {
        case LookupOutcome.Found:
          return Parse(body!, title, language);

        case LookupOutcome.Failed:
          return ProviderResult.Failed(detail ?? ProviderName);

        case LookupOutcome.Offline:
          return ProviderResult.Offline();

        default:
          return ProviderResult.NotFound();
      }
    }

    /// <summary>Maps the JSON of the definition endpoint into an <see cref="EntryResult" />.</summary>
    public static ProviderResult Parse(string json, string title, string language)
    {
      try
      {
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.ValueKind != JsonValueKind.Object
          || doc.RootElement.TryGetProperty(language, out var items) == false
          || items.ValueKind != JsonValueKind.Array)
          return ProviderResult.NotFound();

        var word           = title.Replace('_', ' ');
        var lexicalEntries = new List<LexicalEntry>();

        foreach (var item in items.EnumerateArray())
        {
          var senses = new List<Sense>();

          if (item.TryGetProperty("definitions", out var definitions) && definitions.ValueKind == JsonValueKind.Array)
            foreach (var def in definitions.EnumerateArray())
            {
              var text = HtmlText.ToPlainText(GetString(def, "definition"));

              if (text.Length == 0)
                continue;

              var examples = ReadExamples(def);

              senses.Add(new Sense
              {
                Definitions = new[] { text },
                Examples    = examples.Count == 0 ? null : examples.Select(e => new Example { Text = e }).ToArray()
              });
            }

          if (senses.Count == 0)
            continue;

          var partOfSpeech = GetString(item, "partOfSpeech");

          lexicalEntries.Add(new LexicalEntry
          {
            Text     = word,
            Language = language,
            LexicalCategory = string.IsNullOrWhiteSpace(partOfSpeech)
              ? null
              : new TextDTO { Id = partOfSpeech!.ToLowerInvariant(), Text = partOfSpeech },
            Entries = new[] { new Entry { Senses = senses.ToArray() } }
          });
        }

        if (lexicalEntries.Count == 0)
          return ProviderResult.NotFound();

        return ProviderResult.Found(new EntryResult
        {
          Metadata = new Metadata
          {
            Provider   = ProviderName,
            SourceUrl  = "https://en.wiktionary.org/wiki/" + Uri.EscapeDataString(title),
            License    = License,
            LicenseUrl = LicenseUrl
          },
          Results = new[]
          {
            new HeadwordEntry
            {
              Id             = word,
              Word           = word,
              Language       = language,
              Type           = "headword",
              LexicalEntries = lexicalEntries.OrderBy(e => PartOfSpeechRank(e.LexicalCategory?.Text)).ToArray()
            }
          }
        });
      }
      catch (JsonException ex)
      {
        LogTo.Warning(ex, "Wiktionary returned data that could not be read for {Title}", title);
        return ProviderResult.Failed("Wiktionary: unreadable answer");
      }
    }

    private static List<string> ReadExamples(JsonElement def)
    {
      var examples = new List<string>();

      if (def.TryGetProperty("examples", out var html) && html.ValueKind == JsonValueKind.Array)
        examples.AddRange(html.EnumerateArray()
                              .Where(e => e.ValueKind == JsonValueKind.String)
                              .Select(e => HtmlText.ToPlainText(e.GetString())));

      else if (def.TryGetProperty("parsedExamples", out var parsed) && parsed.ValueKind == JsonValueKind.Array)
        examples.AddRange(parsed.EnumerateArray()
                                .Where(e => e.ValueKind == JsonValueKind.Object)
                                .Select(e => HtmlText.ToPlainText(GetString(e, "example"))));

      examples.RemoveAll(e => e.Length == 0);
      return examples;
    }

    internal static string? GetString(JsonElement element, string property) =>
      element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
        ? value.GetString()
        : null;

    private static readonly string[] CommonPartsOfSpeech =
      { "noun", "verb", "adjective", "adverb", "pronoun", "preposition", "conjunction", "interjection", "determiner", "article", "phrase", "proper noun" };

    /// <summary>Common parts of speech first: Wiktionary lists entries such as "Symbol" (an ISO code) before the verb of "ran".</summary>
    internal static int PartOfSpeechRank(string? partOfSpeech)
    {
      var rank = Array.IndexOf(CommonPartsOfSpeech, partOfSpeech?.ToLowerInvariant());

      return rank < 0 ? CommonPartsOfSpeech.Length : rank;
    }

    /// <summary>Wiki page titles use underscores for spaces.</summary>
    internal static string ToTitle(string word) => word.Trim().Replace(' ', '_');
  }
}
