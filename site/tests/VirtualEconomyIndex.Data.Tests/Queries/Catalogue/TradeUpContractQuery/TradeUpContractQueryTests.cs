using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class TradeUpContractQueryTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task Inputs_carry_rarity_collection_float_range_and_price_and_candidates_come_from_the_tier_above()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();

        var contract = await query.GetAsync("cs2", ["famas-sergeant.field-tested", "ak-47-redline.stattrak-field-tested"], CancellationToken.None);

        Assert.NotNull(contract);
        Assert.Equal(2, contract.Inputs.Count);
        var redline = contract.Inputs[0];
        Assert.Equal("ak-47-redline.stattrak-field-tested", redline.Reference);
        Assert.Equal(("AK-47 | Redline", "The Phoenix Collection", "Classified"), (redline.ItemName, redline.CollectionName, redline.RarityName));
        Assert.True(redline.IsStatTrak);
        Assert.False(redline.IsSouvenir);
        Assert.Equal((0.10m, 0.70m, Exterior.FieldTested), (redline.MinimumFloat, redline.MaximumFloat, redline.Exterior));
        var sergeant = contract.Inputs[1];
        Assert.Equal(redline.RarityRank, sergeant.RarityRank + 1);
        Assert.NotNull(sergeant.ReferencePrice);

        // One tier above Restricted is the Redline, one above Classified the Asiimov; the knife of the case is no candidate.
        Assert.Equal(["AK-47 | Redline", "AWP | Asiimov"], contract.Candidates.Select(candidate => candidate.ItemName).Order(StringComparer.Ordinal));
        var redlineCandidate = contract.Candidates.Single(candidate => candidate.ItemSlug == "ak-47-redline");
        Assert.Equal(8, redlineCandidate.Variants.Count);
        Assert.Equal(31.65m, redlineCandidate.Variants.Single(variant => variant is { Exterior: Exterior.FieldTested, IsStatTrak: false }).ReferencePrice?.Amount);
    }

    [Fact]
    public async Task A_market_hash_name_finds_the_same_variant_as_its_slugs()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();

        var contract = await query.GetAsync("cs2", ["AK-47 | Redline (Field-Tested)"], CancellationToken.None);

        var input = Assert.Single(contract!.Inputs);
        Assert.Equal(("ak-47-redline", "field-tested", 31.65m), (input.ItemSlug, input.VariantSlug, input.ReferencePrice!.Amount));
    }

    [Fact]
    public async Task A_name_without_its_exterior_finds_every_exterior()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();

        var contract = await query.GetAsync("cs2", ["AK-47 | Redline"], CancellationToken.None);

        Assert.Equal(
            [Exterior.MinimalWear, Exterior.FieldTested, Exterior.WellWorn, Exterior.BattleScarred],
            contract!.Inputs.Select(input => input.Exterior));
        Assert.All(contract.Inputs, input => Assert.Equal(("AK-47 | Redline", false), (input.Reference, input.IsStatTrak)));
        Assert.Equal("AK-47 | Redline (Minimal Wear)", contract.Inputs[0].MarketHashName);
        Assert.Empty(contract.UnusableReferences);
    }

    [Fact]
    public async Task Unknown_references_and_items_outside_a_collection_are_left_out()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();

        var contract = await query.GetAsync("cs2", ["no-such-item.field-tested", "ak-47-vulcan.field-tested", "AK-47 | Slate", "No Such Item"], CancellationToken.None);

        Assert.NotNull(contract);
        Assert.Empty(contract.Inputs);
        Assert.Empty(contract.Candidates);
        Assert.Equal(["AK-47 | Slate", "ak-47-vulcan.field-tested"], contract.UnusableReferences);
        Assert.Null(await query.GetAsync("no-such-game", ["ak-47-redline.field-tested"], CancellationToken.None));
    }

    [Fact]
    public async Task Ten_references_cost_at_most_three_statements_and_none_the_second_time()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();
        await provider.GetRequiredService<IGameListQuery>().GetAsync(CancellationToken.None);
        string[] references =
        [
            "p90-trigon.field-tested", "p90-trigon.minimal-wear", "p90-trigon.well-worn", "p90-trigon.battle-scarred",
            "famas-sergeant.factory-new", "famas-sergeant.minimal-wear", "famas-sergeant.field-tested",
            "glock-18-block-18.field-tested", "glock-18-block-18.minimal-wear", "Glock-18 | Block-18 (Factory New)",
        ];

        fixture.StatementCounter.Reset();
        var contract = await query.GetAsync("cs2", references, CancellationToken.None);
        Assert.Equal(10, contract!.Inputs.Count);
        Assert.InRange(fixture.StatementCounter.Count, 1, 3);

        fixture.StatementCounter.Reset();
        await query.GetAsync("cs2", [.. references.Reverse()], CancellationToken.None);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    [Fact]
    public async Task A_rarity_gives_its_skins_with_a_price_and_what_they_can_become()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();

        var contract = await query.GetByRarityAsync("cs2", "Restricted", isStatTrak: false, CancellationToken.None);

        Assert.Contains(contract!.Inputs, input => input.Reference == "famas-sergeant.field-tested");
        Assert.All(contract.Inputs, input =>
        {
            Assert.Equal(("Restricted", false, false), (input.RarityName, input.IsStatTrak, input.IsSouvenir));
            Assert.NotNull(input.ReferencePrice);
            Assert.True(input.Evidence!.MarketplaceCount > 0);
        });
        var redline = contract.Candidates.Single(candidate => candidate.ItemSlug == "ak-47-redline");
        Assert.All(redline.Variants, variant => Assert.False(variant.IsStatTrak));
        Assert.NotNull(redline.Variants.Single(variant => variant.Exterior == Exterior.FieldTested).Evidence);

        Assert.Empty((await query.GetByRarityAsync("cs2", "No Such Rarity", isStatTrak: false, CancellationToken.None))!.Inputs);
        Assert.Null(await query.GetByRarityAsync("no-such-game", "Restricted", isStatTrak: false, CancellationToken.None));
    }

    [Fact]
    public async Task More_than_ten_references_throw()
    {
        await using var provider = CreateProvider();
        var query = provider.GetRequiredService<ITradeUpContractQuery>();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => query.GetAsync("cs2", Enumerable.Range(1, 11).Select(number => $"item-{number}.field-tested").ToList(), CancellationToken.None));
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddTradeUpContractQuery(fixture.SampleConfiguration));
}
