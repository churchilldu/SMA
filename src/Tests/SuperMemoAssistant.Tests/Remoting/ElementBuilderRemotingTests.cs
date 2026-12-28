// Plugins create SuperMemo elements by sending ElementBuilders to SMA over the named-pipe RPC. Every content type must
// cross it: a builder that carried an Encoding object failed for every plugin that adds text elements.
namespace SuperMemoAssistant.Tests.Remoting;

using System.Text;
using PluginManager.Remoting;
using SuperMemoAssistant.Interop.SuperMemo.Content.Contents;
using SuperMemoAssistant.Interop.SuperMemo.Elements.Builders;
using SuperMemoAssistant.Interop.SuperMemo.Elements.Models;
using Xunit;

public sealed class ElementBuilderRemotingTests
{
  [Fact]
  public void TextElementBuilders_CrossTheRpcBoundary_WithTheirContentReferenceAndEncoding()
  {
    var pipe = RpcEndpoint.NewPipeName();
    var host = new Host();
    using var server = RpcEndpoint.Serve(pipe, host);
    var proxy = RpcEndpoint.Connect<IHost>(pipe, TimeSpan.FromSeconds(10));

    var html = new ElementBuilder(ElementType.Topic, "<p>Inflammation of the labyrinth.</p>")
               .WithTitle("labyrinthitis")
               .WithPriority(30)
               .WithReference(r => r.WithSource("Wiktionary (CC BY-SA 4.0)").WithLink("https://en.wiktionary.org/wiki/labyrinthitis"));
    var text = new ElementBuilder(ElementType.Item, "plain text", false, Encoding.UTF8);

    Assert.Equal(2, proxy.Add(html, text));

    var received = host.Received;
    var htmlContent = Assert.IsType<TextContent>(Assert.Single(received[0].Contents));
    Assert.Equal("<p>Inflammation of the labyrinth.</p>", htmlContent.Text);
    Assert.True(htmlContent.Html);
    Assert.Equal(Encoding.Unicode.CodePage, htmlContent.Encoding.CodePage);
    Assert.Equal("labyrinthitis", received[0].Title);
    Assert.Equal("Wiktionary (CC BY-SA 4.0)", received[0].Reference.Source);

    var textContent = Assert.IsType<TextContent>(Assert.Single(received[1].Contents));
    Assert.False(textContent.Html);
    Assert.Equal(Encoding.UTF8.CodePage, textContent.Encoding.CodePage);
  }

  public interface IHost
  {
    int Add(params ElementBuilder[] builders);
  }

  private sealed class Host : MarshalByRefObject, IHost
  {
    public ElementBuilder[] Received { get; private set; } = [];

    public int Add(params ElementBuilder[] builders)
    {
      Received = builders;
      return builders.Length;
    }
  }
}
