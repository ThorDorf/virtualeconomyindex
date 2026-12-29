using System.Globalization;
using System.Text.Json;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>Reads prices and pictures from the public addresses of Roblox. No sign-in, and nothing about players.</summary>
public sealed class RobloxClient(IHttpClientFactory clients)
{
    public const string HttpClientName = "Roblox";

    private const int MaximumPages = 20;

    /// <summary>The cheapest offer for a limited item in Robux; null when nobody offers it.</summary>
    public async Task<long?> GetCheapestOfferAsync(long itemIdentifier, CancellationToken cancellationToken)
    {
        using var answer = await ReadAsync($"https://economy.roblox.com/v2/assets/{Text(itemIdentifier)}/details", cancellationToken);
        return answer.RootElement.TryGetProperty("CollectiblesItemDetails", out var details) && details.ValueKind == JsonValueKind.Object
            ? AmountOf(details, "CollectibleLowestResalePrice")
            : null;
    }

    /// <summary>The Robux price of everything a game sells now, by product number: its game passes and its products.</summary>
    public async Task<IReadOnlyDictionary<long, long>> GetGamePricesAsync(long universeIdentifier, CancellationToken cancellationToken)
    {
        var prices = new Dictionary<long, long>();
        using (var passes = await ReadAsync($"https://apis.roblox.com/game-passes/v1/universes/{Text(universeIdentifier)}/game-passes?passView=Full&pageSize=100", cancellationToken))
        {
            foreach (var pass in passes.RootElement.GetProperty("gamePasses").EnumerateArray())
            {
                if (pass.GetProperty("isForSale").GetBoolean() && AmountOf(pass, "price") is { } price)
                {
                    prices[pass.GetProperty("productId").GetInt64()] = price;
                }
            }
        }

        string? cursor = null;
        for (var page = 0; page < MaximumPages; page++)
        {
            var address = $"https://apis.roblox.com/developer-products/v2/universes/{Text(universeIdentifier)}/developerproducts?limit=100"
                + (cursor is null ? null : "&cursor=" + Uri.EscapeDataString(cursor));
            using var products = await ReadAsync(address, cancellationToken);
            foreach (var product in products.RootElement.GetProperty("developerProducts").EnumerateArray())
            {
                if (product.GetProperty("IsForSale").GetBoolean() && AmountOf(product, "PriceInRobux") is { } price)
                {
                    prices[product.GetProperty("ProductId").GetInt64()] = price;
                }
            }

            cursor = products.RootElement.TryGetProperty("nextPageCursor", out var next) ? next.GetString() : null;
            if (string.IsNullOrEmpty(cursor))
            {
                break;
            }
        }

        return prices;
    }

    /// <summary>
    /// The recent average price of every normal pet in Pet Simulator 99 by its name, in diamonds. BIG Games allows us to show
    /// these with its name, read a few times a day at most.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, long>> GetPetAveragesAsync(CancellationToken cancellationToken)
    {
        using var answer = await ReadAsync("https://ps99.biggamesapi.io/api/rap", cancellationToken);
        var averages = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var entry in answer.RootElement.GetProperty("data").EnumerateArray())
        {
            // A golden, rainbow or shiny pet has more in its description than its name.
            var description = entry.GetProperty("configData");
            if (entry.GetProperty("category").GetString() == "Pet" && description.EnumerateObject().Count() == 1 && AmountOf(entry, "value") is { } average)
            {
                averages[description.GetProperty("id").GetString()!] = average;
            }
        }

        return averages;
    }

    /// <summary>The addresses of up to 100 pictures by their number.</summary>
    public Task<IReadOnlyDictionary<long, string>> GetPicturesAsync(IEnumerable<long> icons, CancellationToken cancellationToken) =>
        ReadPicturesAsync($"assets?assetIds={string.Join(',', icons.Select(Text))}", cancellationToken);

    /// <summary>The addresses of the pictures of up to 100 games by their number.</summary>
    public Task<IReadOnlyDictionary<long, string>> GetGamePicturesAsync(IEnumerable<long> universeIdentifiers, CancellationToken cancellationToken) =>
        ReadPicturesAsync($"games/icons?returnPolicy=PlaceHolder&universeIds={string.Join(',', universeIdentifiers.Select(Text))}", cancellationToken);

    private async Task<IReadOnlyDictionary<long, string>> ReadPicturesAsync(string request, CancellationToken cancellationToken)
    {
        using var answer = await ReadAsync($"https://thumbnails.roblox.com/v1/{request}&size=420x420&format=Webp", cancellationToken);
        return answer.RootElement.GetProperty("data").EnumerateArray()
            .Where(picture => picture.GetProperty("state").GetString() == "Completed")
            .ToDictionary(picture => picture.GetProperty("targetId").GetInt64(), picture => picture.GetProperty("imageUrl").GetString()!);
    }

    private static string Text(long number) => number.ToString(CultureInfo.InvariantCulture);

    private static long? AmountOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.GetInt64() is > 0 and var amount ? amount : null;

    private async Task<JsonDocument> ReadAsync(string address, CancellationToken cancellationToken)
    {
        using var client = clients.CreateClient(HttpClientName);
        await using var stream = await client.GetStreamAsync(new Uri(address), cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }
}
