using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MoversJob;

/// <summary>The ranking, the fragment and the options of <c>MoversJob</c> (ING-032).</summary>
public sealed class MoversJobTests
{
    private static readonly string[] AllWindows = [MoversWindowKeys.Hours24, MoversWindowKeys.Days7, MoversWindowKeys.Days30];

    [Fact]
    public void Gainers_are_the_highest_positive_changes_and_losers_the_lowest_negative_ties_by_variant()
    {
        MoverCandidate[] candidates =
        [
            Candidate(5, 10m, 4m), Candidate(3, 10m, 4m), Candidate(4, 10m, 9m), Candidate(6, 10m, -2m), Candidate(7, 10m, -8m), Candidate(8, 10m, 0m), Candidate(9, 10m, null),
        ];

        var lists = MoversRanking.Rank([1], candidates, [MoversWindowKeys.Hours24], 50);

        var gainers = lists.Single(list => list.Direction == MoversDirection.Gainers);
        var losers = lists.Single(list => list.Direction == MoversDirection.Losers);
        Assert.Equal([4, 3, 5], gainers.Entries.Select(entry => entry.VariantIdentifier));
        Assert.Equal([1, 2, 3], gainers.Entries.Select(entry => (int)entry.Position));
        Assert.Equal([7, 6], losers.Entries.Select(entry => entry.VariantIdentifier));
    }

    [Fact]
    public void The_list_is_cut_to_the_list_size_and_a_short_list_stays_short()
    {
        var candidates = Enumerable.Range(1, 60).Select(variant => Candidate(variant, 10m, variant)).ToList();

        var lists = MoversRanking.Rank([1], candidates, [MoversWindowKeys.Hours24], 50);

        Assert.Equal(50, lists.Single(list => list.Direction == MoversDirection.Gainers).Entries.Count);
        Assert.Empty(lists.Single(list => list.Direction == MoversDirection.Losers).Entries);
    }

    [Fact]
    public void A_game_without_candidates_gets_empty_lists_for_every_window_and_direction()
    {
        var lists = MoversRanking.Rank([1, 2], [Candidate(1, 10m, 5m)], AllWindows, 50);

        Assert.Equal(12, lists.Count);
        Assert.All(lists.Where(list => list.GameIdentifier == 2), list => Assert.Empty(list.Entries));
    }

    [Theory]
    [InlineData(12.5, 25, 10)]
    [InlineData(9, -10, 10)]
    [InlineData(10, 3, 9.7087)]
    public void The_previous_price_is_the_price_divided_by_one_plus_the_change(decimal price, decimal change, decimal expected) =>
        Assert.Equal(expected, MoversRanking.PreviousPrice(price, change));

    [Fact]
    public void A_change_of_minus_one_hundred_percent_has_no_previous_price_and_is_skipped()
    {
        var lists = MoversRanking.Rank([1], [Candidate(1, 10m, -100m)], [MoversWindowKeys.Hours24], 50);

        Assert.All(lists, list => Assert.Empty(list.Entries));
    }

    [Fact]
    public void The_fragment_runs_the_job_hourly_with_the_documented_filters()
    {
        var configuration = Fragment();

        var schedule = JobScheduleReader.Read(configuration, "MoversJob");
        var options = configuration.GetSection(MoversJobOptions.SectionName).Get<MoversJobOptions>()!;

        Assert.Equal(3600, schedule.IntervalSeconds);
        Assert.Equal(AllWindows, options.Windows);
        Assert.Equal(50, options.ListSize);
        Assert.Equal(1.00m, options.MinimumPrice);
        Assert.Equal(3, options.MinimumMarketplaces);
        Assert.Equal(40, options.MinimumLiquidityScore);
    }

    [Fact]
    public void Counter_Strike_2_has_the_shared_filters_and_Old_School_RuneScape_its_own()
    {
        var options = Options(Fragment());

        Assert.Equal(new MoversRules(1.00m, 3, 40), options.RulesOf("cs2"));
        Assert.Equal(new MoversRules(1000m, 1, 40, 20_000_000m, new MoversSteadyPriceOptions()), options.RulesOf("osrs"));
    }

    /// <summary>With the shared filters the lists of a game with one price source stay empty, so every new game chooses its own.</summary>
    [Fact]
    public void Every_game_but_Counter_Strike_2_has_filters_of_its_own_that_fit_its_price_sources()
    {
        var configuration = ShippedConfiguration();
        var options = Options(configuration);
        var sources = configuration.GetSection("Connectors").GetChildren()
            .Select(connector => connector["GameSlug"])
            .Where(slug => slug is not null)
            .CountBy(slug => slug!)
            .ToDictionary(StringComparer.Ordinal);
        var games = sources.Keys
            .Concat(configuration.GetSection("GameRelease:Games").GetChildren().Select(game => game.Key))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Contains("mtg", games);
        Assert.Contains("rust", games);
        Assert.Empty(games.Except(options.Games.Keys));
        Assert.All(options.Games, game => Assert.NotNull(game.Value.MinimumMarketplaces));
        Assert.All(options.Games, game => Assert.NotNull(game.Value.MinimumLiquidityScore));
        Assert.All(["rust", "dota2", "tf2"], game => Assert.Equal(2, options.RulesOf(game).MinimumMarketplaces));
        Assert.All(sources, game => Assert.InRange(options.RulesOf(game.Key).MinimumMarketplaces, 1, game.Value));
    }

    [Fact]
    public void Decimal_filters_are_read_and_checked_on_a_server_with_a_decimal_comma()
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("da-DK");
        try
        {
            var options = Options(new ConfigurationBuilder()
                .AddConfiguration(Fragment())
                .AddInMemoryCollection(new Dictionary<string, string?> { ["Movers:Games:poe:MinimumPrice"] = "0.5" })
                .Build());

            Assert.Equal(0.5m, options.RulesOf("poe").MinimumPrice);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void A_filter_of_a_game_outside_its_range_fails_validation() =>
        Assert.Throws<OptionsValidationException>(() => Options(new ConfigurationBuilder()
            .AddConfiguration(Fragment())
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Movers:Games:osrs:MinimumMarketplaces"] = "0" })
            .Build()));

    [Theory]
    [InlineData(110, 120, 90, 100, true)]
    [InlineData(80, 85, 90, 100, true)]
    [InlineData(95, 120, 90, 100, false)]
    [InlineData(100, 120, 90, 100, false)]
    public void A_move_counts_only_when_the_prices_of_both_ends_do_not_overlap(decimal nowLowest, decimal nowHighest, decimal startLowest, decimal startHighest, bool counts)
    {
        var ranges = new MoverPriceRanges(1, new MoverPriceRange(nowLowest, nowHighest), new MoverPriceRange(startLowest, startHighest), null, null);
        var candidate = new MoverCandidate(1, 1, nowHighest, 20m, 20m, 20m, ranges);

        Assert.Equal(counts ? 20m : null, candidate.ChangeFor(MoversWindowKeys.Hours24));
        Assert.Null(candidate.ChangeFor(MoversWindowKeys.Days7));
        Assert.Null(candidate.ChangeFor(MoversWindowKeys.Days30));
    }

    [Theory]
    [InlineData(500, true)]
    [InlineData(501, false)]
    [InlineData(-83, true)]
    [InlineData(-84, false)]
    public void A_change_above_the_largest_believed_one_is_left_out(int change, bool counts) =>
        Assert.Equal(counts ? change : null, (Candidate(1, 10m, change) with { MaximumChangePercent = 500 }).ChangeFor(MoversWindowKeys.Hours24));

    [Fact]
    public void An_unknown_window_key_fails_validation()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Movers:Windows:0"] = "1-hour" })
            .Build();
        var services = new ServiceCollection();
        services.AddMoversJob(configuration);
        using var provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<MoversJobOptions>>().Value);
    }

    private static MoversJobOptions Options(IConfiguration configuration)
    {
        var services = new ServiceCollection();
        services.AddMoversJob(configuration);
        using var provider = services.BuildServiceProvider();
        return provider.GetRequiredService<IOptions<MoversJobOptions>>().Value;
    }

    private static MoverCandidate Candidate(int variant, decimal price, decimal? change24Hours) =>
        new(1, variant, price, change24Hours, null, null);

    private static IConfiguration ShippedConfiguration()
    {
        var builder = new ConfigurationBuilder();
        foreach (var path in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Configuration"), "*.json"))
        {
            builder.AddJsonFile(path, optional: false);
        }

        return builder.Build();
    }

    private static IConfiguration Fragment() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.MoversJob.json"), optional: false)
        .Build();
}
