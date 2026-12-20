using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;
using VirtualEconomyIndex.Worker.Tests.Jobs.PipelineProof;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.DataQualityMonitorJob;

public sealed class EnabledConnectorSourceTests
{
    [Fact]
    public void Only_connectors_whose_kill_switch_is_on_are_returned_with_their_polling_interval()
    {
        var services = new ServiceCollection();
        services.Configure<ConnectorOptions>("Skinport", options => { options.Enabled = true; options.PollingIntervalSeconds = 300; });
        services.Configure<ConnectorOptions>("Waxpeer", options => { options.Enabled = false; options.PollingIntervalSeconds = 60; });
        using var provider = services.BuildServiceProvider();
        var source = new EnabledConnectorSource(
            [new ProofConnector("Waxpeer"), new ProofConnector("Skinport")],
            provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>());

        var connectors = source.GetEnabledConnectors();

        Assert.Equal(new EnabledConnector("Skinport", 300), Assert.Single(connectors));
    }
}
