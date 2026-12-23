using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Tests.Seo.Patterns;

public sealed class PagePatternBuilderTests
{
    private const string BrandSuffix = " - Virtual Economy Index";
    private readonly IPagePatternBuilder builder = PatternBuilderFactory.CreatePage();

    private static Dictionary<string, string> Values(params (string Key, string Value)[] pairs) =>
        pairs.ToDictionary(pair => pair.Key, pair => pair.Value);

    public static TheoryData<PagePatternType, string[], string, string, string> TypeRows() => new()
    {
        { PagePatternType.GameHub, ["gameTag=CS2", "gameName=Counter-Strike 2", "marketplaceCount=12"],
            "CS2 Skin Prices and Market Indexes",
            "Live Counter-Strike 2 skin prices from 12 marketplaces, the VEI CS2 100 index, today's movers and free trading calculators.",
            "Counter-Strike 2 skin prices" },
        { PagePatternType.GameHubInGameCurrency, ["gameTag=OSRS", "gameName=Old School RuneScape"],
            "OSRS GE Prices: Every Item With Price History",
            "Old School RuneScape Grand Exchange prices in coins, updated through the day. See what rose and fell today, with a price chart for every item.",
            "Old School RuneScape Grand Exchange prices" },
        { PagePatternType.ItemListInGameCurrency, ["weapon=Members items", "count=3400", "gameTag=OSRS", "low=1 gp", "high=1,500,000,000 gp"],
            "OSRS Members items: Prices for All 3400",
            "Members items in OSRS: 3400 prices from 1 gp to 1,500,000,000 gp, each with its change over a day, a week and a month.",
            "Members items price list" },
        { PagePatternType.ItemInGameCurrency, ["item=Dragon bones", "gameTag=OSRS", "gameName=Old School RuneScape", "low=3,954 gp"],
            "Dragon bones GE Price and Chart (OSRS)",
            "Dragon bones costs 3,954 gp on the Grand Exchange in Old School RuneScape. See how the price moved over a week, a month and three months.",
            "Dragon bones" },
        { PagePatternType.ItemList, ["listName=AK-47 Skins", "unitName=Skins", "listPhrase=AK-47 skins", "sentenceStart=AK-47 skins", "count=62", "gameTag=CS2", "low=$1.20", "high=$9,800"],
            "AK-47 Skins: Prices for All 62 Skins (CS2)",
            "All 62 AK-47 skins from $1.20 to $9,800, with 30-day change, cheapest marketplace and liquidity for each.",
            "AK-47 skins and prices" },
        { PagePatternType.Item, ["item=AK-47 | Redline", "gameTag=CS2", "low=$12.34", "marketplaceCount=9", "historyLength=2 years", "contents=the spread between markets and every exterior"],
            "AK-47 | Redline Price, Chart and Markets (CS2)",
            "AK-47 | Redline costs from $12.34 across 9 marketplaces. See 2 years of price history, the spread between markets and every exterior.",
            "AK-47 | Redline" },
        { PagePatternType.Variant, ["item=AK-47 | Redline", "variant=Field-Tested", "gameTag=CS2", "low=$12.34", "cheapestMarketplace=Skinport", "marketplaceCount=9"],
            "AK-47 | Redline (Field-Tested) Price and Chart (CS2)",
            "AK-47 | Redline in Field-Tested costs from $12.34 on Skinport. Compare 9 marketplaces and see price history.",
            "AK-47 | Redline (Field-Tested)" },
        { PagePatternType.Case, ["case=Revolution Case", "gameTag=CS2", "price=$0.55", "count=17"],
            "Revolution Case Price, Contents and Expected Value (CS2)",
            "Revolution Case costs $0.55. It contains 17 items; see each item's price and the computed expected value.",
            "Revolution Case" },
        { PagePatternType.CaseWithoutExpectedValue, ["case=Revolution Case", "gameTag=CS2", "price=$0.55", "count=17"],
            "Revolution Case Price and Contents (CS2)",
            "Revolution Case costs $0.55. It contains 17 items; see every item by rarity with its current price. Updated daily from live market data.",
            "Revolution Case" },
        { PagePatternType.Collection, ["collection=The Dust 2 Collection", "gameTag=CS2", "count=13", "low=$0.10", "high=$250.00"],
            "The Dust 2 Collection: All Skins and Prices (CS2)",
            "All 13 skins in The Dust 2 Collection by rarity, with prices from $0.10 to $250.00 and 30-day change.",
            "The Dust 2 Collection" },
        { PagePatternType.Movers, ["gameTag=CS2", "direction=Gainers", "directionLowerCase=gainers", "movement=rose"],
            "Biggest CS2 Skin Price Gainers: 24 Hours, 7 and 30 Days",
            "The CS2 skins that rose most in price, filtered for real trading volume. Updated daily.",
            "CS2 price gainers" },
        { PagePatternType.Marketplace, ["marketplace=Skinport", "fee=12", "difference=4.5", "aboveOrBelow=below", "count=1,200"],
            "Skinport Fees, Price Level and Liquidity",
            "Skinport charges 12% to sell. Its prices are 4.5% below the cross-market median across 1,200 items.",
            "Skinport" },
        { PagePatternType.Comparison, ["first=Skinport", "second=DMarket", "percentage=61", "count=800"],
            "Skinport vs DMarket: Fees, Prices and Liquidity Compared",
            "Skinport is cheaper on 61% of 800 items priced on both. Compare seller fees, payout methods and listing depth.",
            "Skinport vs DMarket" },
        { PagePatternType.Index, ["indexName=VEI CS2 100", "definition=the 100 most traded skins by value"],
            "VEI CS2 100: Value Today, Chart and Constituents",
            "VEI CS2 100 tracks the 100 most traded skins by value. See the daily close, history and every constituent with its weight.",
            "VEI CS2 100" },
        { PagePatternType.Statistics, ["topic=Skin Market", "year=2026", "summary=The skin market holds 4.2 million listings and traded 310 million dollars in the last 30 days, said the source."],
            "Skin Market Statistics 2026",
            "The skin market holds 4.2 million listings and traded 310 million dollars in the last 30 days, said the source.",
            "Skin Market statistics 2026" },
        { PagePatternType.Release, ["release=Revolution Case", "date=10 Oct 2024", "count=17"],
            "Revolution Case: All Skins, Prices and Release Date",
            "Revolution Case was released on 10 Oct 2024 with 17 new skins. Live prices for every item, updated hourly.",
            "Revolution Case" },
        { PagePatternType.GlossaryTerm, ["term=Float", "gameTag=CS2", "definition=Float is the wear value of a skin between 0 and 1, which decides its exterior and often its price."],
            "Float: Meaning in CS2 Trading",
            "Float is the wear value of a skin between 0 and 1, which decides its exterior and often its price.",
            "Float" },
        { PagePatternType.Methodology, ["metric=Liquidity Score", "summary=How the liquidity score combines trading volume, listing depth and spread into one number from 0 to 100, with the formula shown."],
            "How Liquidity Score Is Calculated - Methodology",
            "How the liquidity score combines trading volume, listing depth and spread into one number from 0 to 100, with the formula shown.",
            "How Liquidity Score is calculated" },
    };

    private static Dictionary<string, string> Parse(string[] pairs) =>
        pairs.Select(pair => pair.Split('=', 2)).ToDictionary(parts => parts[0], parts => parts[1]);

    [Theory]
    [MemberData(nameof(TypeRows))]
    public void BuildsTitleDescriptionAndHeadingOfPlaybookSection32(
        PagePatternType type, string[] pairs, string expectedTitle, string expectedDescription, string expectedHeading)
    {
        var values = Parse(pairs);

        Assert.Equal(expectedHeading, builder.BuildHeading(type, values));
        var expectedWithExtension = expectedDescription.Length < 120
            ? expectedDescription + (type is PagePatternType.GameHubInGameCurrency or PagePatternType.ItemListInGameCurrency or PagePatternType.ItemInGameCurrency
                ? " Updated through the day."
                : " Updated daily from live market data.")
            : expectedDescription;
        Assert.Equal(expectedWithExtension, builder.BuildDescription(type, values));
        var title = builder.BuildTitle(type, values);
        var expected = expectedTitle.Length + BrandSuffix.Length <= 60 ? expectedTitle + BrandSuffix : expectedTitle;
        Assert.Equal(expected, title);
    }

    [Fact]
    public void ItemTitleMatchesTheAcceptanceExample()
    {
        var title = builder.BuildTitle(PagePatternType.Item, Values(("item", "AK-47 | Redline"), ("gameTag", "CS2")));

        Assert.Equal("AK-47 | Redline Price, Chart and Markets (CS2)", title);
    }

    /// <summary>People search for the place where a game trades, and two games can hold an item of the same name.</summary>
    [Theory]
    [InlineData("OSRS")]
    [InlineData("RS3")]
    [InlineData("GW2")]
    [InlineData("PoE")]
    [InlineData("PoE 2")]
    [InlineData("Warframe")]
    [InlineData("FFXIV")]
    [InlineData("EVE")]
    [InlineData("SkyBlock")]
    public void AGameWithItsOwnCurrencyHasItsOwnWordsAndNamesItselfInEveryItemTitle(string gameTag)
    {
        foreach (var item in new[] { "Coal", "Superior weapon crystal of the seventh king", "A very long name of an item that fills nearly the whole title" })
        {
            var title = builder.BuildTitle(PagePatternType.ItemInGameCurrency, Values(("item", item), ("gameTag", gameTag)));

            Assert.InRange(title.Length, 1, 60);
            Assert.Contains(gameTag, title, StringComparison.Ordinal);
        }

        var hub = Values(("gameTag", gameTag), ("gameName", gameTag));
        Assert.InRange(builder.BuildDescription(PagePatternType.GameHubInGameCurrency, hub).Length, 120, 155);
        Assert.DoesNotContain("Item Prices and Price History", builder.BuildTitle(PagePatternType.GameHubInGameCurrency, hub), StringComparison.Ordinal);
    }

    [Fact]
    public void EveryPagePatternTypeHasATypedRow()
    {
        var typedRows = TypeRows().Select(row => (PagePatternType)row[0]).ToHashSet();

        Assert.Equal(Enum.GetValues<PagePatternType>().ToHashSet(), typedRows);
    }

    [Fact]
    public void ASixtyCharacterItemNameIsTheWholeTitle()
    {
        var itemName = "Sticker Capsule Souvenir Package Dust Two Champion Winners";
        itemName = itemName.PadRight(60, 'x').Insert(30, " ")[..60];
        Assert.Equal(60, itemName.Length);

        var title = builder.BuildTitle(PagePatternType.Item, Values(("item", itemName), ("gameTag", "CS2")));

        Assert.Equal(itemName, title);
    }

    [Theory]
    [InlineData(4, true)]
    [InlineData(5, false)]
    public void BrandSuffixIsAddedAtThirtySixCharactersAndNotAtThirtySeven(int metricLength, bool brandExpected)
    {
        // "How {metric} Is Calculated - Methodology" has 32 fixed characters.
        var title = builder.BuildTitle(PagePatternType.Methodology, Values(("metric", new string('m', metricLength))));

        Assert.Equal(brandExpected ? 36 + BrandSuffix.Length : 37, title.Length);
        Assert.Equal(brandExpected, title.EndsWith(BrandSuffix, StringComparison.Ordinal));
    }

    [Fact]
    public void PageTwoAddsThePageSuffixBeforeTheBrandSuffix()
    {
        var title = builder.BuildTitle(PagePatternType.ItemList, Values(("listName", "AK-47 Skins"), ("unitName", "Skins"), ("count", "62"), ("gameTag", "CS2")), pageNumber: 2);

        Assert.Equal("AK-47 Skins: Prices for All 62 Skins (CS2) - Page 2", title);
    }

    [Fact]
    public void PageOneAddsNoPageSuffix()
    {
        var title = builder.BuildTitle(PagePatternType.Marketplace, Values(("marketplace", "Skinport")), pageNumber: 1);

        Assert.DoesNotContain("Page", title, StringComparison.Ordinal);
    }

    [Fact]
    public void GameTagIsDroppedBeforeTheLastNoun()
    {
        var title = builder.BuildTitle(
            PagePatternType.Item, Values(("item", "StatTrak M4A1-S | Hyper Beast Mk2"), ("gameTag", "CS2")));

        Assert.Equal("StatTrak M4A1-S | Hyper Beast Mk2 Price, Chart and Markets", title);
    }

    [Fact]
    public void MissingTokenThrowsAndNamesTheToken()
    {
        var exception = Assert.Throws<KeyNotFoundException>(
            () => builder.BuildTitle(PagePatternType.Item, Values(("item", "AK-47 | Redline"))));

        Assert.Contains("gameTag", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void HandWrittenTitleGetsBrandOnlyWhenItFits()
    {
        Assert.Equal("CS2 Float Calculator - Virtual Economy Index", builder.FinishHandWrittenTitle("CS2 Float Calculator"));
        Assert.Equal(
            "A hand written title that is already long enough to refuse the brand",
            builder.FinishHandWrittenTitle("A hand written title that is already long enough to refuse the brand"));
        Assert.Equal("CS2 Float Calculator - Page 3 - Virtual Economy Index", builder.FinishHandWrittenTitle("CS2 Float Calculator", 3));
    }

    [Theory]
    [InlineData("Sticker | Ninjas in Pyjamas (Holo) | Katowice 2014", "Sticker | Ninjas in Pyjamas (Holo) | Katowice 2014 Price")]
    [InlineData("Sticker | Virtus.Pro (Holo) | Katowice 2014 Challengers Two", "Sticker | Virtus.Pro (Holo) | Katowice 2014 Challengers Two")]
    public void ALongNameKeepsItsLastWordsInTheTitle(string item, string expected)
    {
        Assert.Equal(expected, builder.BuildTitle(PagePatternType.Item, Values(("item", item), ("gameTag", "CS2"))));
    }

    [Theory]
    [InlineData(119, true)]
    [InlineData(120, false)]
    public void ShortDescriptionsGetTheExtensionFromOneHundredTwentyCharacters(int length, bool extended)
    {
        var summary = BuildText(length);

        var description = builder.BuildDescription(PagePatternType.Statistics, Values(("summary", summary)));

        if (extended)
        {
            Assert.StartsWith(summary + " ", description, StringComparison.Ordinal);
            Assert.True(description.Length > length);
        }
        else
        {
            Assert.Equal(summary, description);
        }
    }

    [Theory]
    [InlineData(155, false)]
    [InlineData(156, true)]
    [InlineData(400, true)]
    public void LongDescriptionsAreCutAtAWordBoundaryOfAtMostOneHundredFiftyFiveCharacters(int length, bool cut)
    {
        var summary = BuildText(length);

        var description = builder.BuildDescription(PagePatternType.Statistics, Values(("summary", summary)));

        if (!cut)
        {
            Assert.Equal(summary, description);
            return;
        }

        Assert.InRange(description.Length, 100, 155);
        Assert.EndsWith(".", description, StringComparison.Ordinal);
        Assert.StartsWith(description[..^1], summary, StringComparison.Ordinal);
        Assert.Equal(' ', summary[description.Length - 1]);
    }

    [Fact]
    public void ExtensionTextIsThirtyToFiftyCharactersForEveryType()
    {
        foreach (var type in Enum.GetValues<PagePatternType>())
        {
            var shortSummary = Values(("summary", "x"), ("definition", "x"));
            if (type is PagePatternType.Statistics or PagePatternType.Methodology or PagePatternType.GlossaryTerm)
            {
                var description = builder.BuildDescription(type, shortSummary);
                var extension = description[(description.IndexOf(' ', StringComparison.Ordinal) + 1)..];
                Assert.InRange(extension.Length, 30, 50);
            }
        }
    }

    [Fact]
    public void TitlePatternsUseNoNumericTokenExceptCountOnItemListAndYearOnStatistics()
    {
        var resourcePath = Path.Combine(
            AppContext.BaseDirectory, "..", "..", "..", "..", "..", "src", "VirtualEconomyIndex.Web",
            "Resources", "Seo", "Patterns", "PagePatternBuilder.resx");
        var numericTokens = new[] { "count", "year", "price", "low", "high", "fee", "difference", "percentage", "date", "marketplaceCount", "historyLength" };
        var document = System.Xml.Linq.XDocument.Load(resourcePath);

        foreach (var data in document.Descendants("data"))
        {
            var name = data.Attribute("name")!.Value;
            if (!name.Contains(".Title", StringComparison.Ordinal))
            {
                continue;
            }

            var value = data.Element("value")!.Value;
            foreach (var token in numericTokens.Where(token => value.Contains("{" + token + "}", StringComparison.Ordinal)))
            {
                var allowed = (token == "count" && name.StartsWith("ItemList", StringComparison.Ordinal))
                    || (token == "year" && name.StartsWith("Statistics.", StringComparison.Ordinal));
                Assert.True(allowed, $"{name} uses the numeric token {token}.");
            }
        }
    }

    private static string BuildText(int length)
    {
        var text = new System.Text.StringBuilder();
        while (text.Length < length)
        {
            text.Append("word ");
        }

        var result = text.ToString()[..length];
        return result.TrimEnd().PadRight(length, 'd');
    }
}
