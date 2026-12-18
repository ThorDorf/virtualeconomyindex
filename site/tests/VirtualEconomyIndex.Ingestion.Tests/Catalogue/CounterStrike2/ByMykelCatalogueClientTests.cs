using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;
using VirtualEconomyIndex.Ingestion.Shared;

namespace VirtualEconomyIndex.Ingestion.Tests.Catalogue.CounterStrike2;

public sealed class ByMykelCatalogueClientTests : IDisposable
{
    private const string ExpectedSkinWithoutName = "skin-d7cffc5da91e";

    private readonly string contentRoot = CatalogueTestContext.CreateContentRoot();

    public void Dispose()
    {
        if (Directory.Exists(contentRoot))
        {
            Directory.Delete(contentRoot, recursive: true);
        }
    }

    [Fact]
    public async Task ParsesTheFixtures()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.Equal(50, snapshot.Skins.Count);
        Assert.Equal(50, snapshot.Variants.Count);
        Assert.Equal(50, snapshot.Containers.Count);
        Assert.Equal(50, snapshot.Collections.Count);
        Assert.Equal(70, snapshot.SimpleItems.Count);
        Assert.False(snapshot.IsLastGoodCopy);
        Assert.Equal(new DateTime(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc), snapshot.RetrievedAtUtc);
        Assert.Equal(64, snapshot.ContentHash.Length);
        Assert.Equal(11, context.Handler.ReceivedRequests.Count);
    }

    [Fact]
    public async Task EveryVariantBelongsToASkinOfTheSnapshot()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        HashSet<string> skinKeys = [.. snapshot.Skins.Select(skin => skin.SourceKey)];
        Assert.All(snapshot.Variants, variant => Assert.Contains(variant.SkinSourceKey, skinKeys));
        Assert.All(snapshot.Skins, skin => Assert.False(string.IsNullOrWhiteSpace(skin.Name)));
    }

    [Fact]
    public async Task SkinFieldsAreMappedFromTheSourceNames()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        CatalogueSkin skin = snapshot.Skins.Single(candidate => candidate.SourceKey == ExpectedSkinWithoutName);
        Assert.Equal("P250 | X-Ray", skin.Name);
        Assert.Equal("P250", skin.WeaponName);
        Assert.Equal("Pistols", skin.CategoryName);
        Assert.Equal(0m, skin.MinimumFloat);
        Assert.Equal(0.3m, skin.MaximumFloat);
        Assert.StartsWith("https://", skin.ImageUrl, StringComparison.Ordinal);
        Assert.Equal("Restricted", skin.RarityName);
    }

    [Fact]
    public async Task VariantWithNullMarketHashNameIsKeptWithANullName()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        CatalogueVariant variant = Assert.Single(snapshot.Variants, candidate => candidate.MarketHashName is null);
        Assert.Equal(ExpectedSkinWithoutName, variant.SkinSourceKey);
        Assert.True(variant.IsGenuine);
        Assert.Equal("Genuine P250 | X-Ray (Factory New)", variant.Name);
    }

    [Fact]
    public async Task ContainersCarryContentsRareItemsAndTheirKey()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        CatalogueContainer container = snapshot.Containers.Single(candidate => candidate.SourceKey == "crate-4004");
        Assert.Equal("CS:GO Weapon Case 2", container.Name);
        Assert.Equal(CatalogueContainerType.Case, container.ContainerType);
        Assert.Equal("key-1203", container.KeySourceKey);
        Assert.Contains(container.Contents, content => !content.IsSpecialItem && content.ItemSourceKey == "skin-e33e3bfd50ec");
        Assert.Contains(container.Contents, content => content.IsSpecialItem);
        HashSet<string> skinKeys = [.. snapshot.Skins.Select(skin => skin.SourceKey)];
        Assert.Contains(container.Contents, content => skinKeys.Contains(content.ItemSourceKey));
    }

    [Fact]
    public async Task CollectionsListTheirSkinsAndContainers()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.Contains(snapshot.Collections, collection => collection.ItemSourceKeys.Count > 0 && collection.ContainerSourceKeys.Count > 0);
    }

    [Fact]
    public async Task SimpleItemsGetTheItemClassOfTheirFile()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        string[] expectedClasses =
        [
            CatalogueItemClassKeys.Sticker,
            CatalogueItemClassKeys.Agent,
            CatalogueItemClassKeys.Charm,
            CatalogueItemClassKeys.Key,
            CatalogueItemClassKeys.Patch,
            CatalogueItemClassKeys.MusicKit,
            CatalogueItemClassKeys.Graffiti,
        ];
        foreach (string itemClassKey in expectedClasses)
        {
            Assert.Equal(10, snapshot.SimpleItems.Count(item => item.ItemClassKey == itemClassKey));
        }

        Assert.Contains(snapshot.SimpleItems, item => item is { ItemClassKey: CatalogueItemClassKeys.Sticker, MarketHashName: null });
    }

    [Fact]
    public async Task EveryRequestIsAGetOfAFileOfTheConfiguredReferenceWithOurUserAgent()
    {
        using CatalogueTestContext context = new(contentRoot);

        await context.Source.GetSnapshotAsync(CancellationToken.None);

        List<HttpRequestMessage> requests = [.. context.Handler.ReceivedRequests];
        Assert.All(requests, request => Assert.Equal(HttpMethod.Get, request.Method));
        Assert.Contains(
            requests,
            request => request.RequestUri!.AbsoluteUri == "https://raw.githubusercontent.com/ByMykel/CSGO-API/main/public/api/en/skins_not_grouped.json");
        Assert.All(requests, request => Assert.Contains("VirtualEconomyIndexBot", request.Headers.UserAgent.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task ValidDownloadIsWrittenToTheLastGoodCopyDirectory()
    {
        using CatalogueTestContext context = new(contentRoot);

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        foreach (string fileName in ByMykelCatalogueFilesForTests.All)
        {
            Assert.Equal(
                await File.ReadAllBytesAsync(CatalogueTestContext.FixturePathFor(fileName)),
                await File.ReadAllBytesAsync(Path.Combine(context.CopyDirectory, fileName)));
        }

        Assert.True(File.Exists(Path.Combine(context.CopyDirectory, "manifest.json")));
        Assert.Empty(Directory.GetFiles(context.CopyDirectory, "*.tmp"));
        Assert.NotEmpty(snapshot.ContentHash);
    }

    [Fact]
    public async Task DownloadFailureReturnsTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        using CatalogueTestContext second = new(contentRoot, statusOverrides: new Dictionary<string, HttpStatusCode> { ["crates.json"] = HttpStatusCode.NotFound });
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Equal(downloaded.ContentHash, snapshot.ContentHash);
        Assert.Equal(downloaded.Skins.Count, snapshot.Skins.Count);
        Assert.Equal(downloaded.Containers.Count, snapshot.Containers.Count);
    }

    [Fact]
    public async Task TooManyRequestsSendsOneRequestAndReturnsTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        await first.Source.GetSnapshotAsync(CancellationToken.None);

        string[] allFiles = [.. ByMykelCatalogueFilesForTests.All];
        Dictionary<string, HttpStatusCode> limited = allFiles.ToDictionary(fileName => fileName, _ => HttpStatusCode.TooManyRequests);
        using CatalogueTestContext second = new(contentRoot, statusOverrides: limited);
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Single(second.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task MalformedFileReturnsTheLastGoodCopyAndDoesNotOverwriteIt()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);
        byte[] skinsBefore = await File.ReadAllBytesAsync(Path.Combine(first.CopyDirectory, "skins.json"));

        string malformed = CatalogueTestContext.WriteText(contentRoot, "skins.json", "{ this is not json");
        using CatalogueTestContext second = new(contentRoot, fileOverrides: new Dictionary<string, string> { ["skins.json"] = malformed });
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Equal(downloaded.ContentHash, snapshot.ContentHash);
        Assert.Equal(skinsBefore, await File.ReadAllBytesAsync(Path.Combine(second.CopyDirectory, "skins.json")));
    }

    [Fact]
    public async Task VariantOfAnUnknownSkinIsInvalidAndKeepsTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        string changed = CatalogueTestContext.WriteChangedFixture(contentRoot, "skins_not_grouped.json", records =>
        {
            records[0]!["skin_id"] = "skin-does-not-exist";
            return records;
        });
        using CatalogueTestContext second = new(contentRoot, fileOverrides: new Dictionary<string, string> { ["skins_not_grouped.json"] = changed });
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Equal(downloaded.ContentHash, snapshot.ContentHash);
    }

    [Fact]
    public async Task FileWithDuplicateMarketHashNamesValidatesAndNoNameOccursTwice()
    {
        using CatalogueTestContext context = new(contentRoot, fileOverrides: DuplicateNamesOverride());

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.False(snapshot.IsLastGoodCopy);
        string[] names = [.. snapshot.Variants.Select(variant => variant.MarketHashName).OfType<string>()];
        Assert.Equal(names.Length, names.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(51, snapshot.Variants.Count);
        Assert.Equal(50, snapshot.Skins.Count);
    }

    [Fact]
    public async Task FileWithDuplicateMarketHashNamesDoesNotFallBackToTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        using CatalogueTestContext second = new(contentRoot, fileOverrides: DuplicateNamesOverride());
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.False(snapshot.IsLastGoodCopy);
        Assert.NotEqual(downloaded.ContentHash, snapshot.ContentHash);
    }

    [Fact]
    public async Task FirstRecordInFileOrderOwnsTheVariantAndTheNullNameRecordIsKept()
    {
        using CatalogueTestContext context = new(contentRoot, fileOverrides: DuplicateNamesOverride());

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.Equal("skin-d7cffc5da91e_0", Assert.Single(snapshot.Variants, variant => variant.MarketHashName == "P250 | X-Ray (Factory New)").SourceKey);
        Assert.Equal("skin-d7cffc5da91e_1", Assert.Single(snapshot.Variants, variant => variant.MarketHashName == "P250 | X-Ray (Minimal Wear)").SourceKey);
        Assert.DoesNotContain(snapshot.Variants, variant => variant.SourceKey.Contains("_duplicate_", StringComparison.Ordinal));
        Assert.Contains(snapshot.Variants, variant => variant.SourceKey == "skin-d7cffc5da91e_2_without_name" && variant.MarketHashName is null);
        Assert.Equal(2, snapshot.Variants.Count(variant => variant.MarketHashName is null));
    }

    [Fact]
    public async Task ContentHashStillCoversTheRawFileBytes()
    {
        using CatalogueTestContext context = new(contentRoot, fileOverrides: DuplicateNamesOverride());

        CounterStrike2CatalogueSnapshot snapshot = await context.Source.GetSnapshotAsync(CancellationToken.None);

        Dictionary<string, byte[]> files = [];
        foreach (string fileName in ByMykelCatalogueFilesForTests.All)
        {
            string path = fileName == "skins_not_grouped.json" ? DuplicateNamesFixturePath() : CatalogueTestContext.FixturePathFor(fileName);
            files[fileName] = await File.ReadAllBytesAsync(path);
        }

        Assert.Equal(ByMykelCatalogueParser.ComputeContentHash(files), snapshot.ContentHash);
        Assert.Equal(
            await File.ReadAllBytesAsync(DuplicateNamesFixturePath()),
            await File.ReadAllBytesAsync(Path.Combine(context.CopyDirectory, "skins_not_grouped.json")));
    }

    [Fact]
    public void MergeKeepsASkinWhoseVariantsWereAllDropped()
    {
        CatalogueSkin skin = new("skin-a", "A", null, null, null, null, null, null, null, null, null, false, false, null, [], []);
        CatalogueSkin otherSkin = new("skin-b", "B", null, null, null, null, null, null, null, null, null, false, false, null, [], []);
        CatalogueVariant first = new("a_0", "skin-a", "A", "Name", null, false, false, false, null, null, null, null);
        CatalogueVariant second = new("b_0", "skin-b", "B", "Name", null, false, false, false, null, null, null, null);
        CatalogueVariant third = new("b_1", "skin-b", "B", "Name", null, false, false, false, null, null, null, null);
        ParsedCatalogue parsed = new([skin, otherSkin], [first, second, third], [], [], [], new Dictionary<string, int>());

        MarketHashNameMerge merge = ByMykelCatalogueParser.MergeDuplicateMarketHashNames(parsed);

        Assert.Equal([first], merge.Catalogue.Variants);
        Assert.Equal(2, merge.Catalogue.Skins.Count);
        Assert.Equal(1, merge.NamesWithDuplicates);
        Assert.Equal(2, merge.RecordsDropped);
    }

    [Fact]
    public async Task SkinWithoutNameIsInvalidAndKeepsTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        string changed = CatalogueTestContext.WriteChangedFixture(contentRoot, "skins.json", records =>
        {
            records[0]!["name"] = string.Empty;
            return records;
        });
        using CatalogueTestContext second = new(contentRoot, fileOverrides: new Dictionary<string, string> { ["skins.json"] = changed });
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Equal(downloaded.ContentHash, snapshot.ContentHash);
    }

    [Fact]
    public async Task FileThatShrankByMoreThanTheMaximumIsInvalidAndKeepsTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        string changed = CatalogueTestContext.WriteChangedFixture(contentRoot, "crates.json", records =>
        {
            for (int index = records.Count - 1; index >= records.Count / 2; index--)
            {
                records.RemoveAt(index);
            }

            return records;
        });
        using CatalogueTestContext second = new(contentRoot, fileOverrides: new Dictionary<string, string> { ["crates.json"] = changed });
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Equal(downloaded.ContentHash, snapshot.ContentHash);
    }

    [Fact]
    public async Task ChangedValidDownloadReplacesTheLastGoodCopy()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        string changed = CatalogueTestContext.WriteChangedFixture(contentRoot, "skins.json", records =>
        {
            records[0]!["name"] = "A renamed skin";
            return records;
        });
        using CatalogueTestContext second = new(contentRoot, fileOverrides: new Dictionary<string, string> { ["skins.json"] = changed });
        CounterStrike2CatalogueSnapshot snapshot = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.False(snapshot.IsLastGoodCopy);
        Assert.NotEqual(downloaded.ContentHash, snapshot.ContentHash);
        using CatalogueTestContext third = new(contentRoot, enabled: false);
        CounterStrike2CatalogueSnapshot fromDisk = await third.Source.GetSnapshotAsync(CancellationToken.None);
        Assert.Equal(snapshot.ContentHash, fromDisk.ContentHash);
        Assert.Equal("A renamed skin", fromDisk.Skins[0].Name);
    }

    [Fact]
    public async Task DisabledReturnsTheLastGoodCopyWithoutARequest()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot downloaded = await first.Source.GetSnapshotAsync(CancellationToken.None);

        using CatalogueTestContext disabled = new(contentRoot, enabled: false);
        CounterStrike2CatalogueSnapshot snapshot = await disabled.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.Empty(disabled.Handler.ReceivedRequests);
        Assert.True(snapshot.IsLastGoodCopy);
        Assert.Equal(downloaded.ContentHash, snapshot.ContentHash);
        Assert.Equal(downloaded.RetrievedAtUtc, snapshot.RetrievedAtUtc);
        Assert.Equal(downloaded.Variants.Count, snapshot.Variants.Count);
    }

    [Fact]
    public async Task DisabledWithoutACopyThrowsAndSendsNoRequest()
    {
        using CatalogueTestContext disabled = new(contentRoot, enabled: false);

        await Assert.ThrowsAsync<CatalogueUnavailableException>(() => disabled.Source.GetSnapshotAsync(CancellationToken.None));

        Assert.Empty(disabled.Handler.ReceivedRequests);
    }

    [Fact]
    public async Task FailedDownloadWithoutACopyThrows()
    {
        using CatalogueTestContext context = new(contentRoot, statusOverrides: new Dictionary<string, HttpStatusCode> { ["agents.json"] = HttpStatusCode.NotFound });

        await Assert.ThrowsAsync<CatalogueUnavailableException>(() => context.Source.GetSnapshotAsync(CancellationToken.None));

        Assert.False(File.Exists(Path.Combine(context.CopyDirectory, "manifest.json")));
    }

    [Fact]
    public async Task DamagedCopyIsNotUsed()
    {
        using CatalogueTestContext first = new(contentRoot);
        await first.Source.GetSnapshotAsync(CancellationToken.None);
        await File.WriteAllTextAsync(Path.Combine(first.CopyDirectory, "skins.json"), "[]");

        using CatalogueTestContext disabled = new(contentRoot, enabled: false);

        await Assert.ThrowsAsync<CatalogueUnavailableException>(() => disabled.Source.GetSnapshotAsync(CancellationToken.None));
    }

    [Fact]
    public async Task ContentHashIsStableForEqualInput()
    {
        using CatalogueTestContext first = new(contentRoot);
        CounterStrike2CatalogueSnapshot one = await first.Source.GetSnapshotAsync(CancellationToken.None);
        using CatalogueTestContext second = new(CatalogueTestContext.CreateContentRoot());
        CounterStrike2CatalogueSnapshot two = await second.Source.GetSnapshotAsync(CancellationToken.None);

        Assert.Equal(one.ContentHash, two.ContentHash);
        Directory.Delete(second.ContentRoot, recursive: true);
    }

    [Fact]
    public void ContentHashFollowsFileNameOrderAndChangesWithContent()
    {
        Dictionary<string, byte[]> ascending = new() { ["a.json"] = [1, 2], ["b.json"] = [3] };
        Dictionary<string, byte[]> descending = new() { ["b.json"] = [3], ["a.json"] = [1, 2] };
        Dictionary<string, byte[]> changed = new() { ["a.json"] = [1, 2], ["b.json"] = [4] };

        Assert.Equal(ByMykelCatalogueParser.ComputeContentHash(ascending), ByMykelCatalogueParser.ComputeContentHash(descending));
        Assert.NotEqual(ByMykelCatalogueParser.ComputeContentHash(ascending), ByMykelCatalogueParser.ComputeContentHash(changed));
    }

    [Fact]
    public void FragmentIsDisabledAndHasEveryKey()
    {
        IConfigurationSection section = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.ByMykelCatalogue.json"), optional: false)
            .Build()
            .GetSection("Connectors:ByMykelCatalogue");

        Assert.False(bool.Parse(section["Enabled"]!));
        string[] keys =
        [
            "DisplayEnabled",
            "BaseAddress",
            "GitReference",
            "PinnedCommit",
            "ApiPath",
            "PollingIntervalSeconds",
            "RateLimit:TokenLimit",
            "RateLimit:TokensPerPeriod",
            "RateLimit:PeriodSeconds",
            "LastGoodCopyDirectory",
            "MaximumShrinkPercent",
            "AttributionText",
            "TermsUrl",
            "TermsReviewedOnDate",
        ];
        foreach (string key in keys)
        {
            Assert.False(string.IsNullOrWhiteSpace(section[key]), key);
        }

        Assert.Equal("86400", section["PollingIntervalSeconds"]);
        Assert.Equal("1", section["RateLimit:TokenLimit"]);
        Assert.Equal("2", section["RateLimit:PeriodSeconds"]);
        Assert.Equal("main", section["GitReference"]);
        Assert.Equal("2", section["MaximumShrinkPercent"]);

        IConfigurationRoot root = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.ByMykelCatalogue.json"), optional: false)
            .Build();
        Assert.False(root.GetSection("Marketplaces").Exists());
        Assert.False(root.GetSection("Jobs").Exists());
    }

    [Fact]
    public void ModuleRegistersTheSourceAndItsOptions()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.Shared.json"), optional: false)
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Ingestion.ByMykelCatalogue.json"), optional: false)
            .Build();
        ServiceCollection services = new();
        services.AddLogging();
        TestHostEnvironment environment = new(contentRoot);
        services.AddSingleton<IHostEnvironment>(environment);

        new ByMykelCatalogueModule().Register(services, configuration, environment);

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.IsType<ByMykelCatalogueClient>(provider.GetRequiredService<ICounterStrike2CatalogueSource>());
        Assert.IsAssignableFrom<IFeatureModule>(new ByMykelCatalogueModule());
        Assert.Equal("main", provider.GetRequiredService<IOptions<ByMykelCatalogueOptions>>().Value.GitReference);
        Assert.False(provider.GetRequiredService<IOptionsMonitor<ConnectorOptions>>().Get(ByMykelCatalogueClient.ConnectorName).Enabled);
    }

    private static string DuplicateNamesFixturePath() =>
        Path.Combine(AppContext.BaseDirectory, "Catalogue", "CounterStrike2", "Fixtures", "skins_not_grouped-with-duplicate-names.json");

    private static Dictionary<string, string> DuplicateNamesOverride() =>
        new() { ["skins_not_grouped.json"] = DuplicateNamesFixturePath() };
}
