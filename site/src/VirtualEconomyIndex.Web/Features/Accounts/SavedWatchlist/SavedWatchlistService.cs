using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

/// <summary>Stores versions instead of addresses, so the two addresses of a default version are one entry.</summary>
internal sealed class SavedWatchlistService(
    VirtualEconomyIndexDbContext context,
    IWatchedItemsQuery watchedItemsQuery,
    IOptions<WatchlistOptions> options,
    TimeProvider timeProvider) : ISavedWatchlistService
{
    private const string DefaultName = "Watchlist";

    public async Task<IReadOnlyList<SavedWatchlistEntry>?> MergeAsync(
        long userIdentifier,
        IReadOnlyList<SavedWatchlistEntry> entries,
        IReadOnlyList<string> knownPaths,
        CancellationToken cancellationToken)
    {
        var requests = entries.Select(entry => new WatchedItemRequest(entry.Path, DateOnly.FromDateTime(entry.AddedAt.UtcDateTime)))
            .Concat(knownPaths.Select(path => new WatchedItemRequest(path, DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))))
            .DistinctBy(request => request.Path, StringComparer.Ordinal)
            .ToList();
        var items = (await watchedItemsQuery.GetAsync(requests, historyDays: 1, cancellationToken))
            .Where(item => item.VariantIdentifier is not null)
            .ToDictionary(item => item.Path, StringComparer.Ordinal);
        var knownVariants = knownPaths.Where(items.ContainsKey).Select(path => items[path].VariantIdentifier).ToHashSet();
        var ownVariants = entries.Where(entry => items.ContainsKey(entry.Path)).Select(entry => items[entry.Path].VariantIdentifier).ToHashSet();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // The row lock on the user makes two browsers of one user take turns.
        await context.Set<ApplicationUser>()
            .Where(user => user.Id == userIdentifier)
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.PreferredCurrencyCode, user => user.PreferredCurrencyCode), cancellationToken);
        if (!await context.Set<ApplicationUser>().AnyAsync(user => user.Id == userIdentifier, cancellationToken))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var watchlist = await context.Set<Watchlist>()
            .Include(stored => stored.Items)
            .FirstOrDefaultAsync(stored => stored.UserIdentifier == userIdentifier && stored.IsDefault, cancellationToken);
        if (watchlist is null)
        {
            watchlist = new Watchlist { CreatedAtUtc = now, UserIdentifier = userIdentifier, Name = DefaultName, IsDefault = true };
            context.Set<Watchlist>().Add(watchlist);
        }

        watchlist.Items.RemoveAll(stored => knownVariants.Contains(stored.VariantIdentifier) && !ownVariants.Contains(stored.VariantIdentifier));

        // An address without a page right now, or one more than fits, stays in the browser.
        var left = new List<SavedWatchlistEntry>();
        foreach (var entry in entries)
        {
            var item = items.GetValueOrDefault(entry.Path);
            if (item is not null && (knownVariants.Contains(item.VariantIdentifier) || watchlist.Items.Exists(stored => stored.VariantIdentifier == item.VariantIdentifier)))
            {
                continue;
            }

            if (item is null || watchlist.Items.Count >= options.Value.MaximumEntries)
            {
                left.Add(entry);
                continue;
            }

            watchlist.Items.Add(new WatchlistItem
            {
                CreatedAtUtc = now,
                VariantIdentifier = item.VariantIdentifier,
                AddedAtUtc = entry.AddedAt.UtcDateTime < now ? entry.AddedAt.UtcDateTime : now,
                ValueWhenAdded = item.PriceWhenAdded ?? item.Price,
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await ListAsync(userIdentifier, cancellationToken))
            .Concat(left)
            .DistinctBy(entry => entry.Path, StringComparer.Ordinal)
            .Take(options.Value.MaximumEntries)
            .ToList();
    }

    public async Task<IReadOnlyList<SavedWatchlistEntry>> ListAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        var stored = await context.Set<Watchlist>().AsNoTracking()
            .Where(watchlist => watchlist.UserIdentifier == userIdentifier && watchlist.IsDefault)
            .SelectMany(watchlist => watchlist.Items)
            .Where(item => item.VariantIdentifier != null)
            .OrderBy(item => item.AddedAtUtc)
            .ThenBy(item => item.Identifier)
            .Select(item => new { VariantIdentifier = item.VariantIdentifier!.Value, item.AddedAtUtc })
            .ToListAsync(cancellationToken);
        var paths = await AlertItemQuery.Build(context, stored.ConvertAll(item => item.VariantIdentifier))
            .ToDictionaryAsync(item => item.VariantIdentifier, item => item.Path, cancellationToken);
        return stored
            .Where(item => paths.ContainsKey(item.VariantIdentifier))
            .Select(item => new SavedWatchlistEntry(paths[item.VariantIdentifier], new DateTimeOffset(item.AddedAtUtc, TimeSpan.Zero)))
            .ToList();
    }
}
