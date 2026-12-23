using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

/// <summary>Reads and writes <c>inventory_imports</c>.</summary>
internal sealed class InventoryFetchRequestService(
    VirtualEconomyIndexDbContext context,
    IOptions<InventoryOptions> options,
    TimeProvider timeProvider) : IInventoryFetchRequestService
{
    /// <summary>Stands for the identifier while only the name of the profile is known.</summary>
    internal const string PendingSteamIdentifier = "pending";

    /// <summary>Names in one statement when prices are read.</summary>
    private const int NamesPerStatement = 500;

    private const string TokenAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
    private const int TokenLength = 22;

    public async Task<InventoryFetchRequestResult> RequestAsync(
        string gameSlug,
        string? profileText,
        string clientAddressHash,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(clientAddressHash);
        if (SteamProfileReference.Parse(profileText) is not { } profile)
        {
            return new InventoryFetchRequestResult(InventoryFetchRequestStatus.ProfileInvalid, null);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var recent = profile.SteamIdentifier is null
            ? null
            : await Recent(gameSlug, profile.SteamIdentifier, now)
                .Where(import => import.ExpiresAtUtc > now)
                .Select(import => import.ResultToken)
                .FirstOrDefaultAsync(cancellationToken);
        if (recent is not null)
        {
            return new InventoryFetchRequestResult(InventoryFetchRequestStatus.Accepted, recent);
        }

        var anHourAgo = now.AddHours(-1);
        var requests = await context.Set<InventoryImport>().CountAsync(
            import => import.RequesterAddressHash == clientAddressHash && import.RequestedAtUtc > anHourAgo,
            cancellationToken);
        if (requests >= options.Value.MaximumProfilesPerVisitorPerHour)
        {
            return new InventoryFetchRequestResult(InventoryFetchRequestStatus.VisitorLimitReached, null);
        }

        var gameIdentifier = await context.Set<Game>().Where(game => game.Slug == gameSlug).Select(game => game.Identifier).SingleAsync(cancellationToken);
        var token = RandomNumberGenerator.GetString(TokenAlphabet, TokenLength);
        context.Add(new InventoryImport
        {
            CreatedAtUtc = now,
            SteamIdentifier = profile.SteamIdentifier ?? PendingSteamIdentifier,
            GameIdentifier = gameIdentifier,
            ResultToken = token,
            Status = InventoryImportStatus.Queued,
            RequestedAtUtc = now,
            ResultJson = profile.ProfileName is null ? null : JsonSerializer.Serialize(new PendingProfile(profile.ProfileName)),
            RequesterAddressHash = clientAddressHash,
            ExpiresAtUtc = now.AddHours(options.Value.AnonymousResultHours),
        });
        await context.SaveChangesAsync(cancellationToken);
        return new InventoryFetchRequestResult(InventoryFetchRequestStatus.Accepted, token);
    }

    public async Task<InventoryFetchResult?> GetAsync(string resultToken, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(resultToken);
        if (resultToken.Length != TokenLength)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var import = await context.Set<InventoryImport>()
            .AsNoTracking()
            .FirstOrDefaultAsync(candidate => candidate.ResultToken == resultToken && candidate.ExpiresAtUtc > now, cancellationToken);
        if (import is null)
        {
            return null;
        }

        var isWaiting = import.Status is InventoryImportStatus.Queued or InventoryImportStatus.Fetching;
        return new InventoryFetchResult(
            import.Status,
            import.SteamIdentifier == PendingSteamIdentifier ? null : import.SteamIdentifier,
            isWaiting && import.ResultJson is { } pending ? JsonSerializer.Deserialize<PendingProfile>(pending)?.ProfileName : null,
            import.CompletedAtUtc,
            import.Status == InventoryImportStatus.Done ? ReadLines(import.ResultJson) : []);
    }

    public async Task<IReadOnlyList<InventoryLine>?> FindRecentAsync(string gameSlug, string steamIdentifier, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentException.ThrowIfNullOrEmpty(steamIdentifier);

        var result = await Recent(gameSlug, steamIdentifier, timeProvider.GetUtcNow().UtcDateTime)
            .Where(import => import.Status == InventoryImportStatus.Done)
            .Select(import => import.ResultJson)
            .FirstOrDefaultAsync(cancellationToken);
        return result is null ? null : ReadLines(result);
    }

    public async Task CompleteAsync(
        string resultToken,
        InventoryImportStatus status,
        string? steamIdentifier,
        IReadOnlyList<InventoryLine> lines,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(resultToken);
        ArgumentNullException.ThrowIfNull(lines);

        var kept = lines.OrderByDescending(line => line.Quantity).Take(options.Value.MaximumHoldings).ToList();
        var result = status == InventoryImportStatus.Done ? JsonSerializer.Serialize(kept) : null;
        var itemCount = status == InventoryImportStatus.Done ? kept.Sum(line => line.Quantity) : (int?)null;
        var completedAtUtc = timeProvider.GetUtcNow().UtcDateTime;
        var identifier = steamIdentifier ?? PendingSteamIdentifier;
        await context.Set<InventoryImport>()
            .Where(import => import.ResultToken == resultToken && import.Status == InventoryImportStatus.Queued)
            .ExecuteUpdateAsync(
                update => update
                    .SetProperty(import => import.Status, status)
                    .SetProperty(import => import.SteamIdentifier, identifier)
                    .SetProperty(import => import.ItemCount, itemCount)
                    .SetProperty(import => import.ResultJson, result)
                    .SetProperty(import => import.CompletedAtUtc, completedAtUtc),
                cancellationToken);
    }

    public async Task<IReadOnlyList<InventoryHoldingReadModel>> ReadHoldingsAsync(
        string gameSlug,
        IReadOnlyList<InventoryLine> lines,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(lines);

        var known = new Dictionary<string, InventoryHoldingReadModel>(StringComparer.OrdinalIgnoreCase);
        foreach (var names in lines.Select(line => line.MarketHashName).Chunk(NamesPerStatement))
        {
            var rows = await (
                    from variant in context.Set<ItemVariant>().AsNoTracking()
                    join game in context.Set<Game>() on variant.GameIdentifier equals game.Identifier
                    join item in context.Set<Item>() on variant.ItemIdentifier equals item.Identifier
                    join price in context.Set<ReferencePrice>() on variant.Identifier equals price.VariantIdentifier into prices
                    from price in prices.DefaultIfEmpty()
                    where game.Slug == gameSlug && names.Contains(variant.MarketHashName!)
                    select new InventoryHoldingReadModel(variant.MarketHashName!, 0)
                    {
                        ItemSlug = item.Slug,
                        CategoryName = item.Category!.ParentCategory != null ? item.Category!.ParentCategory!.Name : item.Category!.Name,
                        ImageSourceUrl = item.ImageSourceUrl,
                        RarityName = item.Rarity!.Name,
                        ReferencePrice = price!.Price,
                        ChangePercent24Hours = price.ChangePercent24Hours,
                        ChangePercent7Days = price.ChangePercent7Days,
                        PriceCalculatedAtUtc = (DateTime?)price.CalculatedAtUtc,
                    })
                .ToListAsync(cancellationToken);
            foreach (var row in rows)
            {
                known.TryAdd(row.MarketHashName, row);
            }
        }

        return lines
            .Select(line => known.TryGetValue(line.MarketHashName, out var row)
                ? row with { Quantity = line.Quantity }
                : new InventoryHoldingReadModel(line.MarketHashName, line.Quantity))
            .ToList();
    }

    private static List<InventoryLine> ReadLines(string? json) =>
        json is null ? [] : JsonSerializer.Deserialize<List<InventoryLine>>(json) ?? [];

    /// <summary>The reads of a profile that are waiting or done and young enough to stand for a new one, newest first.</summary>
    private IQueryable<InventoryImport> Recent(string gameSlug, string steamIdentifier, DateTime now)
    {
        var earliest = now.AddMinutes(-options.Value.CacheMinutes);
        return context.Set<InventoryImport>()
            .AsNoTracking()
            .Where(import => import.SteamIdentifier == steamIdentifier
                && import.RequestedAtUtc > earliest
                && (import.Status == InventoryImportStatus.Done || import.Status == InventoryImportStatus.Queued)
                && context.Set<Game>().Any(game => game.Identifier == import.GameIdentifier && game.Slug == gameSlug))
            .OrderByDescending(import => import.RequestedAtUtc);
    }

    private sealed record PendingProfile(string ProfileName);
}
