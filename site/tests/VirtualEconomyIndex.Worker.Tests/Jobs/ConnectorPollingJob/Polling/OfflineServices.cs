using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Health;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Polling;
using VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Writing;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ConnectorPollingJob.Polling;

/// <summary>
/// Services for unit tests of the polling job: the job source, in-memory fakes for the matcher, writer and health recorder,
/// and a database context whose connection string points at nothing, so any database access fails.
/// </summary>
public static class OfflineServices
{
    private const string UnreachableConnectionString = "Server=127.0.0.1;Port=1;Database=none;User ID=none;Password=none";

    public static IServiceCollection Create(
        IConfiguration configuration,
        RecordingHealthRecorder healthRecorder,
        RecordingObservationChangeWriter writer,
        EmptyVariantMatcher matcher)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(configuration);
        services.AddDbContext<VirtualEconomyIndexDbContext>(options => options.UseMySQL(UnreachableConnectionString));
        services.AddSingleton<IConnectorHealthRecorder>(healthRecorder);
        services.AddSingleton<IObservationChangeWriter>(writer);
        services.AddSingleton<IVariantMatcher>(matcher);
        services.AddConnectorPollingJob(configuration);
        return services;
    }
}
