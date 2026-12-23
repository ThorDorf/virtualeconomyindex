using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Queries.Pricing.ExchangeRatesQuery;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ExchangeRatesQueryTests
{
    private static readonly string[] ExpectedCodesInOrder = ["USD", "EUR", "GBP", "DKK", "PLN", "BRL", "TRY"];

    private readonly DatabaseFixture fixture;

    public ExchangeRatesQueryTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    [Fact]
    public async Task ReturnsEverySelectableCurrencyInSortOrder()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IExchangeRatesQuery>();

        var result = await query.GetAsync(CancellationToken.None);

        Assert.Equal(ExpectedCodesInOrder, result.Rates.Select(rate => rate.CurrencyCode));
        Assert.All(result.Rates, rate => Assert.True(rate.DecimalPlaces is 0 or 2));
    }

    [Fact]
    public async Task UnitedStatesDollarIsExactlyOneOnTodaysDate()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IExchangeRatesQuery>();

        var result = await query.GetAsync(CancellationToken.None);

        var dollar = Assert.Single(result.Rates, rate => rate.CurrencyCode == CurrencyCode.UnitedStatesDollar.Value);
        Assert.Equal(1m, dollar.UnitsPerUnitedStatesDollar);
        Assert.Equal(new DateOnly(2027, 1, 1), dollar.RateDate);
        Assert.Equal("$", dollar.Symbol);
    }

    [Fact]
    public async Task EuroRateIsPlausibleAndHasTheNewestSeededDate()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IExchangeRatesQuery>();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        var result = await query.GetAsync(CancellationToken.None);

        var euro = Assert.Single(result.Rates, rate => rate.CurrencyCode == CurrencyCode.Euro.Value);
        Assert.InRange(euro.UnitsPerUnitedStatesDollar, 0.8m, 1.0m);
        Assert.Equal("EuropeanCentralBank", euro.SourceName);

        // The driver returns a DATE column as DateTime, so the newest date is read as a scalar and converted here.
        var newestSeededDate = DateOnly.FromDateTime(await context.Database
            .SqlQueryRaw<DateTime>("SELECT MAX(rate_date) AS Value FROM exchange_rates WHERE currency_identifier = 2")
            .SingleAsync());
        Assert.Equal(newestSeededDate, euro.RateDate);
    }

    [Fact]
    public async Task UsesAtMostTwoStatements()
    {
        // A new provider has an empty cache, so the query really runs.
        await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IExchangeRatesQuery>();

        fixture.StatementCounter.Reset();
        await query.GetAsync(CancellationToken.None);

        Assert.True(fixture.StatementCounter.Count <= 2, $"The query used {fixture.StatementCounter.Count} statements.");
    }

    [Fact]
    public async Task NewestRateLookupUsesThePrimaryKey()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

        await ExplainAssert.CanUseIndexAsync(
            context,
            "SELECT * FROM exchange_rates WHERE currency_identifier = 2 ORDER BY rate_date DESC LIMIT 1",
            "exchange_rates",
            "PRIMARY");
    }

    [Fact]
    public async Task NewestOfEachCurrencyReturnsOneRowPerCurrencyWithoutComparingTheRowsWithEachOther()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddExchangeRatesQuery(fixture.SampleConfiguration));
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var newest = context.Set<ExchangeRate>().AsNoTracking().NewestOfEachCurrency();

        var newestCurrencies = await newest.Select(rate => rate.CurrencyIdentifier).ToListAsync();
        var currencies = await context.Set<ExchangeRate>().AsNoTracking().Select(rate => rate.CurrencyIdentifier).Distinct().ToListAsync();
        Assert.Equal(currencies.Order(), newestCurrencies.Order());

        // On the real table, with every day since 1999, a dependent subquery took minutes and stopped the price jobs.
        await ExplainAssert.HasNoDependentSubqueryAsync(context, newest.ToQueryString());
    }
}
