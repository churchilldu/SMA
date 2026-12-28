// Opt-in check of the dictionary sources against the real Wiktionary and dictionaryapi.dev endpoints.
// Runs only with SMA_DICTIONARY_LIVE=1 (it needs internet access). Writes a summary to %TEMP%\sma-dictionary-live.txt.
namespace SuperMemoAssistant.Tests.Dictionary;

using System.Text;
using SuperMemoAssistant.Plugins.Dictionary.Interop;
using SuperMemoAssistant.Plugins.Dictionary.Providers;
using Xunit;

public sealed class DictionaryLiveTests
{
  [Fact]
  public async Task RealEndpoints_FindWords_AndReportUnknownWords()
  {
    Assert.SkipUnless(Environment.GetEnvironmentVariable("SMA_DICTIONARY_LIVE") == "1", "Set SMA_DICTIONARY_LIVE=1 to call the real dictionary services.");

    using var http   = DictionaryHttp.CreateClient();
    var       lookup = new DictionaryLookup(new WiktionaryProvider(http), new FreeDictionaryProvider(http));
    var       report = new StringBuilder();

    foreach (var word in new[] { "serendipity", "ran", "xyzzyqwv" })
    {
      var watch = System.Diagnostics.Stopwatch.StartNew();
      var entry = await lookup.LookupEntryAsync(word, "en-gb", null, TestContext.Current.CancellationToken);
      var head  = entry.Results.FirstOrDefault();
      var first = head?.LexicalEntries.First();

      report.AppendLine($"{word} ({watch.ElapsedMilliseconds} ms): provider={entry.Metadata?.Provider ?? "-"} error={entry.ErrorMessage ?? "-"}");

      if (first != null)
        report.AppendLine($"  {first.LexicalCategory?.Text} /{first.Pronunciations?.FirstOrDefault()?.PhoneticSpelling}/ "
                          + $"{first.Entries[0].Senses[0].Definitions[0]} | entries={head!.LexicalEntries.Length}");

      if (word == "xyzzyqwv")
        Assert.Equal(DictionaryConst.NotFoundMessage(word), entry.ErrorMessage);
      else
        Assert.Null(entry.ErrorMessage);
    }

    File.WriteAllText(Path.Combine(Path.GetTempPath(), "sma-dictionary-live.txt"), report.ToString());
  }
}
