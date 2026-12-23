using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DailyClosesTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task EveryCloseOfThePeriodArrivesOldestFirstAndUnchanged()
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT variant_identifier, price_date, close_price FROM reference_price_daily WHERE close_price IS NOT NULL ORDER BY variant_identifier, price_date",
            connection);
        var expected = new List<(int Variant, DateOnly Date, decimal Price)>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                expected.Add((reader.GetInt32(0), reader.GetDateOnly(1), reader.GetDecimal(2)));
            }
        }

        var firstDate = expected.Min(close => close.Date).AddDays(1);
        var lastDate = expected.Max(close => close.Date).AddDays(-1);
        var variants = expected.Select(close => close.Variant).Distinct().Take(20).ToList();
        expected = [.. expected.Where(close => variants.Contains(close.Variant) && close.Date >= firstDate && close.Date <= lastDate)];
        Assert.NotEmpty(expected);

        await using var provider = fixture.CreateServiceProvider(_ => { });
        var closes = await DailyCloses.ReadAsync(
            provider.GetRequiredService<VirtualEconomyIndexDbContext>(), [.. variants, variants[0], int.MaxValue], firstDate, lastDate, CancellationToken.None);

        Assert.Equal(
            expected.Select(close => string.Create(CultureInfo.InvariantCulture, $"{close.Variant} {close.Date:O} {close.Price:0.0000}")),
            closes.OrderBy(variant => variant.Key)
                .SelectMany(variant => variant, (variant, close) => string.Create(CultureInfo.InvariantCulture, $"{variant.Key} {close.Date:O} {close.Value:0.0000}")));
    }

    [Fact]
    public async Task NoVariantsNeedNoStatement()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });

        Assert.Empty(await DailyCloses.ReadAsync(
            provider.GetRequiredService<VirtualEconomyIndexDbContext>(), [], new DateOnly(2027, 1, 1), new DateOnly(2027, 1, 2), CancellationToken.None));
    }
}
