using System.IO.Compression;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringCatalogueImportJob;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;
using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Jobs.MagicTheGatheringCatalogueImportJob;
using PrintingsJob = VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob.MagicTheGatheringPrintingsJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.MagicTheGatheringPrintingsJob;

public sealed class MagicTheGatheringPrintingsJobTests : IDisposable
{
    private readonly TemporaryConnectorDataDirectory directory = new();
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero));

    public void Dispose() => directory.Dispose();

    [Fact]
    public async Task ThePricedPaperPrintingsOfAFollowedCardAreKeptTheCheapestFirst()
    {
        WriteBulkFile(
            Line("dear", "followed", "9.50"),
            Line("cheap", "followed", "1.25"),
            Line("without-price", "followed", null),
            Line("gold-bordered", "followed", "0.10", setType: "memorabilia"),
            Line("japanese", "followed", "0.20", language: "ja"),
            Line("other-card", "other", "3.00"));
        await File.WriteAllTextAsync(Path.Combine(directory.Path, PilotCardListStore.FileName), PilotCardList.Serialize([FollowedCard()]));
        var store = new MagicTheGatheringPrintingStore(directory);

        var result = await RunAsync(store);

        Assert.Equal("2 printings of 1 cards", result.Summary);
        var printings = Assert.Single((await store.ReadAsync(CancellationToken.None))!.Cards);
        Assert.Equal("followed", printings.Key);
        Assert.Equal(["cheap", "dear"], printings.Value.Shown.Select(printing => printing.ScryfallIdentifier));
        Assert.Equal(new MagicTheGatheringPricedPrinting("cheap", "Set of cheap", 2020, 1.25m, "https://cards.example.test/c/h/cheap.jpg"), printings.Value.Shown[0]);
        Assert.Equal("nothing new", (await RunAsync(store)).Summary);
    }

    [Fact]
    public async Task WithoutAFileOrCardsNothingHappens()
    {
        var store = new MagicTheGatheringPrintingStore(directory);

        Assert.True((await RunAsync(store)).IsComplete);

        Assert.Null(await store.ReadAsync(CancellationToken.None));
    }

    [Fact]
    public void ALongRowKeepsBothEndsAndClimbsEvenly() =>
        Assert.Equal([0, 4, 5, 6], PrintingsJob.Spread([1m, 1.1m, 1.2m, 1.3m, 9m, 95m, 1000m], 4));

    [Fact]
    public void ARowOfNearlyEqualPricesStillHasDifferentPrintings() =>
        Assert.Equal([0, 1, 2, 4], PrintingsJob.Spread([1m, 1m, 1m, 1m, 1000m], 4));

    [Fact]
    public void TheFollowedPrintingIsAlwaysInTheRow() =>
        Assert.Equal([0, 3, 5, 6], PrintingsJob.Spread([1m, 1.1m, 1.2m, 1.3m, 9m, 95m, 1000m], 4, alwaysKept: 3));

    private Task<JobStepResult> RunAsync(MagicTheGatheringPrintingStore store)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var settings = new MagicTheGatheringPrintingsOptions { MaximumShown = 6 };
        settings.ExcludedSetTypes.Add("memorabilia");
        var catalogue = Options.Create(new MagicTheGatheringCatalogueImportJobOptions { PictureAddressPattern = "https://cards.example.test/{0}/{1}/{2}.jpg" });
        var job = new PrintingsJob(directory, new PilotCardListStore(directory, catalogue, clock), store, Options.Create(settings), catalogue, clock);
        return job.RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);
    }

    private static PilotCard FollowedCard() =>
        new("cheap", "followed", "Sol Ring", "set", "Set of cheap", "1", "uncommon", "Artifact", "{1}", [], 1, null);

    private static string Line(string identifier, string oracleIdentifier, string? price, string setType = "expansion", string language = "en") =>
        $$$"""{"id":"{{{identifier}}}","oracle_id":"{{{oracleIdentifier}}}","name":"Sol Ring","lang":"{{{language}}}","games":["paper"],"finishes":["nonfoil"],"set_type":"{{{setType}}}","set_name":"Set of {{{identifier}}}","released_at":"2020-05-01","prices":{"usd":{{{(price is null ? "null" : $"\"{price}\"")}}} } }""";

    private void WriteBulkFile(params string[] lines)
    {
        using (var file = File.Create(Path.Combine(directory.Path, "default-cards-20261222220643.jsonl.gz")))
        using (var gzip = new GZipStream(file, CompressionLevel.Fastest))
        {
            gzip.Write(Encoding.UTF8.GetBytes(string.Join('\n', lines)));
        }

        File.WriteAllText(Path.Combine(directory.Path, "staged-20261222220643.jsonl"), string.Empty);
    }
}
