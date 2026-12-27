using System.Text.Json;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>What a card sold for on one day in United States dollars, and how many were sold.</summary>
public sealed record SteamTradingCardDay(DateOnly Date, decimal Price, int SoldCount);

/// <summary>The days of one card, oldest first.</summary>
public sealed record SteamTradingCardPrices(DateTime ReadAtUtc, IReadOnlyList<SteamTradingCardDay> Days);

/// <summary>
/// The daily prices of the cards by market name. The site ships with those collected up to its publication, so that the pages are
/// full at once; what <see cref="SteamTradingCardPriceJob"/> reads later is kept in a file and takes their place.
/// </summary>
public sealed class SteamTradingCardPriceStore(IOptions<SteamTradingCardOptions> options, IWebHostEnvironment environment)
{
    private const string ShippedPrices = "VirtualEconomyIndex.Web.Pages.SteamTradingCards.steam-trading-card-prices.json";

    private readonly Lock gate = new();
    private Dictionary<string, SteamTradingCardPrices>? prices;

    private string FilePath => Path.Combine(environment.ContentRootPath, options.Value.PriceFile);

    public SteamTradingCardPrices? Find(string marketName)
    {
        lock (gate)
        {
            return Load().GetValueOrDefault(marketName);
        }
    }

    public void Save(string marketName, SteamTradingCardPrices cardPrices)
    {
        lock (gate)
        {
            var changed = new Dictionary<string, SteamTradingCardPrices>(Load(), StringComparer.Ordinal) { [marketName] = cardPrices };

            // Written beside its place and then moved, so a stopped process never leaves half a file.
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temporaryPath = FilePath + ".new";
            File.WriteAllBytes(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(changed));
            File.Move(temporaryPath, FilePath, overwrite: true);
            prices = changed;
        }
    }

    private Dictionary<string, SteamTradingCardPrices> Load()
    {
        if (prices is not null)
        {
            return prices;
        }

        using var stream = typeof(SteamTradingCardPriceStore).Assembly.GetManifestResourceStream(ShippedPrices)
            ?? throw new InvalidOperationException($"The embedded file {ShippedPrices} is missing.");
        var loaded = new Dictionary<string, SteamTradingCardPrices>(Read(stream), StringComparer.Ordinal);
        if (File.Exists(FilePath))
        {
            using var file = File.OpenRead(FilePath);
            foreach (var (marketName, kept) in Read(file))
            {
                if (!loaded.TryGetValue(marketName, out var shipped) || shipped.ReadAtUtc < kept.ReadAtUtc)
                {
                    loaded[marketName] = kept;
                }
            }
        }

        return prices = loaded;
    }

    private static Dictionary<string, SteamTradingCardPrices> Read(Stream stream) =>
        JsonSerializer.Deserialize<Dictionary<string, SteamTradingCardPrices>>(stream) ?? [];
}
