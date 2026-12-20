using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Legal.Document;

namespace VirtualEconomyIndex.Web.Tests.Pages.Legal.Document;

public sealed class UserAgentShortCodeResolverTests
{
    private static readonly ShortCodeContext Context = new("/legal/privacy/", null);

    [Fact]
    public async Task The_configured_user_agent_is_written_html_encoded()
    {
        var resolver = CreateResolver(new Dictionary<string, string?> { ["Ingestion:UserAgent"] = "Example <bot> & more/1.0" });

        var result = await resolver.ResolveAsync(new ShortCodeInvocation("user-agent", [], IsBlock: false), Context, CancellationToken.None);

        var inline = Assert.IsType<InlineShortCodeResult>(result);
        Assert.Equal("Example &lt;bot&gt; &amp; more/1.0", inline.Html.ToString());
    }

    [Fact]
    public async Task A_missing_user_agent_gives_null()
    {
        var resolver = CreateResolver(new Dictionary<string, string?>());

        var result = await resolver.ResolveAsync(new ShortCodeInvocation("user-agent", [], IsBlock: false), Context, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task A_code_with_arguments_gives_null()
    {
        var resolver = CreateResolver(new Dictionary<string, string?> { ["Ingestion:UserAgent"] = "Example" });

        var result = await resolver.ResolveAsync(new ShortCodeInvocation("user-agent", ["extra"], IsBlock: false), Context, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public void The_resolver_answers_only_for_user_agent()
    {
        var resolver = CreateResolver(new Dictionary<string, string?>());

        Assert.True(resolver.CanResolve(new ShortCodeInvocation("user-agent", [], IsBlock: false)));
        Assert.False(resolver.CanResolve(new ShortCodeInvocation("cookie-register", [], IsBlock: true)));
    }

    private static UserAgentShortCodeResolver CreateResolver(Dictionary<string, string?> settings) =>
        new(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
}
