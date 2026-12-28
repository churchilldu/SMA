#region License & Metadata

// The MIT License (MIT)
// 
// Permission is hereby granted, free of charge, to any person obtaining a
// copy of this software and associated documentation files (the "Software"),
// to deal in the Software without restriction, including without limitation
// the rights to use, copy, modify, merge, publish, distribute, sublicense,
// and/or sell copies of the Software, and to permit persons to whom the
// Software is furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING
// FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER
// DEALINGS IN THE SOFTWARE.
// 
// 
// Created On:   2020/01/13 16:51
// Modified On:  2020/01/15 17:24
// Modified By:  Alexis

#endregion




using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Anotar.Serilog;
using PluginManager.Interop.Sys;
using Stubble.Core;
using Stubble.Core.Builders;
using Stubble.Core.Exceptions;
using Stubble.Helpers;
using SuperMemoAssistant.Extensions;
using SuperMemoAssistant.Interop.SuperMemo.Elements.Types;
using SuperMemoAssistant.Plugins.Dictionary.Interop;
using SuperMemoAssistant.Plugins.Dictionary.Interop.OxfordDictionaries.Models;
using SuperMemoAssistant.Plugins.Dictionary.OxfordDictionaries;
using SuperMemoAssistant.Plugins.Dictionary.Providers;
using SuperMemoAssistant.Services;
using SuperMemoAssistant.Sys.Remoting;

namespace SuperMemoAssistant.Plugins.Dictionary
{
  internal class DictionaryService : PerpetualMarshalByRefObject, IDictionaryService
  {
    #region Properties & Fields - Non-Public

    private static DictCfg                Config           => Svc<DictionaryPlugin>.Plugin.Config;
    private OxfordDictionaryClient OxfordDictClient { get; }
    private StubbleVisitorRenderer MustacheEngine   { get; }
    private HttpClient             Http             { get; }
    private DictionaryLookup       Lookup           { get; }

    /// <summary>Oxford is an optional, paid source: used only when the user entered both an app id and key.</summary>
    private static bool OxfordConfigured =>
      string.IsNullOrWhiteSpace(Config.AppKey) == false
      && string.IsNullOrWhiteSpace(Config.AppId) == false;

    #endregion




    #region Constructors

    /// <inheritdoc />
    public DictionaryService()
    {
      OxfordDictClient = new OxfordDictionaryClient();
      MustacheEngine   = CreateStubbleVisitor();
      Http             = DictionaryHttp.CreateClient();
      Lookup           = new DictionaryLookup(new WiktionaryProvider(Http), new FreeDictionaryProvider(Http));
    }

    #endregion




    #region Properties Impl - Public

    /// <inheritdoc />
    /// <remarks>The keyless sources need no credentials, so lookups are always available.</remarks>
    public bool CredentialsAvailable => true;

    /// <inheritdoc />
    public IElement RootElement => Config.RootDictElement ?? Svc.SM.Registry.Element.Root;

    /// <inheritdoc />
    public string Layout => Config.Layout;
    /// <inheritdoc />
    public double ExtractPriority => Config.ExtractPriority;
    /// <inheritdoc />
    public OxfordDictionary DefaultDictionary =>
      Config.DefaultLanguage ?? DictionaryConst.DefaultDictionary;

    #endregion




    #region Methods

    private static StubbleVisitorRenderer CreateStubbleVisitor()
    {
      var helpers = new Helpers()
        .Register<string>("F_Escape", (_, str) => str.HtmlEncode());

      return new StubbleBuilder()
             .Configure(conf => conf.AddHelpers(helpers))
             .Build();
    }

    #endregion




    #region Methods Impl

    /// <inheritdoc />
    [LogToErrorOnException]
    public RemoteTask<EntryResult> LookupEntry(RemoteCancellationToken ct,
                                               string                  word,
                                               string                  language = "en-gb")
    {
      if (DictionaryConst.AllMonolingualLanguages.Contains(language) == false)
      {
        LogTo.Warning("Invalid language requested: {Language}", language);
        // ReSharper disable once LocalizableElement
        throw new ArgumentException($"Invalid language requested: {language}", nameof(language));
      }

      return LookupEntryAsync(ct.Token(), word, language);
    }

    private async Task<EntryResult> LookupEntryAsync(CancellationToken ct, string word, string language)
    {
      if (string.IsNullOrWhiteSpace(word))
        return new EntryResult { ErrorMessage = DictionaryConst.NotFoundMessage(word ?? string.Empty), Results = new HeadwordEntry[0] };

      IDefinitionProvider oxford = null;

      if (OxfordConfigured)
      {
        OxfordDictClient.SetAuthentication(Config.AppId, Config.AppKey);
        oxford = new OxfordProvider(OxfordDictClient, language);
      }

      try
      {
        return await Lookup.LookupEntryAsync(word, language, oxford, ct);
      }
      catch (OperationCanceledException) when (ct.IsCancellationRequested)
      {
        // The lookup window was closed.
        return null;
      }
    }

    /// <inheritdoc />
    [LogToErrorOnException]
    public RemoteTask<LemmatronResult> LookupLemma(RemoteCancellationToken ct,
                                                   string                  word,
                                                   string                  language = "en-gb")
    {
      if (DictionaryConst.AllMonolingualLanguages.Contains(language) == false)
      {
        LogTo.Warning("Invalid language requested: {Language}", language);
        // ReSharper disable once LocalizableElement
        throw new ArgumentException($"Invalid language requested: {language}", nameof(language));
      }

      return LookupLemmaAsync(ct.Token(), word, language);
    }

    private async Task<LemmatronResult> LookupLemmaAsync(CancellationToken ct, string word, string language)
    {
      if (OxfordConfigured)
        try
        {
          OxfordDictClient.SetAuthentication(Config.AppId, Config.AppKey);

          var lemmas = await OxfordDictClient.LookupLemma(ct, word, language);

          if (lemmas?.Results?.FirstOrDefault()?.LexicalEntries?.FirstOrDefault()?.InflectionOf?.Any() == true)
            return lemmas;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
          LogTo.Warning(ex, "Oxford Dictionaries lemma lookup failed for {Word}; looking up the word as selected", word);
        }

      // Without Oxford there is no lemmatizer: the selected word is looked up as is.
      return DictionaryLookup.IdentityLemma(word ?? string.Empty, language);
    }

    [LogToErrorOnException]
    public RemoteTask<List<OxfordDictionary>> GetAvailableDictionaries(RemoteCancellationToken ct)
    {
      OxfordDictClient.SetAuthentication(Config.AppId,
                                         Config.AppKey);

      return OxfordDictClient.GetAvailableDictionaries(ct.Token());
    }

    // The attribution is added after the user template, so that customized templates also credit the source.
    private async Task<string> RenderWithAttributionAsync(EntryResult entryResult)
    {
      // Templates saved before 3.2 bind the misspelled "Exemples", so their examples never showed.
      var template = Config.RenderTemplate?.Replace("Exemples", "Examples") ?? DictionaryConst.DefinitionRenderTemplate;
      var html     = await MustacheEngine.RenderAsync(template, entryResult);

      return DictionaryLookup.AppendAttribution(html, entryResult.Metadata);
    }

    /// <inheritdoc />
    [LogToErrorOnException]
    public RemoteTask<string> ApplyUserTemplate(EntryResult entryResult)
    {
      // Stubble.Helpers (F_Escape) only works with the visitor renderer, so templates are not compiled.
      return RenderWithAttributionAsync(entryResult)
                           .ConfigureRemoteTask(ex =>
                           {
                             switch (ex)
                             {
                               case StubbleException stubbleException:
                                 LogTo.Warning(stubbleException, @"Mustache rendering failed.
Template:
-------------------------------------
{RenderTemplate}

Data:
-------------------------------------
{EntryResult}", Config.RenderTemplate, entryResult.Serialize());
                                 break;

                               default:
                                 LogTo.Error(ex, "An exception was thrown while applying user template");
                                 break;
                             }
                           });

      #endregion
    }
  }
}
