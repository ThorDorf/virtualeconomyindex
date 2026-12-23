using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.TradeUpCalculator;

/// <summary>The two collections of the worked example of product specification section 5.6, and one item for each rule that can fail.</summary>
internal sealed class FakeTradeUpContractQuery : ITradeUpContractQuery
{
    public const int RestrictedRank = 4;

    private static readonly DateTime ObservedAtUtc = new(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc);

    private static readonly TradeUpContractInputReadModel[] KnownInputs =
    [
        Input("alpha-input", 1),
        Input("beta-input", 2),
        Input("unpriced-input", 1) with { ReferencePrice = null },
        Input("free-input", 1) with { ReferencePrice = Price(0m) },
        Input("classified-input", 1) with { RarityRank = 5, RarityName = "Classified" },
        Input("covert-input", 1) with { RarityRank = 6, RarityName = "Covert" },
        Input("stattrak-input", 1) with { IsStatTrak = true },
        Input("souvenir-input", 1) with { IsSouvenir = true },
        Input("lonely-input", 3),
        Input("named-input", 1) with { Reference = "Named | Input (Field-Tested)" },
        Input("bare-input", 1) with { Reference = "Bare | Input", VariantSlug = "minimal-wear", Exterior = Exterior.MinimalWear },
        Input("bare-input", 1) with { Reference = "Bare | Input" },
        Input("bare-input", 1) with { Reference = "StatTrak™ Bare | Input (Field-Tested)", MarketHashName = "StatTrak™ Bare | Input (Field-Tested)" },
    ];

    /// <summary>What every priced skin costs, when not the 1.80 of the worked example.</summary>
    public decimal? InputPrice { get; init; }

    public decimal? LastPrice { get; init; } = 5m;

    public Task<TradeUpContractReadModel?> GetAsync(string gameSlug, IReadOnlyCollection<string> variantReferences, CancellationToken cancellationToken) =>
        Task.FromResult<TradeUpContractReadModel?>(Offered ?? new TradeUpContractReadModel(
            KnownInputs
                .Where(input => variantReferences.Contains(input.Reference))
                .Select(input => InputPrice is { } price && input.ReferencePrice is { Amount: > 0m } ? input with { ReferencePrice = Price(price) } : input)
                .ToList(),
            [
                Candidate("alpha-one", 1, 30m),
                Candidate("alpha-two", 1, 12m),
                Candidate("beta-one", 2, 40m),
                Candidate("beta-two", 2, 8m),
                Candidate("beta-three", 2, LastPrice),
            ])
        {
            UnusableReferences = [.. variantReferences.Intersect(["case.standard"])],
        });

    /// <summary>What the strip offers and every request finds; null for nothing in the strip and the skins above.</summary>
    public TradeUpContractReadModel? Offered { get; init; }

    public Task<TradeUpContractReadModel?> GetByRarityAsync(string gameSlug, string rarityName, bool isStatTrak, CancellationToken cancellationToken) =>
        Task.FromResult(rarityName == "Restricted" && !isStatTrak ? Offered : null);

    internal static TradeUpContractInputReadModel Input(string itemSlug, int collection) =>
        new(
            itemSlug + ".field-tested",
            itemSlug,
            itemSlug,
            "Field-Tested",
            "field-tested",
            collection,
            CollectionName(collection),
            "Restricted",
            RestrictedRank,
            false,
            false,
            Exterior.FieldTested,
            0.06m,
            0.80m,
            Price(1.80m));

    internal static TradeUpContractCandidateReadModel Candidate(string itemSlug, int collection, decimal? price) =>
        new(
            collection,
            CollectionName(collection),
            itemSlug,
            itemSlug,
            0.00m,
            0.80m,
            [
                new TradeUpContractVariantReadModel(Exterior.MinimalWear, false, price is { } amount ? Price(amount) : null),
                new TradeUpContractVariantReadModel(Exterior.MinimalWear, true, Price(100m)),
            ]);

    private static string CollectionName(int collection) => $"The Sample Collection {collection}";

    private static PriceReadModel Price(decimal amount) => new(amount, "USD", null, null, ObservedAtUtc);
}
