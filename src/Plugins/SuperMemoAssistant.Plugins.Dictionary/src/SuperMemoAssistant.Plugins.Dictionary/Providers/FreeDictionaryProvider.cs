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
  ///   Free Dictionary API (https://api.dictionaryapi.dev/api/v2/entries/en/{word}). No key needed.
  ///   English only. Gives IPA pronunciations and, as a fallback, definitions (taken from Wiktionary, CC BY-SA).
  /// </summary>
  internal sealed class FreeDictionaryProvider : IDefinitionProvider
  {
    public const string ProviderName = "Wiktionary via dictionaryapi.dev";
    public const string SourceName   = "dictionaryapi.dev";
    public const string BaseUrl      = "https://api.dictionaryapi.dev/api/v2/entries/en/";

    /// <summary>For unknown words the service sometimes answers only after ~20 s (HTTP 522), so it gets a shorter timeout.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(8);

    private readonly HttpClient _http;

    public FreeDictionaryProvider(HttpClient http)
    {
      _http = http;
    }

    public string Name => ProviderName;

    public async Task<ProviderResult> LookupAsync(string word, string language, CancellationToken ct)
    {
      if (language != "en")
        return ProviderResult.NotFound();

      var term = word.Trim().ToLowerInvariant();
      var (outcome, body, detail) =
        await DictionaryHttp.GetAsync(_http, SourceName, BaseUrl + Uri.EscapeDataString(term), ct, Timeout).ConfigureAwait(false);

      switch (outcome)
      {
        case LookupOutcome.Found:
          return Parse(body!, term);

        case LookupOutcome.Failed:
          return ProviderResult.Failed(detail ?? SourceName);

        case LookupOutcome.Offline:
          return ProviderResult.Offline();

        default:
          return ProviderResult.NotFound();
      }
    }

    /// <summary>Maps the JSON array of the entries endpoint into an <see cref="EntryResult" />.</summary>
    public static ProviderResult Parse(string json, string term)
    {
      try
      {
        using var doc = JsonDocument.Parse(json);

        if (doc.RootElement.ValueKind != JsonValueKind.Array)
          return ProviderResult.NotFound();

        var word           = term;
        var pronunciations = new List<Pronunciation>();
        var lexicalEntries = new List<LexicalEntry>();
        string? sourceUrl  = null;
        string? license    = null;
        string? licenseUrl = null;

        foreach (var entry in doc.RootElement.EnumerateArray())
        {
          if (entry.ValueKind != JsonValueKind.Object)
            continue;

          word = WiktionaryProvider.GetString(entry, "word") ?? word;

          AddPronunciation(pronunciations, WiktionaryProvider.GetString(entry, "phonetic"), null);

          if (entry.TryGetProperty("phonetics", out var phonetics) && phonetics.ValueKind == JsonValueKind.Array)
            foreach (var p in phonetics.EnumerateArray().Where(p => p.ValueKind == JsonValueKind.Object))
              AddPronunciation(pronunciations, WiktionaryProvider.GetString(p, "text"), WiktionaryProvider.GetString(p, "audio"));

          if (sourceUrl == null && entry.TryGetProperty("sourceUrls", out var urls) && urls.ValueKind == JsonValueKind.Array)
            sourceUrl = urls.EnumerateArray().Where(u => u.ValueKind == JsonValueKind.String).Select(u => u.GetString()).FirstOrDefault();

          if (license == null && entry.TryGetProperty("license", out var lic) && lic.ValueKind == JsonValueKind.Object)
          {
            license    = WiktionaryProvider.GetString(lic, "name");
            licenseUrl = WiktionaryProvider.GetString(lic, "url");
          }

          if (entry.TryGetProperty("meanings", out var meanings) && meanings.ValueKind == JsonValueKind.Array)
            foreach (var meaning in meanings.EnumerateArray().Where(m => m.ValueKind == JsonValueKind.Object))
            {
              var lexical = ParseMeaning(meaning, word);

              if (lexical != null)
                lexicalEntries.Add(lexical);
            }
        }

        if (lexicalEntries.Count == 0 && pronunciations.Count == 0)
          return ProviderResult.NotFound();

        var prons = pronunciations.Count == 0 ? null : pronunciations.ToArray();

        foreach (var lexical in lexicalEntries)
          lexical.Pronunciations = prons;

        return ProviderResult.Found(new EntryResult
        {
          Metadata = new Metadata
          {
            Provider   = ProviderName,
            SourceUrl  = sourceUrl,
            License    = license ?? WiktionaryProvider.License,
            LicenseUrl = licenseUrl ?? WiktionaryProvider.LicenseUrl
          },
          Results = new[]
          {
            new HeadwordEntry
            {
              Id             = word,
              Word           = word,
              Language       = "en",
              Type           = "headword",
              Pronunciations = prons,
              LexicalEntries = lexicalEntries.ToArray()
            }
          }
        });
      }
      catch (JsonException ex)
      {
        LogTo.Warning(ex, "dictionaryapi.dev returned data that could not be read for {Term}", term);
        return ProviderResult.Failed("dictionaryapi.dev: unreadable answer");
      }
    }

    private static LexicalEntry? ParseMeaning(JsonElement meaning, string word)
    {
      var senses = new List<Sense>();

      if (meaning.TryGetProperty("definitions", out var definitions) && definitions.ValueKind == JsonValueKind.Array)
        foreach (var def in definitions.EnumerateArray().Where(d => d.ValueKind == JsonValueKind.Object))
        {
          var text = HtmlText.ToPlainText(WiktionaryProvider.GetString(def, "definition"));

          if (text.Length == 0)
            continue;

          var example = HtmlText.ToPlainText(WiktionaryProvider.GetString(def, "example"));

          senses.Add(new Sense
          {
            Definitions = new[] { text },
            Examples    = example.Length == 0 ? null : new[] { new Example { Text = example } }
          });
        }

      if (senses.Count == 0)
        return null;

      var partOfSpeech = WiktionaryProvider.GetString(meaning, "partOfSpeech");

      return new LexicalEntry
      {
        Text     = word,
        Language = "en",
        LexicalCategory = string.IsNullOrWhiteSpace(partOfSpeech)
          ? null
          : new TextDTO { Id = partOfSpeech!.ToLowerInvariant(), Text = partOfSpeech },
        Entries = new[] { new Entry { Senses = senses.ToArray() } }
      };
    }

    private static void AddPronunciation(List<Pronunciation> list, string? ipa, string? audio)
    {
      // The template adds the slashes; the API includes them ("/həˈləʊ/").
      var text = ipa?.Trim().Trim('/', '[', ']').Trim();

      if (string.IsNullOrEmpty(text))
        return;

      var existing = list.FirstOrDefault(p => p.PhoneticSpelling == text);

      if (existing != null)
      {
        if (string.IsNullOrWhiteSpace(existing.AudioFile) && string.IsNullOrWhiteSpace(audio) == false)
          existing.AudioFile = audio;
        return;
      }

      list.Add(new Pronunciation
      {
        PhoneticNotation = "IPA",
        PhoneticSpelling = text,
        AudioFile        = string.IsNullOrWhiteSpace(audio) ? null : audio
      });
    }
  }
}
