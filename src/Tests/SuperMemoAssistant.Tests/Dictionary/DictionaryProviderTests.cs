// The keyless dictionary sources: JSON mapping of Wiktionary and dictionaryapi.dev, the fallback order,
// and the messages the user sees. A fake HttpMessageHandler stands in for the network.
namespace SuperMemoAssistant.Tests.Dictionary;

using System.Net;
using System.Net.Http;
using System.Text;
using SuperMemoAssistant.Plugins.Dictionary.Interop;
using SuperMemoAssistant.Plugins.Dictionary.Interop.OxfordDictionaries.Models;
using SuperMemoAssistant.Plugins.Dictionary.Providers;
using Xunit;

public sealed class DictionaryProviderTests
{
  // Trimmed from https://en.wiktionary.org/api/rest_v1/page/definition/hello
  private const string WiktionaryHello = """
    {
      "en": [
        {
          "partOfSpeech": "Interjection",
          "language": "English",
          "definitions": [
            {
              "definition": "A <a rel=\"mw:WikiLink\" href=\"/wiki/greeting\" title=\"greeting\">greeting</a> said when <b>meeting</b> someone &amp; such.",
              "examples": [ "<b>Hello</b>, everyone." ]
            },
            { "definition": "" },
            {
              "definition": "<span class=\"use-with-mention\">Used to answer the <a rel=\"mw:WikiLink\" href=\"/wiki/telephone\">telephone</a>.</span>",
              "parsedExamples": [ { "example": "<i>Hello?</i> Who is this?" } ]
            }
          ]
        },
        {
          "partOfSpeech": "Noun",
          "language": "English",
          "definitions": [ { "definition": "\"Hello!\" or an equivalent greeting.<style>.x{}</style>" } ]
        }
      ],
      "fr": [
        { "partOfSpeech": "Interjection", "language": "French", "definitions": [ { "definition": "hello (French)" } ] }
      ]
    }
    """;

  // Trimmed from https://api.dictionaryapi.dev/api/v2/entries/en/hello
  private const string FreeDictionaryHello = """
    [
      {
        "word": "hello",
        "phonetic": "/həˈləʊ/",
        "phonetics": [
          { "audio": "https://api.dictionaryapi.dev/media/pronunciations/en/hello-au.mp3" },
          { "text": "/həˈləʊ/", "audio": "https://api.dictionaryapi.dev/media/pronunciations/en/hello-uk.mp3" },
          { "text": "/hɛˈloʊ/", "audio": "" }
        ],
        "meanings": [
          {
            "partOfSpeech": "noun",
            "definitions": [ { "definition": "\"Hello!\" or an equivalent greeting.", "synonyms": [ "greeting" ], "antonyms": [] } ]
          },
          {
            "partOfSpeech": "interjection",
            "definitions": [ { "definition": "A greeting (salutation) said when meeting someone.", "example": "Hello, everyone." } ]
          }
        ],
        "license": { "name": "CC BY-SA 3.0", "url": "https://creativecommons.org/licenses/by-sa/3.0" },
        "sourceUrls": [ "https://en.wiktionary.org/wiki/hello" ]
      }
    ]
    """;

  private const string FreeDictionaryNotFound =
    """{"title":"No Definitions Found","message":"Sorry pal, we couldn't find definitions for the word you were looking for.","resolution":"You can try the search again at later time or head to the web instead."}""";

  private const string WiktionaryNotFound =
    """{"type":"https://mediawiki.org/wiki/HyperSwitch/errors/not_found","title":"Not found.","method":"get","detail":"Page or revision not found.","uri":"/en.wiktionary.org/v1/page/definition/xyzzyq"}""";

  private const string WiktionaryUrl = WiktionaryProvider.BaseUrl;
  private const string FreeUrl       = FreeDictionaryProvider.BaseUrl;

  [Fact]
  public void Wiktionary_StripsHtml_AndMapsPartsOfSpeech()
  {
    var result = WiktionaryProvider.Parse(WiktionaryHello, "hello", "en");

    Assert.Equal(LookupOutcome.Found, result.Outcome);
    var headword = Assert.Single(result.Entry!.Results);
    Assert.Equal("hello", headword.Word);
    Assert.Equal(["Noun", "Interjection"], headword.LexicalEntries.Select(l => l.LexicalCategory.Text));

    var senses = headword.LexicalEntries[1].Entries.Single().Senses;
    Assert.Equal(2, senses.Length); // the empty definition is skipped
    Assert.Equal("A greeting said when meeting someone & such.", senses[0].Definitions.Single());
    Assert.Equal("Hello, everyone.", senses[0].Examples.Single().Text);
    Assert.Equal("Used to answer the telephone.", senses[1].Definitions.Single());
    Assert.Equal("Hello? Who is this?", senses[1].Examples.Single().Text);
    Assert.Equal("\"Hello!\" or an equivalent greeting.", headword.LexicalEntries[0].Entries.Single().Senses.Single().Definitions.Single());

    Assert.Equal("Wiktionary", result.Entry.Metadata.Provider);
    Assert.Equal("https://en.wiktionary.org/wiki/hello", result.Entry.Metadata.SourceUrl);
    Assert.StartsWith("CC BY-SA", result.Entry.Metadata.License);
  }

  [Fact]
  public void Wiktionary_ListsCommonPartsOfSpeechBeforeSymbols()
  {
    const string ran = """
      { "en": [
        { "partOfSpeech": "Symbol", "language": "English", "definitions": [ { "definition": "ISO 639-3 language code for Riantana." } ] },
        { "partOfSpeech": "Verb", "language": "English", "definitions": [ { "definition": "simple past of run" } ] }
      ] }
      """;

    var headword = Assert.Single(WiktionaryProvider.Parse(ran, "ran", "en").Entry!.Results);

    Assert.Equal(["Verb", "Symbol"], headword.LexicalEntries.Select(l => l.LexicalCategory.Text));
  }

  [Fact]
  public void Wiktionary_OnlyOtherLanguages_IsNotFound()
  {
    Assert.Equal(LookupOutcome.NotFound, WiktionaryProvider.Parse(WiktionaryHello, "hello", "de").Outcome);
    Assert.Equal(LookupOutcome.Found, WiktionaryProvider.Parse(WiktionaryHello, "hello", "fr").Outcome);
  }

  [Fact]
  public void Wiktionary_BadJson_IsAFailure()
  {
    Assert.Equal(LookupOutcome.Failed, WiktionaryProvider.Parse("<html>oops", "hello", "en").Outcome);
  }

  [Fact]
  public void FreeDictionary_MapsIpaAudioAndMeanings()
  {
    var result = FreeDictionaryProvider.Parse(FreeDictionaryHello, "hello");

    Assert.Equal(LookupOutcome.Found, result.Outcome);
    var headword = Assert.Single(result.Entry!.Results);
    Assert.Equal(["həˈləʊ", "hɛˈloʊ"], headword.Pronunciations.Select(p => p.PhoneticSpelling));
    Assert.Equal("https://api.dictionaryapi.dev/media/pronunciations/en/hello-uk.mp3", headword.Pronunciations[0].AudioFile);
    Assert.Null(headword.Pronunciations[1].AudioFile);

    Assert.Equal(["noun", "interjection"], headword.LexicalEntries.Select(l => l.LexicalCategory.Text));
    var interjection = headword.LexicalEntries[1].Entries.Single().Senses.Single();
    Assert.Equal("A greeting (salutation) said when meeting someone.", interjection.Definitions.Single());
    Assert.Equal("Hello, everyone.", interjection.Examples.Single().Text);
    Assert.Same(headword.Pronunciations, headword.LexicalEntries[0].Pronunciations);

    Assert.Equal("CC BY-SA 3.0", result.Entry.Metadata.License);
    Assert.Equal("https://en.wiktionary.org/wiki/hello", result.Entry.Metadata.SourceUrl);
  }

  [Fact]
  public void FreeDictionary_NotFoundObject_IsNotFound()
  {
    Assert.Equal(LookupOutcome.NotFound, FreeDictionaryProvider.Parse(FreeDictionaryNotFound, "xyzzyq").Outcome);
  }

  [Fact]
  public async Task Lookup_UsesWiktionary_AndAddsIpaFromFreeDictionary()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.OK, WiktionaryHello)
                  .Respond(FreeUrl + "hello", HttpStatusCode.OK, FreeDictionaryHello);
    var lookup = CreateLookup(handler);

    var entry = await lookup.LookupEntryAsync("hello", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Null(entry.ErrorMessage);
    Assert.Equal("Wiktionary", entry.Metadata.Provider);
    Assert.All(entry.Results.Single().LexicalEntries, l => Assert.Equal("həˈləʊ", l.Pronunciations[0].PhoneticSpelling));

    // Wikimedia etiquette: a descriptive User-Agent that names the app, and nothing about the user.
    Assert.All(handler.UserAgents, ua => Assert.StartsWith("SuperMemoAssistant/", ua));
    Assert.All(handler.UserAgents, ua => Assert.Contains("(https://github.com/sm18lr88/SMA)", ua));
  }

  [Fact]
  public async Task Lookup_WiktionaryNotFound_FallsBackToFreeDictionary()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.NotFound, WiktionaryNotFound)
                  .Respond(FreeUrl + "hello", HttpStatusCode.OK, FreeDictionaryHello);

    var entry = await CreateLookup(handler).LookupEntryAsync("hello", "en-us", null, TestContext.Current.CancellationToken);

    Assert.Null(entry.ErrorMessage);
    Assert.Equal(FreeDictionaryProvider.ProviderName, entry.Metadata.Provider);
    Assert.Equal(2, entry.Results.Single().LexicalEntries.Length);
  }

  [Fact]
  public async Task Lookup_WiktionaryServerError_FallsBackToFreeDictionary()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.TooManyRequests, "")
                  .Respond(FreeUrl + "hello", HttpStatusCode.OK, FreeDictionaryHello);

    var entry = await CreateLookup(handler).LookupEntryAsync("hello", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Null(entry.ErrorMessage);
    Assert.Equal(FreeDictionaryProvider.ProviderName, entry.Metadata.Provider);
  }

  [Fact]
  public async Task Lookup_NotFoundAnywhere_SaysSo()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "xyzzyq", HttpStatusCode.NotFound, WiktionaryNotFound)
                  .Respond(FreeUrl + "xyzzyq", HttpStatusCode.NotFound, FreeDictionaryNotFound);

    var entry = await CreateLookup(handler).LookupEntryAsync("xyzzyq", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Equal(DictionaryConst.NotFoundMessage("xyzzyq"), entry.ErrorMessage);
    Assert.Empty(entry.Results);
  }

  [Fact]
  public async Task Lookup_WiktionaryNotFound_FallbackUnreachable_IsStillNotFound()
  {
    // dictionaryapi.dev sometimes times out (HTTP 522) on unknown words; Wiktionary's 404 is the answer.
    var handler = new FakeHandler().Respond(WiktionaryUrl + "xyzzyq", HttpStatusCode.NotFound, WiktionaryNotFound);

    var entry = await CreateLookup(handler).LookupEntryAsync("xyzzyq", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Equal(DictionaryConst.NotFoundMessage("xyzzyq"), entry.ErrorMessage);
  }

  [Fact]
  public async Task Lookup_Offline_ShowsTheInternetNotice()
  {
    var handler = new FakeHandler(); // every request fails like a missing network

    var entry = await CreateLookup(handler).LookupEntryAsync("hello", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Contains(DictionaryConst.OfflineMessage, entry.ErrorMessage);
    Assert.Contains(DictionaryConst.InternetNotice, entry.ErrorMessage);
  }

  [Fact]
  public async Task Lookup_ServiceError_IsReported_AndNotCached()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.ServiceUnavailable, "")
                  .Respond(FreeUrl + "hello", HttpStatusCode.NotFound, FreeDictionaryNotFound);
    var lookup = CreateLookup(handler);

    var entry = await lookup.LookupEntryAsync("hello", "en-gb", null, TestContext.Current.CancellationToken);
    Assert.Equal(DictionaryConst.ServiceErrorMessage("Wiktionary: HTTP 503"), entry.ErrorMessage);

    await lookup.LookupEntryAsync("hello", "en-gb", null, TestContext.Current.CancellationToken);
    Assert.Equal(4, handler.Requests.Count);
  }

  [Fact]
  public async Task Lookup_CachesResultsForTheSession()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.OK, WiktionaryHello)
                  .Respond(FreeUrl + "hello", HttpStatusCode.OK, FreeDictionaryHello);
    var lookup = CreateLookup(handler);

    var first  = await lookup.LookupEntryAsync("hello", "en-gb", null, TestContext.Current.CancellationToken);
    var second = await lookup.LookupEntryAsync(" hello ", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Same(first, second);
    Assert.Equal(2, handler.Requests.Count);
  }

  [Fact]
  public async Task Lookup_CapitalizedWord_RetriesTheLowercaseWiktionaryPage()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "Hello", HttpStatusCode.NotFound, WiktionaryNotFound)
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.OK, WiktionaryHello)
                  .Respond(FreeUrl + "hello", HttpStatusCode.OK, FreeDictionaryHello);

    var entry = await CreateLookup(handler).LookupEntryAsync("Hello", "en-gb", null, TestContext.Current.CancellationToken);

    Assert.Null(entry.ErrorMessage);
    Assert.Equal("Wiktionary", entry.Metadata.Provider);
  }

  [Fact]
  public async Task Lookup_NonEnglish_UsesOnlyWiktionary()
  {
    var handler = new FakeHandler().Respond(WiktionaryUrl + "hello", HttpStatusCode.OK, WiktionaryHello);

    var entry = await CreateLookup(handler).LookupEntryAsync("hello", "fr", null, TestContext.Current.CancellationToken);

    Assert.Null(entry.ErrorMessage);
    Assert.Equal("fr", entry.Results.Single().Language);
    Assert.Equal([WiktionaryUrl + "hello"], handler.Requests);
  }

  [Fact]
  public async Task Lookup_PreferredSourceFound_SkipsTheKeylessSources()
  {
    var handler   = new FakeHandler();
    var preferred = new StubProvider(ProviderResult.Found(new EntryResult { Metadata = new Metadata { Provider = "Oxford" }, Results = [] }));

    var entry = await CreateLookup(handler).LookupEntryAsync("hello", "en-gb", preferred, TestContext.Current.CancellationToken);

    Assert.Equal("Oxford", entry.Metadata.Provider);
    Assert.Empty(handler.Requests);
  }

  [Fact]
  public async Task Lookup_PreferredSourceFails_FallsBackToWiktionary()
  {
    var handler = new FakeHandler()
                  .Respond(WiktionaryUrl + "hello", HttpStatusCode.OK, WiktionaryHello)
                  .Respond(FreeUrl + "hello", HttpStatusCode.OK, FreeDictionaryHello);

    var entry = await CreateLookup(handler).LookupEntryAsync("hello", "en-gb", new StubProvider(ProviderResult.Failed("Oxford")),
                                                             TestContext.Current.CancellationToken);

    Assert.Null(entry.ErrorMessage);
    Assert.Equal("Wiktionary", entry.Metadata.Provider);
  }

  [Fact]
  public void IdentityLemma_LetsTheExistingLookupFlowContinue()
  {
    var lemma = DictionaryLookup.IdentityLemma(" ran ", "en-gb");

    Assert.Equal("ran", lemma.Results[0].LexicalEntries[0].InflectionOf[0].Text);
  }

  [Theory]
  [InlineData("en-gb", "en")]
  [InlineData("en-us", "en")]
  [InlineData("es-", "es")]
  [InlineData("FR", "fr")]
  [InlineData(null, "en")]
  [InlineData("", "en")]
  public void LanguageCode_DropsTheRegion(string? language, string expected)
  {
    Assert.Equal(expected, DictionaryLookup.ToLanguageCode(language));
  }

  [Fact]
  public void Attribution_IsInsertedBeforeTheEndOfTheBody_AndEncoded()
  {
    var metadata = new Metadata
    {
      Provider   = "Wiktionary",
      SourceUrl  = "https://en.wiktionary.org/wiki/a&b",
      License    = "CC BY-SA 4.0",
      LicenseUrl = "https://creativecommons.org/licenses/by-sa/4.0/"
    };

    var html = DictionaryLookup.AppendAttribution("<html><body><h3>x</h3></body></html>", metadata);

    Assert.Equal(
      "<html><body><h3>x</h3><p class=\"dictionary-source\" style=\"font-size: 0.8em; color: #666\">Source: "
      + "<a href=\"https://en.wiktionary.org/wiki/a&amp;b\">Wiktionary</a> "
      + "(<a href=\"https://creativecommons.org/licenses/by-sa/4.0/\">CC BY-SA 4.0</a>)</p>\r\n</body></html>",
      html);
    Assert.Equal("plain", DictionaryLookup.AppendAttribution("plain", null));
  }

  [Fact]
  public void MessageHtml_EncodesTheMessage()
  {
    var html = DictionaryConst.MessageHtml("No definition found for \"<b>\".\nSecond line");

    Assert.Contains("No definition found for &quot;&lt;b&gt;&quot;.<br/>Second line", html);
  }

  private static DictionaryLookup CreateLookup(FakeHandler handler)
  {
    var http = DictionaryHttp.CreateClient(handler);
    return new DictionaryLookup(new WiktionaryProvider(http), new FreeDictionaryProvider(http));
  }

  private sealed class StubProvider(ProviderResult result) : IDefinitionProvider
  {
    public string Name => "Stub";

    public Task<ProviderResult> LookupAsync(string word, string language, CancellationToken ct) => Task.FromResult(result);
  }

  /// <summary>Answers known URLs; any other URL fails like an unreachable host.</summary>
  private sealed class FakeHandler : HttpMessageHandler
  {
    private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _responses = new(StringComparer.Ordinal);

    public List<string> Requests   { get; } = [];
    public List<string> UserAgents { get; } = [];

    public FakeHandler Respond(string url, HttpStatusCode status, string body)
    {
      _responses[url] = (status, body);
      return this;
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
      var url = request.RequestUri!.AbsoluteUri;

      lock (Requests)
      {
        Requests.Add(url);
        UserAgents.Add(request.Headers.UserAgent.ToString());
      }

      if (_responses.TryGetValue(url, out var r) == false)
        throw new HttpRequestException("No such host is known.", null, null);

      return Task.FromResult(new HttpResponseMessage(r.Status) { Content = new StringContent(r.Body, Encoding.UTF8, "application/json") });
    }
  }
}
