using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>
/// The items of the Roblox pages with their prices. The site ships with those collected up to its publication; what
/// <see cref="RobloxPriceJob"/> reads later is kept in a file and takes their place. Which items exist is decided by the shipped file.
/// </summary>
public sealed class RobloxPriceStore(IOptions<RobloxOptions> options, IWebHostEnvironment environment)
{
    private const string ShippedPrices = "VirtualEconomyIndex.Web.Pages.Roblox.roblox-prices.json";

    private readonly Lock gate = new();
    private IReadOnlyList<RobloxItem>? items;

    private string FilePath => Path.Combine(environment.ContentRootPath, options.Value.PriceFile);

    public IReadOnlyList<RobloxItem> Items
    {
        get
        {
            lock (gate)
            {
                return items ??= Load();
            }
        }
    }

    /// <summary>Puts changed items in the place of those with the same kind and number.</summary>
    public void Save(IReadOnlyCollection<RobloxItem> changed)
    {
        lock (gate)
        {
            var byKey = changed.ToDictionary(KeyOf);
            IReadOnlyList<RobloxItem> next = [.. (items ??= Load()).Select(item => byKey.GetValueOrDefault(KeyOf(item), item))];

            // Written beside its place and then moved, so a stopped process never leaves half a file.
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            var temporaryPath = FilePath + ".new";
            File.WriteAllBytes(temporaryPath, JsonSerializer.SerializeToUtf8Bytes(next.ToDictionary(KeyOf, item => new KeptPrice(item.Price, item.ReadAtUtc, item.Picture, item.Days))));
            File.Move(temporaryPath, FilePath, overwrite: true);
            items = next;
        }
    }

    private static string KeyOf(RobloxItem item) => string.Create(CultureInfo.InvariantCulture, $"{item.Kind}/{item.Id}");

    private IReadOnlyList<RobloxItem> Load()
    {
        using var stream = typeof(RobloxPriceStore).Assembly.GetManifestResourceStream(ShippedPrices)
            ?? throw new InvalidOperationException($"The embedded file {ShippedPrices} is missing.");
        var shipped = JsonSerializer.Deserialize<ShippedFile>(stream)!;
        var kept = new Dictionary<string, KeptPrice>(StringComparer.Ordinal);
        if (File.Exists(FilePath))
        {
            using var file = File.OpenRead(FilePath);
            kept = JsonSerializer.Deserialize<Dictionary<string, KeptPrice>>(file) ?? kept;
        }

        return [.. shipped.Items.Select(entry =>
        {
            var item = new RobloxItem(entry.Id, entry.Kind, entry.Name, entry.Slug, entry.Icon, entry.Picture, entry.Price)
            {
                ReadAtUtc = shipped.ReadAtUtc,
                Group = entry.Group,
                Unit = entry.Unit,
                Money = entry.Money,
                CreatedOn = entry.CreatedOn,
                Sales = [.. (entry.Sales ?? []).Select(ToMonth)],
                Days = entry.Price is { } price ? [new RobloxDay(DateOnly.FromDateTime(shipped.ReadAtUtc), price)] : [],
            };
            return kept.TryGetValue(KeyOf(item), out var newer) && newer.ReadAtUtc > item.ReadAtUtc
                ? item with { Price = newer.Price, ReadAtUtc = newer.ReadAtUtc, Picture = newer.Picture ?? item.Picture, Days = newer.Days }
                : item;
        })];
    }

    private static RobloxSalesMonth ToMonth(JsonElement[] month)
    {
        var date = DateOnly.ParseExact(month[0].GetString()! + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture);
        return new RobloxSalesMonth(date.Year, date.Month, month[1].GetInt64());
    }

    private sealed record ShippedFile(DateTime ReadAtUtc, IReadOnlyList<ShippedItem> Items);

    private sealed record ShippedItem(
        long Id, string Kind, string Name, string Slug, long Icon, string? Picture, long? Price, string? Group, string? Unit, long? Money, DateOnly? CreatedOn, IReadOnlyList<JsonElement[]>? Sales);

    private sealed record KeptPrice(long? Price, DateTime ReadAtUtc, string? Picture, IReadOnlyList<RobloxDay> Days);
}
