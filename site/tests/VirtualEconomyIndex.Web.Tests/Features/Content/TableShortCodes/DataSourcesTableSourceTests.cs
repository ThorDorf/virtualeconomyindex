using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Web.Features.Content.TableShortCodes;
using static VirtualEconomyIndex.Web.Tests.Features.Content.InlineShortCodes.InlineShortCodeTestSupport;
using static VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes.TableShortCodeTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.TableShortCodes;

public sealed class DataSourcesTableSourceTests
{
    private static DataSourcesTableSource Source(Action<TableShortCodeOptions>? configure, params string[] names) =>
        new(new FakeMarketplaces([.. names.Select(name => Marketplace(name))]), new FakeLinkBuilder(), Values, Table(configure));

    [Fact]
    public async Task Only_displayed_marketplaces_with_a_description_are_listed()
    {
        var source = Source(
            options =>
            {
                options.DataSources["Alpha"] = new DataSourceDescription { Taken = "Prices", Frequency = "Every 5 minutes", Attribution = "Prices from Alpha", TermsReadOn = new DateOnly(2026, 12, 17) };
                options.DataSources["NotDisplayed"] = new DataSourceDescription();
            },
            "Alpha", "NotDescribed");

        var row = Assert.Single((await BuildTableAsync(source)).Rows);

        Assert.Equal("<a href=\"/go/alpha/\" rel=\"nofollow noopener\">Alpha</a>", row.Cell("Source"));
        Assert.Equal("Prices from Alpha", row.Cell("Attribution"));
        Assert.Contains("17 Dec 2026", row.Cell("TermsReadOn"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_argument_gives_no_table() => Assert.Null(await BuildAsync(Source(null, "Alpha"), "extra"));

    [Fact]
    public async Task The_rows_are_capped()
    {
        var names = Enumerable.Range(0, ManyRows).Select(number => "Name" + number).ToArray();
        var source = Source(options => Array.ForEach(names, name => options.DataSources[name] = new DataSourceDescription()), names);

        Assert.Equal(MaximumRows, (await BuildTableAsync(source)).Rows.Count);
    }

    /// <summary>The page says the table matches what the crawler does, so the descriptions must match the connector settings.</summary>
    [Fact]
    public void The_configured_descriptions_match_the_connector_settings()
    {
        var descriptions = new ConfigurationBuilder()
            .AddJsonFile(FindSourceFile("VirtualEconomyIndex.Web/Configuration/Web.ContentTableShortCodes.json"))
            .Build().GetSection(TableShortCodeOptions.SectionName).Get<TableShortCodeOptions>()!.DataSources;

        Assert.NotEmpty(descriptions);
        foreach (var (name, description) in descriptions)
        {
            var connector = new ConfigurationBuilder()
                .AddJsonFile(FindSourceFile($"VirtualEconomyIndex.Ingestion/Configuration/Ingestion.{name}.json"))
                .Build().GetSection("Connectors:" + name);
            var minutes = connector.GetValue<int>("PollingIntervalSeconds") / 60;

            Assert.Equal(connector["AttributionText"], description.Attribution);
            Assert.Equal(minutes < 60 ? $"Every {minutes} minutes" : $"Every {minutes / 60} hours", description.Frequency);
            Assert.Equal(connector["TermsReviewedOnDate"], description.TermsReadOn?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
        }
    }

    [Fact]
    public void The_configured_game_sources_match_the_connector_settings()
    {
        var descriptions = new ConfigurationBuilder()
            .AddJsonFile(FindSourceFile("VirtualEconomyIndex.Web/Configuration/Web.ContentTableShortCodes.json"))
            .Build().GetSection(TableShortCodeOptions.SectionName).Get<TableShortCodeOptions>()!.GameSources;
        var connectors = new ConfigurationBuilder();
        foreach (var path in Directory.EnumerateFiles(Path.GetDirectoryName(FindSourceFile("VirtualEconomyIndex.Ingestion/Configuration/Ingestion.Skinport.json"))!, "*.json"))
        {
            connectors.AddJsonFile(path);
        }

        var settings = connectors.Build().GetSection("Connectors");
        Assert.NotEmpty(descriptions);
        foreach (var description in descriptions.Values.Where(description => description.Connector.Length > 0))
        {
            var connector = settings.GetSection(description.Connector);
            var minutes = connector.GetValue<int>("PollingIntervalSeconds") / 60;

            Assert.Equal(connector["AttributionText"], description.Attribution);
            Assert.Equal(minutes < 60 ? $"Every {minutes} minutes" : minutes == 60 ? "Every hour" : $"Every {minutes / 60} hours", description.Frequency);
        }
    }

    private static string FindSourceFile(string relativePath)
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, "src", relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(relativePath);
    }
}
