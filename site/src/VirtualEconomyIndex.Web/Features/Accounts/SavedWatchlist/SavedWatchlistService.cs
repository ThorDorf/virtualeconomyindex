using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

/// <summary>
/// Keeps the list in the watchlist of the account and how many the visitor has in the account's first portfolio. Stores versions instead of addresses, so the two addresses of a default version are one entry.
/// </summary>
internal sealed class SavedWatchlistService(
    VirtualEconomyIndexDbContext context,
    IWatchedItemsQuery watchedItemsQuery,
    IOptions<WatchlistOptions> options,
    TimeProvider timeProvider) : ISavedWatchlistService
{
    private const string DefaultName = "Watchlist";
    private const string DefaultPortfolioName = "What I own";

    public async Task<IReadOnlyList<SavedWatchlistEntry>?> MergeAsync(
        long userIdentifier,
        IReadOnlyList<SavedWatchlistEntry> entries,
        IReadOnlyList<string> knownPaths,
        IReadOnlyDictionary<string, decimal> knownQuantities,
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

        var portfolio = await FindPortfolioAsync(context.Set<Portfolio>().Include(stored => stored.Holdings), userIdentifier, cancellationToken);
        var pieces = (portfolio?.Holdings ?? []).GroupBy(holding => holding.VariantIdentifier).ToDictionary(group => group.Key, group => group.Sum(holding => holding.Quantity));
        var known = knownQuantities.Where(entry => items.ContainsKey(entry.Key))
            .GroupBy(entry => items[entry.Key].VariantIdentifier!.Value, entry => entry.Value)
            .ToDictionary(group => group.Key, group => group.First());
        var quantities = entries.Where(entry => items.ContainsKey(entry.Path))
            .GroupBy(entry => items[entry.Path].VariantIdentifier!.Value, entry => entry.Quantity)
            .ToDictionary(group => group.Key, group => group.FirstOrDefault(quantity => quantity is not null));
        foreach (var (variant, quantity) in quantities)
        {
            if (quantity is not null ? quantity != known.GetValueOrDefault(variant) : known.ContainsKey(variant))
            {
                SetOrRemove(pieces, variant, quantity);
            }
        }

        // An address without a page right now, or one more than fits, stays in the browser.
        var left = new List<SavedWatchlistEntry>();
        foreach (var entry in entries)
        {
            var item = items.GetValueOrDefault(entry.Path);

            // A link opened elsewhere may have saved the item before the browser that knows the day of its star.
            if (item is not null && watchlist.Items.Find(existing => existing.VariantIdentifier == item.VariantIdentifier) is { } saved && entry.AddedAt.UtcDateTime < saved.AddedAtUtc)
            {
                saved.AddedAtUtc = entry.AddedAt.UtcDateTime;
                saved.ValueWhenAdded = item.PriceWhenAdded ?? saved.ValueWhenAdded;
            }

            if (item is not null && (knownVariants.Contains(item.VariantIdentifier) || watchlist.Items.Exists(existing => existing.VariantIdentifier == item.VariantIdentifier)))
            {
                continue;
            }

            if (item is null || IsFull(watchlist, pieces, item.VariantIdentifier!.Value))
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

        var watched = watchlist.Items.Select(item => item.VariantIdentifier).ToHashSet();
        var holdings = pieces.Where(holding => watched.Contains(holding.Key)).ToDictionary();
        if (portfolio is null && holdings.Count > 0)
        {
            portfolio = new Portfolio { CreatedAtUtc = now, UserIdentifier = userIdentifier, Name = DefaultPortfolioName, DisplayCurrencyCode = CurrencyCode.UnitedStatesDollar.Value };
            context.Set<Portfolio>().Add(portfolio);
        }

        if (portfolio is not null)
        {
            // One holding for each version, so that no piece counts twice.
            var first = portfolio.Holdings.DistinctBy(holding => holding.VariantIdentifier).ToHashSet();
            portfolio.Holdings.RemoveAll(holding => !first.Contains(holding) || !holdings.ContainsKey(holding.VariantIdentifier));
            foreach (var (variant, quantity) in holdings)
            {
                var holding = portfolio.Holdings.Find(existing => existing.VariantIdentifier == variant);
                if (holding is null)
                {
                    holding = new PortfolioHolding { CreatedAtUtc = now, VariantIdentifier = variant, SourceName = HoldingSourceName.Manual };
                    portfolio.Holdings.Add(holding);
                }

                holding.Quantity = quantity;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await ListAsync(userIdentifier, cancellationToken))
            .Concat(left)
            .DistinctBy(entry => entry.Path, StringComparer.Ordinal)
            .Take(options.Value.MaximumEntries + options.Value.MaximumOwnedItems)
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
        var portfolio = await FindPortfolioAsync(context.Set<Portfolio>().AsNoTracking().Include(own => own.Holdings), userIdentifier, cancellationToken);
        var quantities = (portfolio?.Holdings ?? []).ToLookup(holding => holding.VariantIdentifier, holding => holding.Quantity);
        var paths = await AlertItemQuery.Build(context, stored.ConvertAll(item => item.VariantIdentifier))
            .ToDictionaryAsync(item => item.VariantIdentifier, item => item.Path, cancellationToken);
        return stored
            .Where(item => paths.ContainsKey(item.VariantIdentifier))
            .Select(item => new SavedWatchlistEntry(paths[item.VariantIdentifier], new DateTimeOffset(item.AddedAtUtc, TimeSpan.Zero), quantities.Contains(item.VariantIdentifier) ? decimal.Floor(quantities[item.VariantIdentifier].Sum()) : null))
            .ToList();
    }

    private static Task<Portfolio?> FindPortfolioAsync(IQueryable<Portfolio> portfolios, long userIdentifier, CancellationToken cancellationToken) =>
        portfolios.Where(portfolio => portfolio.UserIdentifier == userIdentifier).OrderBy(portfolio => portfolio.Identifier).FirstOrDefaultAsync(cancellationToken);

    private static void SetOrRemove(Dictionary<int, decimal> quantities, int variantIdentifier, decimal? quantity)
    {
        if (quantity is { } number)
        {
            quantities[variantIdentifier] = number;
        }
        else
        {
            quantities.Remove(variantIdentifier);
        }
    }

    /// <summary>Owned and followed items have a limit each.</summary>
    private bool IsFull(Watchlist watchlist, Dictionary<int, decimal> quantities, int variantIdentifier)
    {
        var isOwned = quantities.ContainsKey(variantIdentifier);
        return watchlist.Items.Count(item => item.VariantIdentifier is { } variant && quantities.ContainsKey(variant) == isOwned)
            >= (isOwned ? options.Value.MaximumOwnedItems : options.Value.MaximumEntries);
    }
}
