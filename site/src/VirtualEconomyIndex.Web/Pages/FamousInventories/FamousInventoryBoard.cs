using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

namespace VirtualEconomyIndex.Web.Pages.FamousInventories;

/// <summary>All inventories at the prices of now, the most valuable first. Counted together and kept for a while.</summary>
public sealed class FamousInventoryBoard(
    FamousInventoryStore store,
    IOptions<FamousInventoriesOptions> options,
    IServiceScopeFactory scopes,
    TimeProvider timeProvider) : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private IReadOnlyList<FamousInventory> counted = [];
    private DateTimeOffset countAgainAt = DateTimeOffset.MinValue;

    public async Task<IReadOnlyList<FamousInventory>> GetAsync(CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            var now = timeProvider.GetUtcNow();
            if (now >= countAgainAt)
            {
                counted = await CountAsync(cancellationToken);
                countAgainAt = now.AddMinutes(options.Value.CacheMinutes);
            }

            return counted;
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();

    private async Task<IReadOnlyList<FamousInventory>> CountAsync(CancellationToken cancellationToken)
    {
        var read = options.Value.People
            .Select(person => (Person: person, Inventory: store.Find(person.Slug)!))
            .Where(entry => entry.Inventory is { IsHidden: false, Items.Count: > 0 })
            .ToList();
        await using var scope = scopes.CreateAsyncScope();
        var prices = await scope.ServiceProvider.GetRequiredService<IInventoryPricesQuery>().GetAsync(
            options.Value.GameSlug,
            [.. read.SelectMany(entry => entry.Inventory.Items.Keys).Distinct(StringComparer.Ordinal)],
            cancellationToken);
        return [.. read
            .Select(entry => (entry.Person, entry.Inventory.ReadAtUtc, Items: ItemsOf(entry.Inventory, prices).ToList()))
            .Where(entry => entry.Items.Count > 0)
            .Select(entry => FamousInventory.Create(entry.Person, entry.ReadAtUtc, entry.Items, options.Value))
            .OrderByDescending(inventory => inventory.Value)];
    }

    private bool IsSkin(string? categoryPath) => categoryPath is not null && options.Value.SkinCategories.Contains(categoryPath.Split('/')[0]);

    private IEnumerable<FamousItem> ItemsOf(StoredInventory inventory, IReadOnlyDictionary<string, InventoryPriceReadModel> prices)
    {
        var versionPieces = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var version in inventory.Versions)
        {
            if (prices.TryGetValue(version.Name, out var item) && store.GetVersionPrice(version.PriceKey) is ({ } price, var dayBefore))
            {
                versionPieces[version.Name] = versionPieces.GetValueOrDefault(version.Name) + version.Quantity;
                var name = HigherOrLowerItemName.Of(item.ItemName, item.VariantLabel, item.CategoryPath);
                yield return new FamousItem(
                    item.VariantIdentifier,
                    $"{name.Title} {version.Version}",
                    name.Kind,
                    version.Icon,
                    item.PagePath,
                    version.Quantity,
                    price,
                    dayBefore is > 0m ? (price - dayBefore.Value) / dayBefore.Value * 100m : null,
                    IsSkin: true,
                    IsVersion: true);
            }
        }

        foreach (var (marketName, quantity) in inventory.Items)
        {
            var left = quantity - versionPieces.GetValueOrDefault(marketName);
            if (left > 0 && prices.TryGetValue(marketName, out var item))
            {
                var name = HigherOrLowerItemName.Of(item.ItemName, item.VariantLabel, item.CategoryPath);
                yield return new FamousItem(
                    item.VariantIdentifier, name.Title, name.Kind, item.ImageSourceUrl, item.PagePath, left, item.Price, item.ChangePercent24Hours, IsSkin(item.CategoryPath), IsVersion: false);
            }
        }
    }
}
