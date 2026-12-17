using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Shared.Contract;

public sealed class ConnectorOptionsTests
{
    private static Dictionary<string, string?> CompleteConfiguration() => new()
    {
        ["Connectors:Example:Enabled"] = "true",
        ["Connectors:Example:DisplayEnabled"] = "false",
        ["Connectors:Example:BaseAddress"] = "https://api.example.com/v1/",
        ["Connectors:Example:PollingIntervalSeconds"] = "600",
        ["Connectors:Example:RateLimit:TokenLimit"] = "8",
        ["Connectors:Example:RateLimit:TokensPerPeriod"] = "4",
        ["Connectors:Example:RateLimit:PeriodSeconds"] = "300",
        ["Connectors:Example:MaximumItemsPerCycle"] = "500",
        ["Connectors:Example:IncludeInReferencePrice"] = "false",
        ["Connectors:Example:PriceBasis"] = "BeforeBuyerFee",
        ["Connectors:Example:AttributionText"] = "Prices by Example",
        ["Connectors:Example:TermsUrl"] = "https://example.com/terms",
        ["Connectors:Example:TermsReviewedOnDate"] = "2026-12-16",
        ["Connectors:Example:ApiKey"] = "key-value",
        ["Connectors:Example:ApiSecret"] = "secret-value",
        ["Connectors:Example:Backoff:InitialPauseSeconds"] = "60",
        ["Connectors:Example:Backoff:MaximumPauseSeconds"] = "3600",
    };

    private static ConnectorOptions Resolve(Dictionary<string, string?> values)
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        ServiceCollection services = new();
        services.AddOptions<ConnectorOptions>("Example")
            .Bind(configuration.GetSection("Connectors:Example"))
            .ValidateDataAnnotations();
        using ServiceProvider provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get("Example");
    }

    [Fact]
    public void Binds_every_key()
    {
        ConnectorOptions options = Resolve(CompleteConfiguration());

        Assert.True(options.Enabled);
        Assert.False(options.DisplayEnabled);
        Assert.Equal("https://api.example.com/v1/", options.BaseAddress);
        Assert.Equal(600, options.PollingIntervalSeconds);
        Assert.Equal(8, options.RateLimit.TokenLimit);
        Assert.Equal(4, options.RateLimit.TokensPerPeriod);
        Assert.Equal(300, options.RateLimit.PeriodSeconds);
        Assert.Equal(500, options.MaximumItemsPerCycle);
        Assert.False(options.IncludeInReferencePrice);
        Assert.Equal(PriceBasis.BeforeBuyerFee, options.PriceBasis);
        Assert.Equal("Prices by Example", options.AttributionText);
        Assert.Equal("https://example.com/terms", options.TermsUrl);
        Assert.Equal("2026-12-16", options.TermsReviewedOnDate);
        Assert.Equal("key-value", options.ApiKey);
        Assert.Equal("secret-value", options.ApiSecret);
        Assert.Equal(60, options.Backoff.InitialPauseSeconds);
        Assert.Equal(3600, options.Backoff.MaximumPauseSeconds);
    }

    [Fact]
    public void Applies_defaults_for_keys_left_out()
    {
        Dictionary<string, string?> values = new()
        {
            ["Connectors:Example:BaseAddress"] = "https://api.example.com/",
            ["Connectors:Example:PollingIntervalSeconds"] = "300",
            ["Connectors:Example:RateLimit:TokenLimit"] = "1",
            ["Connectors:Example:RateLimit:TokensPerPeriod"] = "1",
            ["Connectors:Example:RateLimit:PeriodSeconds"] = "10",
        };

        ConnectorOptions options = Resolve(values);

        Assert.False(options.Enabled);
        Assert.True(options.DisplayEnabled);
        Assert.Equal(2000, options.MaximumItemsPerCycle);
        Assert.True(options.IncludeInReferencePrice);
        Assert.Equal(PriceBasis.BuyerPays, options.PriceBasis);
        Assert.Null(options.ApiKey);
        Assert.Null(options.ApiSecret);
        Assert.Equal(900, options.Backoff.InitialPauseSeconds);
        Assert.Equal(21600, options.Backoff.MaximumPauseSeconds);
    }

    [Fact]
    public void Fails_validation_when_base_address_is_empty()
    {
        Dictionary<string, string?> values = CompleteConfiguration();
        values["Connectors:Example:BaseAddress"] = string.Empty;

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => Resolve(values));

        Assert.Contains(exception.Failures, failure => failure.Contains("BaseAddress", StringComparison.Ordinal));
    }

    [Fact]
    public void Fails_validation_when_rate_limit_is_not_configured()
    {
        Dictionary<string, string?> values = CompleteConfiguration();
        values["Connectors:Example:RateLimit:PeriodSeconds"] = "0";

        OptionsValidationException exception = Assert.Throws<OptionsValidationException>(() => Resolve(values));

        Assert.Contains(exception.Failures, failure => failure.Contains("PeriodSeconds", StringComparison.Ordinal));
    }

    [Fact]
    public void Fails_validation_when_polling_interval_is_out_of_range()
    {
        Dictionary<string, string?> values = CompleteConfiguration();
        values["Connectors:Example:PollingIntervalSeconds"] = "604801";

        Assert.Throws<OptionsValidationException>(() => Resolve(values));
    }

    [Fact]
    public void Connector_paused_exception_carries_its_values()
    {
        DateTime resumeAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        ConnectorPausedException exception = new("Example", resumeAtUtc, 429);

        Assert.Equal("Example", exception.ConnectorName);
        Assert.Equal(resumeAtUtc, exception.ResumeAtUtc);
        Assert.Equal(429, exception.StatusCode);
    }
}
