using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>What a price on the Roblox pages belongs to; the values are those of the price file.</summary>
public static class RobloxItemKinds
{
    /// <summary>An item of Roblox itself that players resell. Its price is the cheapest offer.</summary>
    public const string Limited = "limited";

    /// <summary>A game inside Roblox, without a price. What it sells has the address name of the game as its kind.</summary>
    public const string Game = "game";
}

/// <summary>What was paid for an item in one month: the middle sale, in Robux.</summary>
public sealed record RobloxSalesMonth(int Year, int Month, long Price);

/// <summary>The price on one day, in Robux.</summary>
public sealed record RobloxDay(DateOnly Date, long Price);

/// <summary>One item with its newest price; null while nobody offers it at a believable price.</summary>
public sealed record RobloxItem(long Id, string Kind, string Name, string Slug, long Icon, string? Picture, long? Price)
{
    public DateTime ReadAtUtc { get; init; }

    /// <summary>The heading under which its game's page shows it.</summary>
    public string? Group { get; init; }

    /// <summary>The money of the game its price is in, such as diamonds; null for Robux. Such a price is an average of what players paid.</summary>
    public string? Unit { get; init; }

    /// <summary>What a fruit costs in the money of the game.</summary>
    public long? Money { get; init; }

    public DateOnly? CreatedOn { get; init; }

    /// <summary>The sales Roblox itself published, oldest first. They end in early 2025.</summary>
    public IReadOnlyList<RobloxSalesMonth> Sales { get; init; } = [];

    /// <summary>Our own daily prices, oldest first.</summary>
    public IReadOnlyList<RobloxDay> Days { get; init; } = [];

    public string Path => Kind == RobloxItemKinds.Game ? $"{RobloxModel.PagePath}{Slug}/" : $"{RobloxModel.PagePath}limiteds/{Slug}/";

    /// <summary>The item with a price read now. An offer far above the last known sales counts as none.</summary>
    public RobloxItem WithPrice(long? offered, DateTime readAtUtc, int maximumMultipleOfLastSales)
    {
        var price = offered is > 0 && (Sales.Count == 0 || offered <= Sales[^1].Price * maximumMultipleOfLastSales) ? offered : null;
        var today = DateOnly.FromDateTime(readAtUtc);
        return this with
        {
            Price = price,
            ReadAtUtc = readAtUtc,
            Days = price is { } known ? [.. Days.Where(day => day.Date != today), new RobloxDay(today, known)] : Days,
        };
    }

    /// <summary>A long amount as players say it: 19.5M or 54.9B.</summary>
    public static string AsPlayersSay(long amount) => amount switch
    {
        >= 1_000_000_000 => (amount / 1_000_000_000m).ToString("#,##0.#", CultureInfo.InvariantCulture) + "B",
        >= 1_000_000 => (amount / 1_000_000m).ToString("0.#", CultureInfo.InvariantCulture) + "M",
        _ => Robux(amount),
    };

    public static string Robux(long amount) => amount.ToString("N0", CultureInfo.InvariantCulture);
}
