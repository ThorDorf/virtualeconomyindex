using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SearchDocumentRefreshJob;

/// <summary>The shipped fragment of ING-045 step 1.</summary>
public sealed class SearchDocumentRefreshJobFragmentTests
{
    [Fact]
    public void TheFragmentSchedulesTheJobDailyWithExactlyOneScheduleKeyAndRunsAtStartup()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SearchDocumentRefreshJob.json"), optional: false)
            .Build();
        var section = configuration.GetSection("Jobs:SearchDocumentRefreshJob");

        Assert.Equal("true", section["Enabled"], ignoreCase: true);
        Assert.Equal("04:30", section["DailyAtUtc"]);
        Assert.Null(section["IntervalSeconds"]);
        Assert.Equal("true", section["RunAtStartup"], ignoreCase: true);
    }
}
