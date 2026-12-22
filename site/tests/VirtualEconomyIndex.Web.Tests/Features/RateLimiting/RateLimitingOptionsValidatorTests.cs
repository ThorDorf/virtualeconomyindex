using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.RateLimiting;

namespace VirtualEconomyIndex.Web.Tests.Features.RateLimiting;

public sealed class RateLimitingOptionsValidatorTests
{
    private static readonly string FragmentPath = Path.Combine(AppContext.BaseDirectory, "Configuration", "Web.RateLimiting.json");

    [Fact]
    public void The_fragment_has_every_default_of_section_3_8()
    {
        var options = Bind(new ConfigurationBuilder().AddJsonFile(FragmentPath).Build());

        Assert.True(new RateLimitingOptionsValidator().Validate(null, options).Succeeded);
        AssertLimit(options, RateLimitingPolicyNames.Pages, 120, 60);
        AssertLimit(options, RateLimitingPolicyNames.Search, 120, 60);
        AssertLimit(options, RateLimitingPolicyNames.SignIn, 10, 900);
        AssertLimit(options, RateLimitingPolicyNames.MagicLink, 3, 3600);
        AssertLimit(options, RateLimitingPolicyNames.AccountWrite, 60, 60);
        AssertLimit(options, RateLimitingPolicyNames.InventoryLookup, 5, 3600);
        AssertLimit(options, RateLimitingPolicyNames.NewsletterSignUp, 5, 3600);
        AssertLimit(options, RateLimitingPolicyNames.ShareCard, 30, 60);
    }

    [Fact]
    public void A_name_without_an_entry_fails_validation()
    {
        var options = Bind(new ConfigurationBuilder().AddJsonFile(FragmentPath).Build());
        options.Limiters.Remove(RateLimitingPolicyNames.ShareCard);

        var result = new RateLimitingOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("RateLimiting:ShareCard is missing.", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void A_zero_limit_fails_validation()
    {
        var options = Bind(new ConfigurationBuilder()
            .AddJsonFile(FragmentPath)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:Search:PermitLimit"] = "0" })
            .Build());

        var result = new RateLimitingOptionsValidator().Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains("RateLimiting:Search", result.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void The_start_fails_when_a_name_has_no_entry()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:Pages:PermitLimit"] = "1", ["RateLimiting:Pages:WindowSeconds"] = "1" })
            .Build();
        services.AddSiteRateLimiting(configuration);
        using var provider = services.BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<RateLimitingOptions>>().Value);

        Assert.Contains("RateLimiting:Search is missing.", exception.Message, StringComparison.Ordinal);
    }

    private static RateLimitingOptions Bind(IConfiguration configuration)
    {
        var options = new RateLimitingOptions();
        configuration.GetSection(RateLimitingOptions.SectionName).Bind(options.Limiters);
        return options;
    }

    private static void AssertLimit(RateLimitingOptions options, string name, int permitLimit, int windowSeconds)
    {
        var definition = options.Get(name);
        Assert.Equal(permitLimit, definition.PermitLimit);
        Assert.Equal(windowSeconds, definition.WindowSeconds);
    }
}
