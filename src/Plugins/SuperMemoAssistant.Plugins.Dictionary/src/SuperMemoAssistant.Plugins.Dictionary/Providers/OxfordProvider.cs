#nullable enable

using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Anotar.Serilog;
using SuperMemoAssistant.Plugins.Dictionary.OxfordDictionaries;

namespace SuperMemoAssistant.Plugins.Dictionary.Providers
{
  /// <summary>
  ///   Optional Oxford Dictionaries API source. Used only when the user entered an app id and key in
  ///   the settings (Oxford sells the API as paid plans). Failures fall back to the keyless sources.
  /// </summary>
  internal sealed class OxfordProvider : IDefinitionProvider
  {
    private readonly OxfordDictionaryClient _client;
    private readonly string                 _oxfordLanguage;

    /// <param name="client">The Oxford client, already authenticated.</param>
    /// <param name="oxfordLanguage">The Oxford language id, for example "en-gb".</param>
    public OxfordProvider(OxfordDictionaryClient client, string oxfordLanguage)
    {
      _client         = client;
      _oxfordLanguage = oxfordLanguage;
    }

    public string Name => "Oxford Dictionaries";

    public async Task<ProviderResult> LookupAsync(string word, string language, CancellationToken ct)
    {
      try
      {
        var entry = await _client.LookupEntry(ct, word, _oxfordLanguage).ConfigureAwait(false);

        ct.ThrowIfCancellationRequested();

        if (entry?.Results == null || entry.Results.Any() == false)
          return ProviderResult.NotFound();

        entry.Metadata ??= new Interop.OxfordDictionaries.Models.Metadata();

        if (string.IsNullOrWhiteSpace(entry.Metadata.Provider))
          entry.Metadata.Provider = Name;

        return ProviderResult.Found(entry);
      }
      catch (OperationCanceledException) when (ct.IsCancellationRequested)
      {
        throw;
      }
      catch (Exception ex)
      {
        LogTo.Warning(ex, "Oxford Dictionaries lookup failed for {Word}; using Wiktionary instead", word);
        return ProviderResult.Failed("Oxford Dictionaries");
      }
    }
  }
}
