using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Writing;

public sealed class ObservationChangeWriterOptionsTests
{
    [Fact]
    public void DefaultsAreTheDocumentedValues()
    {
        var options = Resolve(new Dictionary<string, string?>());

        Assert.Equal(10m, options.OutlierRejectionFactor);
        Assert.Equal(20, options.RejectedObservationsLogged);
    }

    [Fact]
    public void FactorIsBoundFromTheIngestionSection()
    {
        var options = Resolve(new Dictionary<string, string?> { ["Ingestion:OutlierRejectionFactor"] = "4.5" });

        Assert.Equal(4.5m, options.OutlierRejectionFactor);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("1001")]
    public void FactorOutsideTheRangeFailsValidation(string factor)
    {
        Assert.Throws<OptionsValidationException>(() =>
            Resolve(new Dictionary<string, string?> { ["Ingestion:OutlierRejectionFactor"] = factor }));
    }

    private static ObservationChangeWriterOptions Resolve(Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(values).Build();
        var services = new ServiceCollection();
        services.AddObservationChangeWriter(configuration);
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<ObservationChangeWriterOptions>>().Value;
    }
}
