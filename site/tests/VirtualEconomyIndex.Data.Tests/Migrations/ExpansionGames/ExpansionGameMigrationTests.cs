using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Migrations.ExpansionGames;

/// <summary>The migrations that add one game each (<c>Exp031AddFinalFantasy14</c>, <c>Exp026AddEveOnline</c>, <c>Exp053AddAlbionOnline</c>), applied to an empty MySQL 8.4 container.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ExpansionGameMigrationTests(MySqlContainerFixture fixture)
{
    [Theory]
    [InlineData("ffxiv", "FFXIVGIL", 0)]
    [InlineData("eve", "EVEISK", 2)]
    [InlineData("albion", "ALBSILVER", 0)]
    public async Task TheGameExistsUnreleasedWithItsOwnCurrencyAndItemClass(string slug, string currencyCode, byte decimalPlaces)
    {
        await using var context = fixture.CreateContext();

        var game = await context.Set<Game>().AsNoTracking().SingleAsync(candidate => candidate.Slug == slug);
        var currency = await context.Set<Currency>().AsNoTracking().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);
        var itemClass = await context.Set<ItemClass>().AsNoTracking().SingleAsync(candidate => candidate.GameIdentifier == game.Identifier);

        Assert.False(game.IsReleased);
        Assert.Equal(EconomyType.InGameExchange, game.EconomyType);
        Assert.Equal(currency.Identifier, game.NativeCurrencyIdentifier);
        Assert.Equal((currencyCode, decimalPlaces), (currency.Code, currency.DecimalPlaces));
        Assert.Equal(CurrencyType.GameCurrency, currency.CurrencyType);
        Assert.False(currency.IsSelectable);
        Assert.Equal("Item", itemClass.ClassKey);
        Assert.False(context.Database.HasPendingModelChanges());
    }
}
