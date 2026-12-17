using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Seo.Metadata;

public sealed class SeoOptionsTests
{
    private static SeoOptions Resolve(string? publicOrigin)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Seo:PublicOrigin"] = publicOrigin })
            .Build();
        using var provider = new ServiceCollection().AddSeoMetadata(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<SeoOptions>>().Value;
    }

    [Fact]
    public void Defaults_apply_when_only_the_origin_is_configured()
    {
        var options = Resolve("https://virtualeconomyindex.com");

        Assert.Equal("Virtual Economy Index", options.SiteName);
        Assert.False(options.ForceNoIndex);
        Assert.Equal("/images/social-default.png", options.DefaultSocialImagePath);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://virtualeconomyindex.com/")]
    [InlineData("virtualeconomyindex.com")]
    [InlineData("/relative")]
    public void An_invalid_origin_is_refused(string? publicOrigin)
    {
        Assert.Throws<OptionsValidationException>(() => Resolve(publicOrigin));
    }
}
