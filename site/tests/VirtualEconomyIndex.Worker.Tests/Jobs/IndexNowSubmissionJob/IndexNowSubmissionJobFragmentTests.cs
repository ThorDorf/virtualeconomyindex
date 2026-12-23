using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob.IndexNowSubmissionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexNowSubmissionJob;

/// <summary>The shipped fragment of ING-043 step 1.</summary>
public sealed class IndexNowSubmissionJobFragmentTests
{
    private static IConfigurationRoot Load() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexNowSubmissionJob.json"), optional: false)
            .Build();

    [Fact]
    public void TheFragmentSchedulesTheJobEvery900SecondsWithExactlyOneScheduleKey()
    {
        var section = Load().GetSection("Jobs:IndexNowSubmissionJob");

        Assert.Equal("true", section["Enabled"], ignoreCase: true);
        Assert.Equal("900", section["IntervalSeconds"]);
        Assert.Null(section["DailyAtUtc"]);
    }

    [Fact]
    public void TheFragmentIsSwitchedOnForTheLiveDatabaseAndHoldsTheTaskValues()
    {
        var section = Load().GetSection("IndexNow");

        Assert.Equal("true", section["Enabled"], ignoreCase: true);
        Assert.Matches("^[0-9a-f]{32}$", section["Key"]);
        Assert.Equal("virtualeconomyindex_com_db", section["LiveDatabaseName"]);
        Assert.Equal("https://api.indexnow.org/indexnow", section["Endpoint"]);
        Assert.Equal("virtualeconomyindex.com", section["Host"]);
        Assert.Equal("10000", section["MaximumUrlsPerRequest"]);
        Assert.Equal("30", section["RequestTimeoutSeconds"]);
    }

    [Fact]
    public void TheJobRegistersItselfAndTheNamedClientHasAThirtySecondTimeout()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(Load());
        services.AddSingleton(new MySqlConnector.MySqlDataSourceBuilder("Server=localhost;Database=unused").Build());

        services.AddIndexNowSubmissionJob(Load());

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var job = Assert.Single(scope.ServiceProvider.GetServices<IBackgroundJob>(), candidate => candidate.Name == "IndexNowSubmissionJob");
        Assert.IsType<Job>(job);
        Assert.Equal(TimeSpan.FromSeconds(30), provider.GetRequiredService<IHttpClientFactory>().CreateClient("IndexNow").Timeout);
        Assert.True(provider.GetRequiredService<IOptions<IndexNowSubmissionJobOptions>>().Value.MaximumUrlsPerRequest == 10000);
    }
}
