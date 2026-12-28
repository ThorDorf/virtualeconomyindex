using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Hosting;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>
/// The inventories and the prices of versions. Each version of the site brings a first set along; what was read since lies in files beside
/// the data protection keys, which stay across publishes.
/// </summary>
public sealed partial class FamousInventoryStore(
    IOptions<DataProtectionHostOptions> hostOptions,
    IHostEnvironment environment,
    TimeProvider timeProvider,
    ILogger<FamousInventoryStore> logger)
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Pages.FamousInventories.famous-inventories.json";
    private const string FolderName = "famous-inventories";
    private const string VersionPricesName = "version-prices";
    private const int KeptPriceDays = 8;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Lazy<FirstSet> first = new(ReadFirstSet);
    private readonly ConcurrentDictionary<string, StoredInventory?> inventories = new(StringComparer.Ordinal);
    private readonly Lock pricesGate = new();
    private SortedDictionary<DateOnly, Dictionary<string, decimal>>? versionPrices;

    private string Folder => Path.Combine(
        Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(Path.GetFullPath(hostOptions.Value.KeysDirectory, environment.ContentRootPath)))!,
        FolderName);

    /// <summary>The last read of a person, or null when there is none.</summary>
    public StoredInventory? Find(string slug) => inventories.GetOrAdd(slug, key =>
    {
        var brought = first.Value.Inventories.GetValueOrDefault(key);
        return Load<StoredInventory>(key) is { } read && (brought is null || read.ReadAtUtc > brought.ReadAtUtc) ? read : brought;
    });

    public void Save(string slug, StoredInventory inventory)
    {
        inventories[slug] = inventory;
        Write(slug, inventory);
    }

    /// <summary>The last known price of a version and the one of the day before; null where there is none.</summary>
    public (decimal? Now, decimal? DayBefore) GetVersionPrice(string priceKey)
    {
        lock (pricesGate)
        {
            var days = LoadPrices();
            var (lastDay, last) = days.Last();
            decimal? now = last.TryGetValue(priceKey, out var price) ? price
                : days.Values.Reverse().Select(day => day.TryGetValue(priceKey, out var older) ? older : (decimal?)null).FirstOrDefault(older => older is not null);
            return (now, days.TryGetValue(lastDay.AddDays(-1), out var before) && before.TryGetValue(priceKey, out var beforePrice) && last.ContainsKey(priceKey) ? beforePrice : null);
        }
    }

    /// <summary>Keeps today's prices of the versions that somebody has.</summary>
    public void SaveVersionPrices(IReadOnlyDictionary<string, decimal> prices)
    {
        ArgumentNullException.ThrowIfNull(prices);
        if (prices.Count == 0)
        {
            return;
        }

        lock (pricesGate)
        {
            var days = LoadPrices();
            days[DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime)] = new Dictionary<string, decimal>(prices, StringComparer.Ordinal);
            while (days.Count > KeptPriceDays)
            {
                days.Remove(days.Keys.First());
            }

            Write(VersionPricesName, days);
        }
    }

    private SortedDictionary<DateOnly, Dictionary<string, decimal>> LoadPrices()
    {
        if (versionPrices is null)
        {
            versionPrices = new SortedDictionary<DateOnly, Dictionary<string, decimal>> { [first.Value.VersionPricesDay] = first.Value.VersionPrices };
            foreach (var (day, prices) in Load<Dictionary<DateOnly, Dictionary<string, decimal>>>(VersionPricesName) ?? [])
            {
                versionPrices[day] = prices;
            }
        }

        return versionPrices;
    }

    private T? Load<T>(string name)
        where T : class
    {
        var path = Path.Combine(Folder, name + ".json");
        try
        {
            return File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json) : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            LogFileFailed(exception, name);
            return null;
        }
    }

    private void Write<T>(string name, T value)
    {
        try
        {
            Directory.CreateDirectory(Folder);

            // Written whole under another name first, so that a stopped process never leaves half a file.
            var path = Path.Combine(Folder, name + ".json");
            var draft = path + ".draft";
            File.WriteAllText(draft, JsonSerializer.Serialize(value, Json));
            File.Move(draft, path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogFileFailed(exception, name);
        }
    }

    private static FirstSet ReadFirstSet()
    {
        using var stream = typeof(FamousInventoryStore).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded file {ResourceName} is missing.");
        return JsonSerializer.Deserialize<FirstSet>(stream, Json) ?? throw new InvalidOperationException($"{ResourceName} is empty.");
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The file {Name} of the famous inventories could not be read or written.")]
    private partial void LogFileFailed(Exception exception, string name);

    private sealed record FirstSet(DateOnly VersionPricesDay, Dictionary<string, decimal> VersionPrices, Dictionary<string, StoredInventory> Inventories);
}
