using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;
using VirtualEconomyIndex.Web.Features.Accounts.SavedWatchlist;

namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>Switches the emails about the watchlist of an account on and off.</summary>
public sealed class MoveEmailService(
    VirtualEconomyIndexDbContext context,
    ISavedWatchlistService savedWatchlistService,
    IWatchedItemsQuery watchedItemsQuery,
    NewsletterTokens tokens,
    IConfiguration configuration,
    IOptions<MoveEmailOptions> options,
    TimeProvider timeProvider,
    IStringLocalizer<MoveEmailService> text)
{
    public const string ListParameter = "list";
    public const string TokenParameter = "token";

    public string SmallestMoveText => options.Value.MinimumChangePercent.ToString("0.##", CultureInfo.InvariantCulture) + "%";

    /// <summary>The state of an account, or of a visitor without one; null while there are no such emails.</summary>
    public async Task<MoveEmailState?> FindStateAsync(long? userIdentifier, CancellationToken cancellationToken)
    {
        if (!MoveEmailOptions.IsOn(configuration))
        {
            return null;
        }

        if (userIdentifier is not { } user)
        {
            return new MoveEmailState(false, null, SmallestMoveText);
        }

        var address = await context.Set<ApplicationUser>().AsNoTracking().Where(stored => stored.Id == user).Select(stored => stored.Email).SingleOrDefaultAsync(cancellationToken);
        var isOn = await ListOf(user).AnyAsync(list => list.MoveEmailsSinceUtc != null, cancellationToken);
        return new MoveEmailState(isOn, address, SmallestMoveText);
    }

    /// <summary>The wish for emails about the items of these addresses.</summary>
    public async Task<MoveEmailRequest> CreateRequestAsync(IReadOnlyList<string> paths, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var items = await watchedItemsQuery.GetAsync([.. paths.Select(path => new WatchedItemRequest(path, today))], historyDays: 1, cancellationToken);
        return new MoveEmailRequest([.. items.Select(item => item.VariantIdentifier).OfType<int>().Distinct()]);
    }

    /// <summary>The wish in the return path of a sign-in link in words, or null when it leads somewhere else.</summary>
    public async Task<MoveEmailAsk?> FindAskAsync(string returnPath, CancellationToken cancellationToken)
    {
        if (!MoveEmailOptions.IsOn(configuration) || MoveEmailRequest.FromReturnPath(returnPath) is not { } request)
        {
            return null;
        }

        var items = await AlertItemQuery.Build(context, request.VariantIdentifiers).ToListAsync(cancellationToken);
        var order = request.VariantIdentifiers.Index().ToDictionary(entry => entry.Item, entry => entry.Index);
        var first = items.OrderBy(item => item.ReferencePrice is null).ThenBy(item => order[item.VariantIdentifier]).FirstOrDefault();
        return first is null
            ? null
            : new MoveEmailAsk(
                first,
                items.Count == 1 ? first.DisplayName : text["Names", first.DisplayName, items.Count - 1].Value,
                text[items.Count == 1 ? "ConditionOne" : "Condition", SmallestMoveText].Value);
    }

    /// <summary>Puts the items of the wish on the list of the account and switches the emails on.</summary>
    public async Task JoinAsync(long userIdentifier, MoveEmailRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var now = timeProvider.GetUtcNow();
        var paths = await AlertItemQuery.Build(context, request.VariantIdentifiers).ToListAsync(cancellationToken);

        // Without items it still makes the list, which holds the switch.
        if (await savedWatchlistService.MergeAsync(userIdentifier, [.. paths.Select(item => new SavedWatchlistEntry(item.Path, now))], [], new Dictionary<string, decimal>(), cancellationToken) is null)
        {
            return;
        }

        await ListOf(userIdentifier)
            .Where(list => list.MoveEmailsSinceUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(list => list.MoveEmailsSinceUtc, now.UtcDateTime), cancellationToken);
    }

    public Task LeaveAsync(long userIdentifier, CancellationToken cancellationToken) => LeaveAsync(ListOf(userIdentifier), cancellationToken);

    /// <summary>The link at the end of every email. It works without a sign-in and in old emails too.</summary>
    public string StopPathOf(long listIdentifier) => QueryHelpers.AddQueryString(AccountPaths.MoveEmailsStop, new Dictionary<string, string?>
    {
        [ListParameter] = listIdentifier.ToString(CultureInfo.InvariantCulture),
        [TokenParameter] = tokens.StopMoveEmails(listIdentifier),
    });

    /// <summary>True when the link is one of ours.</summary>
    public bool IsStopLink(long listIdentifier, string? token) => tokens.IsStopMoveEmails(listIdentifier, token);

    /// <summary>Whether the list belongs to this user.</summary>
    public Task<bool> IsOwnListAsync(long userIdentifier, long listIdentifier, CancellationToken cancellationToken) =>
        ListOf(userIdentifier).AnyAsync(list => list.Identifier == listIdentifier, cancellationToken);

    /// <summary>Ends the emails about the list of a link that <see cref="IsStopLink"/> accepted.</summary>
    public Task StopAsync(long listIdentifier, CancellationToken cancellationToken) =>
        LeaveAsync(context.Set<Watchlist>().Where(list => list.Identifier == listIdentifier), cancellationToken);

    private static Task<int> LeaveAsync(IQueryable<Watchlist> lists, CancellationToken cancellationToken) =>
        lists.ExecuteUpdateAsync(update => update.SetProperty(list => list.MoveEmailsSinceUtc, (DateTime?)null), cancellationToken);

    private IQueryable<Watchlist> ListOf(long userIdentifier) =>
        context.Set<Watchlist>().Where(list => list.UserIdentifier == userIdentifier && list.IsDefault);
}
