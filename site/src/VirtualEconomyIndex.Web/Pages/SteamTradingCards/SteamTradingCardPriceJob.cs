using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Ingestion.History.SteamListingHistory;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>
/// Reads the public market page of each card that can still be sold, the one read longest ago first. It shares the client, the rate
/// limit and the kill switch of the imported Steam history (<c>Connectors:SteamListingHistory</c>).
/// </summary>
public sealed class SteamTradingCardPriceJob(
    SteamListingHistoryClient client,
    SteamTradingCardPriceStore store,
    IExchangeRatesQuery exchangeRates,
    IOptions<SteamTradingCardOptions> options,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    TimeProvider timeProvider) : IBackgroundJob
{
    private const string UnitedStatesDollar = "USD";
    private const int PriceDecimalPlaces = 4;

    public string Name => nameof(SteamTradingCardPriceJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!connectorOptions.Get(SteamListingHistoryClient.StaticConnectorName).Enabled)
        {
            return JobStepResult.Completed(0, 0, "The connector is switched off.");
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var due = options.Value.Sales
            .Where(sale => sale.CardsExpireOn >= DateOnly.FromDateTime(nowUtc))
            .SelectMany(sale => sale.Cards.Select(sale.MarketNameOf))
            .Select(name => (Name: name, ReadAtUtc: store.Find(name)?.ReadAtUtc ?? DateTime.MinValue))
            .Where(card => card.ReadAtUtc < nowUtc.AddMinutes(-options.Value.RefreshMinutes))
            .OrderBy(card => card.ReadAtUtc)
            .Select(card => card.Name)
            .ToList();

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(context.DeadlineUtc > nowUtc ? context.DeadlineUtc - nowUtc : TimeSpan.Zero);
        int read = 0, failed = 0;
        foreach (var name in due)
        {
            try
            {
                var days = await client.GetDailySeriesAsync(options.Value.SourceGameKey, name, deadline.Token);
                if (await ToDollarsAsync(days, cancellationToken) is not { Count: > 0 } converted)
                {
                    failed++;
                    continue;
                }

                store.Save(name, new SteamTradingCardPrices(timeProvider.GetUtcNow().UtcDateTime, converted));
                read++;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (ConnectorPausedException)
            {
                failed++;
                break;
            }
            catch (Exception exception) when (exception is HttpRequestException or InvalidDataException or JsonException)
            {
                failed++;
            }
        }

        return JobStepResult.Completed(read, failed, string.Create(CultureInfo.InvariantCulture, $"{read} cards read, {failed} not, {due.Count - read - failed} left."));
    }

    /// <summary>
    /// Steam answers in the currency of the country the request comes from. The rate of today is used for every day: the cards of a
    /// sale live for seven weeks. Null without a rate.
    /// </summary>
    private async Task<IReadOnlyList<SteamTradingCardDay>?> ToDollarsAsync(IReadOnlyList<SourceDailyPoint> days, CancellationToken cancellationToken)
    {
        if (days.Count == 0)
        {
            return [];
        }

        var unitsPerDollar = 1m;
        if (days[0].CurrencyCode != UnitedStatesDollar)
        {
            var rates = await exchangeRates.GetAsync(cancellationToken);
            if (rates.Rates.FirstOrDefault(rate => rate.CurrencyCode == days[0].CurrencyCode) is not { UnitsPerUnitedStatesDollar: > 0m } rate)
            {
                return null;
            }

            unitsPerDollar = rate.UnitsPerUnitedStatesDollar;
        }

        return [.. days.Select(day => new SteamTradingCardDay(day.Date, Math.Round(day.Price / unitsPerDollar, PriceDecimalPlaces), day.Volume ?? 0))];
    }
}
