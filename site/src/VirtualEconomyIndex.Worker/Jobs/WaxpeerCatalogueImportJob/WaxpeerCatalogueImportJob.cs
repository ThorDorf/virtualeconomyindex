using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Ingestion.Connectors.Waxpeer;
using VirtualEconomyIndex.Ingestion.Shared;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.WaxpeerCatalogueImportJob;

/// <summary>
/// Creates and updates the catalogues of the games in <c>Connectors:Waxpeer:Games</c> (Rust, Dota 2 and Team Fortress 2) from
/// Waxpeer's price list, one game after the other (EXP-004; the pattern of <see cref="CatalogueImportJob.CatalogueImportJob"/>):
/// the categories, then one item with one <c>standard</c> variant per market hash name, by which prices are matched. Never
/// deletes a row, never changes a slug. A game that is switched off or has no <c>games</c> row is passed over.
/// </summary>
public sealed partial class WaxpeerCatalogueImportJob(
    VirtualEconomyIndexDbContext database,
    IWaxpeerItemClient itemClient,
    ISlugAllocator slugAllocator,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptionsMonitor<ConnectorOptions> connectorOptions,
    IOptions<WaxpeerCatalogueImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<WaxpeerCatalogueImportJob> logger) : IBackgroundJob
{
    private const string ItemEntityType = "Item";
    private const string CategoryEntityType = "ItemCategory";
    private const string VariantEntityType = "ItemVariant";
    private const string StandardVariantName = "Standard";

    /// <summary>Starts the placeholder of a new row's slug; a generated slug never contains it (data model section 4, rule 4).</summary>
    private const string PlaceholderSlugPrefix = "~";

    /// <summary>Length of <c>items.source_key</c>.</summary>
    private const int MaximumSourceKeyLength = 100;

    /// <summary>Length of <c>items.name</c>.</summary>
    private const int MaximumNameLength = 200;

    /// <summary>The path before the key in every Steam item picture address, on every Steam host.</summary>
    private const string SteamPicturePath = "/economy/image/";

    /// <summary>
    /// The categories of each game and how an item gets one. Waxpeer's type text for Dota 2 and Team Fortress 2 is not
    /// documented, so the item name, which often ends in the kind as well, is read when the type names no category.
    /// </summary>
    private static readonly Dictionary<string, GameCategories> CategoriesByGame = new(StringComparer.Ordinal)
    {
        ["rust"] = new(RustItemCategories.CategoryNames, item => RustItemCategories.GetCategoryName(item.MarketHashName, item.Type, item.Group)),
        ["dota2"] = new(Dota2ItemCategories.CategoryNames, item => Dota2ItemCategories.GetCategoryName(item.Type)),
        ["tf2"] = new(TeamFortress2ItemCategories.CategoryNames, item => TeamFortress2ItemCategories.GetCategoryName(item.MarketHashName, item.Type)),
    };

    public string Name => nameof(WaxpeerCatalogueImportJob);

    /// <summary>One step writes one game, or part of it. The saved state is <c>{game slug}:{next batch}</c>.</summary>
    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var connector = connectorOptions.Get(WaxpeerConnector.StaticConnectorName);
        var gameSlugs = connector.Enabled
            ? connector.Games.Where(game => game.Value.Enabled).Select(game => game.Key).Order(StringComparer.Ordinal).ToList()
            : [];
        if (gameSlugs.Count == 0)
        {
            return JobStepResult.Completed(0, 0, "No game is switched on.");
        }

        var position = context.SavedState?.Split(':');
        var gameIndex = position is null ? 0 : Math.Max(0, gameSlugs.IndexOf(position[0]));
        var gameSlug = gameSlugs[gameIndex];
        var firstBatchIndex = position is null || position[0] != gameSlug ? 0 : int.Parse(position[1], CultureInfo.InvariantCulture);

        var import = await ImportGameAsync(gameSlug, firstBatchIndex, context.DeadlineUtc, cancellationToken);

        LogImported(Name, gameSlug, import.Summary);
        var summary = $"{gameSlug}: {import.Summary}";
        if (import.NextBatchIndex is { } nextBatchIndex)
        {
            return JobStepResult.Continue(Position(gameSlug, nextBatchIndex), import.Written, import.Failed, null, summary);
        }

        return gameIndex + 1 < gameSlugs.Count
            ? JobStepResult.Continue(Position(gameSlugs[gameIndex + 1], 0), import.Written, import.Failed, null, summary)
            : JobStepResult.Completed(import.Written, import.Failed, summary);
    }

    private static string Position(string gameSlug, int batchIndex) => string.Create(CultureInfo.InvariantCulture, $"{gameSlug}:{batchIndex}");

    private async Task<GameImport> ImportGameAsync(string gameSlug, int firstBatchIndex, DateTime deadlineUtc, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var gameIdentifier = await database.Set<Game>().Where(row => row.Slug == gameSlug)
            .Select(row => (short?)row.Identifier).SingleOrDefaultAsync(cancellationToken);
        if (gameIdentifier is not { } game || !CategoriesByGame.TryGetValue(gameSlug, out var gameCategories))
        {
            return new GameImport(0, null, "the game does not exist yet");
        }

        var items = await itemClient.GetItemsAsync(gameSlug, cancellationToken);
        if (items.Count < settings.MinimumItems)
        {
            // Taken for a broken answer. The other games still get their turn.
            return new GameImport(0, null, string.Create(
                CultureInfo.InvariantCulture, $"only {items.Count} items listed, at least {settings.MinimumItems} are required; nothing was written"), Failed: 1);
        }

        // Those that Waxpeer lists itself come first, so its values win.
        var knownItems = settings.KnownItems.GetValueOrDefault(gameSlug) ?? [];
        items = [.. items
            .Where(item => item.MarketHashName.Length <= MaximumNameLength)
            .Concat(knownItems.Select(item => new WaxpeerItem(item.MarketHashName, item.Type, item.ImageUrl, null)))
            .DistinctBy(item => item.MarketHashName, StringComparer.Ordinal)];
        var classIdentifier = await database.Set<ItemClass>().Where(itemClass => itemClass.GameIdentifier == game)
            .Select(itemClass => itemClass.Identifier).SingleAsync(cancellationToken);
        var categories = await ImportCategoriesAsync(game, classIdentifier, gameCategories.Names, cancellationToken);
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var importContext = new CatalogueImportContext(game, false, nowUtc) { FirstBatchIndex = firstBatchIndex, DeadlineUtc = deadlineUtc };

        int added = 0, changed = 0;
        var nextBatchIndex = await CatalogueImportBatches.RunAsync(items, settings.BatchSize, importContext, timeProvider, async batch =>
        {
            var entries = batch
                .Select(item => new Entry(
                    ToSourceKey(item.MarketHashName),
                    item.MarketHashName,
                    gameCategories.GetName(item) is { } categoryName ? categories[categoryName] : null,
                    ToPictureAddress(item.ImageUrl),
                    string.IsNullOrWhiteSpace(item.Type) ? null : item.Type))
                .ToList();
            var counts = await WriteBatchAsync(entries, game, classIdentifier, nowUtc, cancellationToken);
            added += counts.Added;
            changed += counts.Changed;
        });

        await RefreshItemCountsAsync(game, cancellationToken);
        if (added > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Catalogue(game)], purgesEdge: true, cancellationToken);
        }

        var withoutCategory = items.Count(item => gameCategories.GetName(item) is null);
        return new GameImport(added + changed, nextBatchIndex, string.Create(
            CultureInfo.InvariantCulture, $"{items.Count} items listed, {withoutCategory} without a category, {added} added, {changed} changed"));
    }

    /// <summary>The market hash name, or its hash when it is too long for the column.</summary>
    private static string ToSourceKey(string marketHashName) =>
        marketHashName.Length <= MaximumSourceKeyLength
            ? marketHashName
            : Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(marketHashName)));

    /// <summary>
    /// The address of a Steam picture without a size at its end, because the pages add their own. Null for a picture on
    /// another host, which the content security policy does not allow.
    /// </summary>
    private static string? ToPictureAddress(string? imageUrl)
    {
        var start = imageUrl?.IndexOf(SteamPicturePath, StringComparison.Ordinal) ?? -1;
        return start < 0
            ? null
            : "https://community.akamai.steamstatic.com" + SteamPicturePath + imageUrl![(start + SteamPicturePath.Length)..].Split('/', '?')[0];
    }

    /// <summary>Creates the missing categories; returns the identifier of each by name.</summary>
    private async Task<Dictionary<string, int?>> ImportCategoriesAsync(short game, short classIdentifier, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var categories = await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == game && category.ParentCategoryIdentifier == null)
            .ToDictionaryAsync(category => category.Name, StringComparer.Ordinal, cancellationToken);
        for (short index = 0; index < names.Count; index++)
        {
            var name = names[index];
            if (categories.ContainsKey(name))
            {
                continue;
            }

            var category = new ItemCategory
            {
                GameIdentifier = game,
                ItemClassIdentifier = classIdentifier,
                Path = PlaceholderSlugPrefix,
                Slug = PlaceholderSlugPrefix,
                Name = name,
                SortOrder = index,
                CreatedAtUtc = timeProvider.GetUtcNow().UtcDateTime,
            };
            database.Set<ItemCategory>().Add(category);
            await database.SaveChangesAsync(cancellationToken);
            var slug = await slugAllocator.AllocateAsync(ScopeKeys.ForCategories(game, null), name, CategoryEntityType, category.Identifier, cancellationToken);
            category.Slug = slug.Value;
            category.Path = slug.Value;
            await database.SaveChangesAsync(cancellationToken);
            categories.Add(name, category);
        }

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return categories.ToDictionary(entry => entry.Key, entry => (int?)entry.Value.Identifier, StringComparer.Ordinal);
    }

    private async Task<(int Added, int Changed)> WriteBatchAsync(
        IReadOnlyList<Entry> entries, short game, short classIdentifier, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var sourceKeys = entries.Select(entry => entry.SourceKey).ToList();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        // Read without the entity: the MySQL provider cannot read a DATE column into DateOnly.
        var stored = await database.Set<Item>()
            .Where(item => item.GameIdentifier == game && sourceKeys.Contains(item.SourceKey))
            .Select(item => new { item.Identifier, item.SourceKey, item.CategoryIdentifier, item.ImageSourceUrl, item.AttributesJson })
            .ToDictionaryAsync(item => item.SourceKey, StringComparer.Ordinal, cancellationToken);

        var added = new List<(Item Item, ItemVariant Variant)>();
        var changedCount = 0;
        foreach (var entry in entries)
        {
            if (!stored.TryGetValue(entry.SourceKey, out var current))
            {
                var item = new Item
                {
                    GameIdentifier = game,
                    ItemClassIdentifier = classIdentifier,
                    CategoryIdentifier = entry.CategoryIdentifier,
                    SourceKey = entry.SourceKey,
                    Name = entry.Name,
                    Slug = PlaceholderSlugPrefix + added.Count.ToString(CultureInfo.InvariantCulture),
                    ImageSourceUrl = entry.PictureAddress,
                    AttributesJson = entry.Kind is null ? null : GameAttributeSerializer.Serialize(new SteamGameItem(entry.Kind)),
                    Status = ItemStatus.Active,
                    UpdatedAtUtc = nowUtc,
                    CreatedAtUtc = nowUtc,
                };
                database.Set<Item>().Add(item);
                added.Add((item, new ItemVariant
                {
                    GameIdentifier = game,
                    MarketHashName = entry.Name,
                    Slug = PlaceholderSlugPrefix,
                    Label = StandardVariantName,
                    Status = ItemStatus.Active,
                    CreatedAtUtc = nowUtc,
                }));
                continue;
            }

            // A list without the picture or the type for once does not take a stored one away.
            var category = entry.CategoryIdentifier ?? current.CategoryIdentifier;
            var picture = entry.PictureAddress ?? current.ImageSourceUrl;
            var attributes = GameAttributeSerializer.Deserialize<SteamGameItem>(current.AttributesJson);
            var isSameKind = entry.Kind is null || entry.Kind == attributes?.Kind;
            var attributesJson = isSameKind ? current.AttributesJson : GameAttributeSerializer.Serialize((attributes ?? new SteamGameItem(entry.Kind!)) with { Kind = entry.Kind! });
            if (current.CategoryIdentifier != category || !string.Equals(current.ImageSourceUrl, picture, StringComparison.Ordinal) || !isSameKind)
            {
                await database.Set<Item>()
                    .Where(item => item.Identifier == current.Identifier)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(item => item.CategoryIdentifier, category)
                            .SetProperty(item => item.ImageSourceUrl, picture)
                            .SetProperty(item => item.AttributesJson, attributesJson)
                            .SetProperty(item => item.UpdatedAtUtc, nowUtc),
                        cancellationToken);
                changedCount++;
            }
        }

        if (added.Count > 0)
        {
            await database.SaveChangesAsync(cancellationToken);
            foreach (var (item, variant) in added)
            {
                variant.ItemIdentifier = item.Identifier;
                database.Set<ItemVariant>().Add(variant);
            }

            await database.SaveChangesAsync(cancellationToken);
            foreach (var (item, variant) in added)
            {
                item.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForItems(game), item.Name, ItemEntityType, item.Identifier, cancellationToken)).Value;
                variant.Slug = (await slugAllocator.AllocateAsync(ScopeKeys.ForVariants(item.Identifier), StandardVariantName, VariantEntityType, variant.Identifier, cancellationToken)).Value;
                item.DefaultVariantIdentifier = variant.Identifier;
            }

            await database.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        database.ChangeTracker.Clear();
        return (added.Count, changedCount);
    }

    private async Task RefreshItemCountsAsync(short game, CancellationToken cancellationToken)
    {
        await database.Set<ItemCategory>()
            .Where(category => category.GameIdentifier == game)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    category => category.ItemCount,
                    category => database.Set<Item>().Count(item => item.CategoryIdentifier == category.Identifier)),
                cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {GameSlug}: {Summary}.")]
    private partial void LogImported(string jobName, string gameSlug, string summary);

    private sealed record GameCategories(IReadOnlyList<string> Names, Func<WaxpeerItem, string?> GetName);

    private sealed record GameImport(int Written, int? NextBatchIndex, string Summary, int Failed = 0);

    private sealed record Entry(string SourceKey, string Name, int? CategoryIdentifier, string? PictureAddress, string? Kind);
}
