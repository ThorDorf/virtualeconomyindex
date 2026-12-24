namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>One day of a sale: what all its cards cost together, and how many cards were sold.</summary>
public sealed record SteamSaleDay(DateOnly Date, decimal SetPrice, long SoldCount);

/// <summary>What the cards of one sale cost together, day by day, from the first day on which every card has a price.</summary>
public sealed record SteamSaleSeries(SteamSaleOptions Sale, IReadOnlyList<SteamSaleDay> Days)
{
    public SteamSaleDay First => Days[0];

    /// <summary>The newest day; of a sale whose cards have expired the last one they were sold.</summary>
    public SteamSaleDay Last => Days[^1];

    /// <summary>The most expensive day while the sale ran; the earlier one of two equal days.</summary>
    public SteamSaleDay Best => Days.Where(day => day.Date <= Sale.EndsOn).MaxBy(day => day.SetPrice) ?? First;

    /// <summary>The day the sale ended; null while it runs.</summary>
    public SteamSaleDay? EndOfSale => Last.Date < Sale.EndsOn ? null : Days.Last(day => day.Date <= Sale.EndsOn);

    public int DayNumberOf(SteamSaleDay day)
    {
        ArgumentNullException.ThrowIfNull(day);
        return day.Date.DayNumber - Sale.StartsOn.DayNumber + 1;
    }

    /// <summary>A card without a sale on a day keeps the price of the day before. Null while a card has no price at all.</summary>
    public static SteamSaleSeries? Create(SteamSaleOptions sale, Func<string, SteamTradingCardPrices?> find)
    {
        ArgumentNullException.ThrowIfNull(sale);
        ArgumentNullException.ThrowIfNull(find);

        var cards = sale.Cards
            .Select(card => (find(sale.MarketNameOf(card))?.Days ?? []).Where(day => day.Date >= sale.StartsOn).ToDictionary(day => day.Date))
            .ToList();
        var latest = new decimal?[cards.Count];
        var days = new List<SteamSaleDay>();
        foreach (var date in cards.SelectMany(card => card.Keys).Distinct().Order())
        {
            var soldCount = 0L;
            for (var index = 0; index < cards.Count; index++)
            {
                if (cards[index].TryGetValue(date, out var day))
                {
                    latest[index] = day.Price;
                    soldCount += day.SoldCount;
                }
            }

            if (latest.All(price => price is not null))
            {
                days.Add(new SteamSaleDay(date, latest.Sum()!.Value, soldCount));
            }
        }

        return days.Count == 0 ? null : new SteamSaleSeries(sale, days);
    }
}
