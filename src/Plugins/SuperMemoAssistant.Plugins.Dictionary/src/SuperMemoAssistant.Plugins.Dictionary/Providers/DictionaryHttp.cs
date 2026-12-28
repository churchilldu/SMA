#nullable enable

using System;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Anotar.Serilog;

namespace SuperMemoAssistant.Plugins.Dictionary.Providers
{
  /// <summary>Shared HTTP plumbing of the keyless providers.</summary>
  internal static class DictionaryHttp
  {
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    /// <summary>
    ///   Descriptive User-Agent, as Wikimedia's API etiquette asks. It names the app only, nothing about the user.
    /// </summary>
    public static string UserAgent { get; } =
      $"SuperMemoAssistant/{typeof(DictionaryHttp).Assembly.GetName().Version?.ToString(3) ?? "3"} (https://github.com/sm18lr88/SMA)";

    public static HttpClient CreateClient(HttpMessageHandler? handler = null)
    {
      var http = handler == null
        ? new HttpClient()
        : new HttpClient(handler, disposeHandler: false);

      http.Timeout = Timeout;
      http.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
      http.DefaultRequestHeaders.Accept.ParseAdd("application/json");

      return http;
    }

    /// <summary>
    ///   GETs <paramref name="url" />. Returns the body, or classifies the failure. Only
    ///   throws when <paramref name="ct" /> is cancelled.
    /// </summary>
    public static async Task<(LookupOutcome Outcome, string? Body, string? Detail)> GetAsync(
      HttpClient        http,
      string            source,
      string            url,
      CancellationToken ct,
      TimeSpan?         timeout = null)
    {
      using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

      if (timeout.HasValue)
        cts.CancelAfter(timeout.Value);

      try
      {
        using var response = await http.GetAsync(url, cts.Token).ConfigureAwait(false);

        if (response.StatusCode == HttpStatusCode.NotFound)
          return (LookupOutcome.NotFound, null, null);

        if (response.IsSuccessStatusCode == false)
        {
          var detail = $"{source}: HTTP {(int)response.StatusCode}";
          LogTo.Warning("Dictionary lookup failed. {Source} answered HTTP {Status} for {Url}", source, (int)response.StatusCode, url);
          return (LookupOutcome.Failed, null, detail);
        }

        var body = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);
        return (LookupOutcome.Found, body, null);
      }
      catch (OperationCanceledException) when (ct.IsCancellationRequested)
      {
        throw;
      }
      catch (OperationCanceledException ex)
      {
        // HttpClient.Timeout or the per-request timeout elapsed.
        LogTo.Warning(ex, "Dictionary lookup timed out. {Source} did not answer within {Timeout} for {Url}", source, timeout ?? http.Timeout, url);
        return (LookupOutcome.Offline, null, null);
      }
      catch (HttpRequestException ex)
      {
        // No HTTP response at all: no network, DNS failure, connection refused, TLS failure.
        LogTo.Warning(ex, "Dictionary lookup could not reach {Source} for {Url}", source, url);
        return (LookupOutcome.Offline, null, null);
      }
    }
  }

  /// <summary>Turns the small HTML fragments of the sources into plain text.</summary>
  internal static class HtmlText
  {
    private static readonly Regex DroppedBlocks = new(@"<(script|style)\b[^>]*>.*?</\1\s*>",
                                                      RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Tags       = new(@"<[^>]*>", RegexOptions.Singleline | RegexOptions.CultureInvariant);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    /// <summary>Removes tags (links keep their text), decodes entities and collapses whitespace.</summary>
    public static string ToPlainText(string? html)
    {
      if (string.IsNullOrEmpty(html))
        return string.Empty;

      var text = DroppedBlocks.Replace(html, " ");
      text = Tags.Replace(text, string.Empty);
      text = WebUtility.HtmlDecode(text);

      return Whitespace.Replace(text, " ").Trim();
    }
  }
}
