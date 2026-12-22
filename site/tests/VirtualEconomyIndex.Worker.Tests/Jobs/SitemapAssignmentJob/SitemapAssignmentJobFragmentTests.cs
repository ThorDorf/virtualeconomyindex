using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob.SitemapAssignmentJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob;

/// <summary>The shipped fragment of ING-042 step 1.</summary>
public sealed class SitemapAssignmentJobFragmentTests
{
    private static IConfigurationRoot Load() =>
        new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SitemapAssignmentJob.json"), optional: false)
            .Build();

    [Fact]
    public void TheFragmentSchedulesTheJobEveryThirtyMinutesWithExactlyOneScheduleKey()
    {
        var section = Load().GetSection("Jobs:SitemapAssignmentJob");

        Assert.Equal("true", section["Enabled"], ignoreCase: true);
        Assert.Equal("1800", section["IntervalSeconds"]);
        Assert.Null(section["DailyAtUtc"]);
    }

    [Fact]
    public void TheFragmentHoldsTheTaskValuesAndPassesValidation()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(Load());
        services.AddOptions<SitemapAssignmentJobOptions>()
            .Bind(Load().GetSection(SitemapAssignmentJobOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.FindSectionProblem() is null);
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<SitemapAssignmentJobOptions>>().Value;

        Assert.Equal(10000, options.MaximumUrlsPerFile);
        Assert.Equal(13, options.Sections.Count);
        Assert.Equal("{game}-items", options.Sections["Item"]);
        Assert.Equal("marketplaces", options.Sections["MarketplaceComparison"]);
        Assert.Equal("learn", options.ContentSections["Article"]);
        Assert.Equal("static", options.DefaultContentSection);
    }

    [Fact]
    public void AMissingPageTypeOrABadSectionNameIsReported()
    {
        var options = SitemapAssignmentTestSupport.LoadOptions();
        Assert.Null(options.FindSectionProblem());

        options.Sections.Remove("Tool");
        Assert.NotNull(options.FindSectionProblem());

        options.Sections["Tool"] = "Bad Name";
        Assert.NotNull(options.FindSectionProblem());

        options.Sections["Tool"] = "{game}-tools";
        options.DefaultContentSection = "{game}-static";
        Assert.NotNull(options.FindSectionProblem());
    }

    [Fact]
    public void TheJobRegistersItselfAsABackgroundJob()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(Load());
        services.AddSingleton(new MySqlConnector.MySqlDataSourceBuilder("Server=localhost;Database=unused").Build());

        services.AddSitemapAssignmentJob(Load());

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var job = Assert.Single(scope.ServiceProvider.GetServices<IBackgroundJob>(), candidate => candidate.Name == "SitemapAssignmentJob");
        Assert.IsType<Job>(job);
    }
}
