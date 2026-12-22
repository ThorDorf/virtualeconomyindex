using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.Exp010AddOldSchoolRuneScape;

/// <summary>The migration <c>Exp010AddOldSchoolRuneScape</c> applied to an empty MySQL 8.4 container.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class Exp010AddOldSchoolRuneScapeMigrationTests(MySqlContainerFixture fixture)
{
    [Fact]
    public async Task TheGameExistsUnreleasedWithItsOwnCurrencyAndItemClass()
    {
        await using var context = fixture.CreateContext();

        var game = await context.Set<Game>().AsNoTracking().SingleAsync(candidate => candidate.Slug == "osrs");
        var currency = await context.Set<Currency>().AsNoTracking().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);
        var itemClass = await context.Set<ItemClass>().AsNoTracking().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);

        Assert.False(game.IsReleased);
        Assert.Equal(EconomyType.InGameExchange, game.EconomyType);
        Assert.Equal(currency.Identifier, game.NativeCurrencyIdentifier);
        Assert.Equal("OSRSCOINS", currency.Code);
        Assert.Equal(CurrencyType.GameCurrency, currency.CurrencyType);
        Assert.False(currency.IsSelectable);
        Assert.Equal("Item", itemClass.ClassKey);
    }

    [Fact]
    public async Task TheModelHasNoPendingChanges()
    {
        await using var context = fixture.CreateContext();

        Assert.False(context.Database.HasPendingModelChanges());
    }
}
