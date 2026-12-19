using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary><c>ConnectorPolling:MinimumSnapshotApplySeconds</c> (architecture section 8, decision DATA-9).</summary>
public sealed class ConnectorPollingSnapshotOptionsTests
{
    [Fact]
    public void The_fragment_sets_the_minimum_snapshot_apply_seconds_to_twenty()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.ConnectorPollingJob.json");
        var configuration = new ConfigurationBuilder().AddJsonFile(path, optional: false).Build();

        Assert.Equal(20, Options(configuration).MinimumSnapshotApplySeconds);
        Assert.Equal(20, new ConnectorPollingOptions().MinimumSnapshotApplySeconds);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("601")]
    public void A_value_outside_zero_to_six_hundred_fails_validation(string value)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectorPolling:MinimumSnapshotApplySeconds"] = value })
            .Build();

        Assert.Throws<OptionsValidationException>(() => Options(configuration));
    }

    private static ConnectorPollingOptions Options(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddConnectorPollingJob(configuration);
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ConnectorPollingOptions>>().Value;
    }
}
