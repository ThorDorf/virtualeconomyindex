using Microsoft.Extensions.Configuration;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.ContentMetadataImportJob;

/// <summary>The shipped fragment of ING-046 step 1.</summary>
public sealed class ContentMetadataImportJobFragmentTests
{
    [Fact]
    public void TheFragmentSchedulesTheJobHourlyWithExactlyOneScheduleKeyAndNamesTheContentFolder()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.ContentMetadataImportJob.json"), optional: false)
            .Build();
        var section = configuration.GetSection("Jobs:ContentMetadataImportJob");

        Assert.Equal("true", section["Enabled"], ignoreCase: true);
        Assert.Equal("3600", section["IntervalSeconds"]);
        Assert.Null(section["DailyAtUtc"]);
        Assert.Equal("content", configuration["Content:Directory"]);
    }
}
