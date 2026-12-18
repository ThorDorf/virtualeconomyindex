using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.ExchangeRatesQuery;

/// <summary>
/// Tests that change rows. Each test reloads the sample data in its <c>finally</c> block, so the other tests of the
/// collection see the sample data again.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ExchangeRatesQueryRowChangeTests
{
    private readonly DatabaseFixture fixture;

    public ExchangeRatesQueryRowChangeTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task NotSelectableCurrencyIsAbsent()
    {
        try
        {
            await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Database.ExecuteSqlRawAsync("UPDATE currencies SET is_selectable = 0 WHERE code = 'PLN'");

            var result = await scope.ServiceProvider.GetRequiredService<IExchangeRatesQuery>().GetAsync(CancellationToken.None);

            Assert.DoesNotContain(result.Rates, rate => rate.CurrencyCode == "PLN");
            Assert.Equal(6, result.Rates.Count);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task SelectableCurrencyWithoutAnyRateIsLeftOut()
    {
        try
        {
            await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Database.ExecuteSqlRawAsync(
                "DELETE FROM exchange_rates WHERE currency_identifier = (SELECT identifier FROM currencies WHERE code = 'DKK')");

            var result = await scope.ServiceProvider.GetRequiredService<IExchangeRatesQuery>().GetAsync(CancellationToken.None);

            Assert.DoesNotContain(result.Rates, rate => rate.CurrencyCode == "DKK");
            Assert.Equal(6, result.Rates.Count);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }

    [Fact]
    public async Task UnitedStatesDollarIsPresentEvenWhenNotSelectable()
    {
        try
        {
            await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
            await using var scope = provider.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
            await context.Database.ExecuteSqlRawAsync("UPDATE currencies SET is_selectable = 0 WHERE code = 'USD'");

            var result = await scope.ServiceProvider.GetRequiredService<IExchangeRatesQuery>().GetAsync(CancellationToken.None);

            var dollar = Assert.Single(result.Rates, rate => rate.CurrencyCode == CurrencyCode.UnitedStatesDollar.Value);
            Assert.Equal(1m, dollar.UnitsPerUnitedStatesDollar);
            Assert.Equal(new DateOnly(2027, 1, 1), dollar.RateDate);
        }
        finally
        {
            await fixture.ResetAsync();
        }
    }
}
