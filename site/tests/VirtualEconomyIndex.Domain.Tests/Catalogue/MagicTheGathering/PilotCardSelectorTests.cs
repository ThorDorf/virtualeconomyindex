using System.Runtime.CompilerServices;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.MagicTheGathering;

public sealed class PilotCardSelectorTests
{
    private static readonly int[] ExcludedLineIndexes = [2, 3, 4, 5, 6, 7, 46];

    private static readonly string[] ExcludedSetTypes = ["box", "memorabilia"];

    private static readonly DateOnly YearAgo = new(2025, 12, 22);

    private static readonly PilotCardSelectionOptions FiveCards = new(1.00m, 5, 1, ExcludedSetTypes, ["sum"], YearAgo);

    [Fact]
    public void TheExtractGivesTheFiveMostPlayedCardsInOrder()
    {
        var selector = new PilotCardSelector(FiveCards);
        foreach (var card in ReadExtract())
        {
            selector.Add(card);
        }

        var selected = selector.Select();

        Assert.Equal(
            ["Lightning Bolt", "Brainstorm", "Cultivate", "Rampant Growth", "Mind Stone"],
            selected.Select(card => card.Name));
        Assert.Equal([1000, 1010, 1014, 1015, 1017], selected.Select(card => card.Rank));
        Assert.Equal(5, selected.Select(card => card.OracleIdentifier).Distinct().Count());
    }

    [Fact]
    public void AFoilOnlyCardANonEnglishPrintingATokenAnArtSeriesCardAndACardUnderTheMinimumPriceAreExcluded()
    {
        var extract = ReadExtract().ToList();

        // Lines 3 to 8 and 47 of the extract: no price, foil only, Japanese, token, art series, not in paper, under 1.00.
        var excludedIdentifiers = ExcludedLineIndexes.Select(index => extract[index].ScryfallIdentifier).ToList();
        var selector = new PilotCardSelector(new PilotCardSelectionOptions(1.00m, 1000, 1, ExcludedSetTypes, ["sum"], YearAgo));
        foreach (var card in extract)
        {
            selector.Add(card);
        }

        var selected = selector.Select();

        Assert.All(ExcludedLineIndexes.SkipLast(1), index => Assert.False(selector.IsCandidate(extract[index])));
        Assert.Empty(selected.Select(card => card.ScryfallIdentifier).Intersect(excludedIdentifiers));
        Assert.Equal(selected.Count, selected.Select(card => card.OracleIdentifier).Distinct().Count());
    }

    [Fact]
    public void ThreePrintingsOfOneCardGiveOneCardTheCheapestOne()
    {
        var selector = new PilotCardSelector(new PilotCardSelectionOptions(1.00m, 1000, 1, ExcludedSetTypes, ["sum"], YearAgo));
        foreach (var card in ReadExtract())
        {
            selector.Add(card);
        }

        var lightningBolts = selector.Select().Where(card => card.Name == "Lightning Bolt").ToList();

        var only = Assert.Single(lightningBolts);
        Assert.Equal("m10", only.SetCode);
        Assert.Equal("146", only.CollectorNumber);
    }

    [Fact]
    public void TheCheapestPrintingOfARegularSetWithAPastWinsAndACardThatCostsLessThanTheMinimumIsLeftOut()
    {
        var selector = new PilotCardSelector(FiveCards);
        selector.Add(Card("collector", "oracle-1", "Sol Ring", 1, price: 19.99m, releasedOn: new DateOnly(2026, 1, 1), setType: "box"));
        selector.Add(Card("not for play", "oracle-1", "Sol Ring", 1, price: 1.05m, setType: "memorabilia"));
        selector.Add(Card("newest", "oracle-1", "Sol Ring", 1, price: 1.40m, releasedOn: new DateOnly(2025, 1, 1)));
        selector.Add(Card("cheapest", "oracle-1", "Sol Ring", 1, price: 1.24m));
        selector.Add(Card("wrong price", "oracle-1", "Sol Ring", 1, price: 1.01m, setCode: "sum"));
        selector.Add(Card("without a past", "oracle-1", "Sol Ring", 1, price: 1.10m, releasedOn: new DateOnly(2026, 6, 1)));
        selector.Add(Card("only a new one", "oracle-3", "New Card", 3, price: 2m, releasedOn: new DateOnly(2026, 6, 1)));
        selector.Add(Card("cheap", "oracle-2", "Command Tower", 2, price: 0.17m));
        selector.Add(Card("dear", "oracle-2", "Command Tower", 2, price: 5.40m));

        Assert.Equal(["cheapest", "only a new one"], selector.Select().Select(card => card.ScryfallIdentifier));
    }

    [Fact]
    public void AtOnePriceTheNewestPrintingWinsWhateverTheOrderOfTheFile()
    {
        var older = Card("a", "oracle-1", "Card One", 10, releasedOn: new DateOnly(2010, 1, 1), collectorNumber: "1");
        var newer = Card("b", "oracle-1", "Card One", 10, releasedOn: new DateOnly(2020, 1, 1), collectorNumber: "99");

        foreach (var order in new[] { new[] { older, newer }, new[] { newer, older } })
        {
            var selector = new PilotCardSelector(new PilotCardSelectionOptions(1.00m, 5, 1, ExcludedSetTypes, ["sum"], YearAgo));
            foreach (var card in order)
            {
                selector.Add(card);
            }

            Assert.Equal("b", Assert.Single(selector.Select()).ScryfallIdentifier);
        }
    }

    [Theory]
    [InlineData("9", "10", true)]
    [InlineData("10", "9", false)]
    [InlineData("12", "12a", true)]
    [InlineData("12", "★12", true)]
    public void CollectorNumbersCompareByTheirNumericPartFirst(string left, string right, bool leftIsFirst)
    {
        Assert.Equal(leftIsFirst, PilotCardSelector.CompareCollectorNumbers(left, right) < 0);
    }

    [Fact]
    public void ACardWithoutARankOrBelowThePriceIsNotACandidate()
    {
        var selector = new PilotCardSelector(FiveCards);
        selector.Add(Card("a", "oracle-1", "No Rank", null));
        selector.Add(Card("b", "oracle-2", "Cheap", 10, price: 0.99m));
        selector.Add(Card("c", "oracle-3", "Exactly One", 11, price: 1.00m));
        selector.Add(Card("d", string.Empty, "Reversible Card Without Its Own Oracle Identifier", 12));

        Assert.Equal(["Exactly One"], selector.Select().Select(card => card.Name));
    }

    [Fact]
    public void FewerCardsThanTheMinimumIsAnErrorAndSelectsNothing()
    {
        var selector = new PilotCardSelector(new PilotCardSelectionOptions(1.00m, 400, 300, ExcludedSetTypes, ["sum"], YearAgo));
        foreach (var card in ReadExtract())
        {
            selector.Add(card);
        }

        var exception = Assert.Throws<PilotCardSelectionException>(selector.Select);
        Assert.Contains("49 cards", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheListSurvivesAWriteAndARead()
    {
        var selector = new PilotCardSelector(FiveCards);
        foreach (var card in ReadExtract())
        {
            selector.Add(card);
        }

        var selected = selector.Select();
        var read = PilotCardList.Deserialize(PilotCardList.Serialize(selected));

        Assert.Equal(selected.Select(card => card.ScryfallIdentifier), read.Select(card => card.ScryfallIdentifier));
        Assert.Equal(selected[0].Colours, read[0].Colours);
    }

    [Fact]
    public void TwoEntriesWithOneOracleIdentifierAreRefused()
    {
        var card = new PilotCard("a", "oracle", "Name", "set", "Set", "1", "rare", "Instant", null, [], 1, null);

        Assert.Throws<FormatException>(() => PilotCardList.Deserialize(PilotCardList.Serialize([card, card])));
    }

    [Fact]
    public void ALineThatIsNotOneCardObjectIsRefused()
    {
        Assert.Throws<FormatException>(() => ScryfallCardLineParser.Parse("[1,2]"));
        Assert.Throws<FormatException>(() => ScryfallCardLineParser.Parse("{\"name\":\"No identifiers\"}"));
        Assert.Throws<FormatException>(() => ScryfallCardLineParser.Parse("{not json"));
    }

    [Fact]
    public void ACardWithFacesTakesManaCostAndColoursFromItsFirstFace()
    {
        var card = ScryfallCardLineParser.Parse(
            """{"id":"a","oracle_id":"o","name":"A // B","type_line":"Creature — Human // Creature — Wolf","card_faces":[{"mana_cost":"{1}{G}","colors":["G"]},{"mana_cost":"","colors":["G"]}]}""");

        Assert.Equal("{1}{G}", card.ManaCost);
        Assert.Equal(["G"], card.Colours);
    }

    private static ScryfallCard Card(
        string identifier,
        string oracleIdentifier,
        string name,
        int? rank,
        decimal price = 5m,
        DateOnly? releasedOn = null,
        string collectorNumber = "1",
        string setType = "expansion",
        string setCode = "set") =>
        new(identifier, oracleIdentifier, name, "en", ["paper"], ["nonfoil"], "normal", price, rank, releasedOn ?? new DateOnly(2020, 1, 1), setCode, "Set", setType, collectorNumber, "rare", "Instant", "{R}", ["R"], 1);

    internal static IEnumerable<ScryfallCard> ReadExtract()
    {
        var path = Path.Combine(Path.GetDirectoryName(SourceFilePath())!, "Fixtures", "default-cards-extract.jsonl");
        foreach (var line in File.ReadLines(path).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            yield return ScryfallCardLineParser.Parse(line);
        }
    }

    private static string SourceFilePath([CallerFilePath] string path = "") => path;
}
