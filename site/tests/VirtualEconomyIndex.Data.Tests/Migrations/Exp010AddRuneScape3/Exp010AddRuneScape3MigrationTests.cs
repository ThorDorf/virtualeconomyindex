using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Exp010AddRuneScape3;

/// <summary>The migration <c>Exp010AddRuneScape3</c> applied to an empty MySQL 8.4 container.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Exp010AddRuneScape3MigrationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task TheGameExistsUnreleasedWithItsOwnCurrencyAndItemClass()
    {
        await using var context = fixture.CreateContext();

        var game = await context.Set<Game>().AsNoTracking().SingleAsync(candidate => candidate.Slug == "rs3");
        var currency = await context.Set<Currency>().AsNoTracking().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);
        var itemClass = await context.Set<ItemClass>().AsNoTracking().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);

        Assert.False(game.IsReleased);
        Assert.Equal(EconomyType.InGameExchange, game.EconomyType);
        Assert.Equal(currency.Identifier, game.NativeCurrencyIdentifier);
        Assert.Equal("RSCOINS", currency.Code);
        Assert.Equal(CurrencyType.GameCurrency, currency.CurrencyType);
        Assert.False(currency.IsSelectable);
        Assert.Equal("Item", itemClass.ClassKey);

        var cohort = await context.Set<ReleaseCohort>().AsNoTracking().Select(candidate => new { candidate.CohortNumber, candidate.Status }).SingleAsync(candidate => candidate.CohortNumber == 92);
        Assert.Equal(ReleaseCohortStatus.Open, cohort.Status);
    }
}
