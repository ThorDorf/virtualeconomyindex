using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Policies;

public sealed class CachingOptionsValidationTests
{
    private static Dictionary<string, string?> CompleteSettings()
    {
        var settings = new Dictionary<string, string?>();
        foreach (var policyName in OutputCachePolicyNames.All)
        {
            settings[$"Caching:Policies:{policyName}:DurationSeconds"] = "60";
            settings[$"Caching:Policies:{policyName}:SharedMaximumAgeSeconds"] = "60";
            settings[$"Caching:Policies:{policyName}:BrowserMaximumAgeSeconds"] = "60";
            settings[$"Caching:Policies:{policyName}:StaleWhileRevalidateSeconds"] = "0";
        }

        return settings;
    }

    private static CachingOptions Resolve(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        using var provider = new ServiceCollection().AddOutputCachePolicies(configuration).BuildServiceProvider();
        return provider.GetRequiredService<IOptions<CachingOptions>>().Value;
    }

    [Fact]
    public void A_complete_configuration_is_accepted()
    {
        var options = Resolve(CompleteSettings());

        Assert.Equal(OutputCachePolicyNames.All.Count, options.Policies.Count);
    }

    [Theory]
    [InlineData(nameof(OutputCachePolicyNames.Home))]
    [InlineData(nameof(OutputCachePolicyNames.ItemPage))]
    [InlineData(nameof(OutputCachePolicyNames.ShareCard))]
    public void A_missing_policy_fails_validation(string missingPolicyName)
    {
        var settings = CompleteSettings();
        foreach (var key in settings.Keys.Where(key => key.StartsWith($"Caching:Policies:{missingPolicyName}:", StringComparison.Ordinal)).ToList())
        {
            settings.Remove(key);
        }

        var exception = Assert.Throws<OptionsValidationException>(() => Resolve(settings));
        Assert.Contains(exception.Failures, failure => failure.Contains(missingPolicyName, StringComparison.Ordinal));
    }

    [Fact]
    public void A_value_above_the_maximum_fails_validation()
    {
        var settings = CompleteSettings();
        settings["Caching:Policies:Home:DurationSeconds"] = "86401";

        Assert.Throws<OptionsValidationException>(() => Resolve(settings));
    }

    [Fact]
    public void The_policy_names_equal_their_constant_names()
    {
        string[] expected = ["Home", "GameHub", "ItemList", "ItemPage", "Marketplace", "Index", "Tool", "Editorial", "Sitemap", "ShareCard"];

        Assert.Equal(expected, OutputCachePolicyNames.All);
    }
}
