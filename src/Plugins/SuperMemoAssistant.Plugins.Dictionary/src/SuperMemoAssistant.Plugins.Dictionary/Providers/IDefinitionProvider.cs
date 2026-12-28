#nullable enable

using System.Threading;
using System.Threading.Tasks;
using SuperMemoAssistant.Plugins.Dictionary.Interop.OxfordDictionaries.Models;

namespace SuperMemoAssistant.Plugins.Dictionary.Providers
{
  internal enum LookupOutcome
  {
    Found,
    NotFound,

    /// <summary>The service could not be reached (no internet, DNS failure, timeout).</summary>
    Offline,

    /// <summary>The service answered with an error (HTTP 429, 5xx, bad data...).</summary>
    Failed
  }

  internal sealed class ProviderResult
  {
    private ProviderResult(LookupOutcome outcome, EntryResult? entry, string? detail)
    {
      Outcome = outcome;
      Entry   = entry;
      Detail  = detail;
    }

    public LookupOutcome Outcome { get; }
    public EntryResult?  Entry   { get; }

    /// <summary>Short reason for <see cref="LookupOutcome.Failed" />, for example "HTTP 503".</summary>
    public string? Detail { get; }

    public static ProviderResult Found(EntryResult entry)  => new(LookupOutcome.Found, entry, null);
    public static ProviderResult NotFound()                => new(LookupOutcome.NotFound, null, null);
    public static ProviderResult Offline()                 => new(LookupOutcome.Offline, null, null);
    public static ProviderResult Failed(string detail)     => new(LookupOutcome.Failed, null, detail);
  }

  /// <summary>A source of definitions. Implementations map their data into the Oxford models of Dictionary.Interop.</summary>
  internal interface IDefinitionProvider
  {
    string Name { get; }

    /// <summary>
    ///   Looks up <paramref name="word" />. Only throws <see cref="System.OperationCanceledException" />
    ///   when <paramref name="ct" /> is cancelled; every other failure is a <see cref="ProviderResult" />.
    /// </summary>
    /// <param name="word">The word, as selected by the user (trimmed).</param>
    /// <param name="language">Two-letter language code, for example "en".</param>
    /// <param name="ct">Cancellation token.</param>
    Task<ProviderResult> LookupAsync(string word, string language, CancellationToken ct);
  }
}
