using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Web.Features.Accounts.Visits;

/// <summary>
/// Remembers for the account home on which day its owner was last here, so that it can say what changed since. One row of
/// <c>user_tokens</c> holds two days: the visit before today's and the latest one. It is deleted with the account.
/// </summary>
public sealed class AccountVisitService(VirtualEconomyIndexDbContext context, TimeProvider timeProvider)
{
    private const string Provider = "virtualeconomyindex";
    private const string Name = "visits";
    private const string DayFormat = "yyyy-MM-dd";
    private const char Separator = ' ';

    /// <summary>Notes the visit of today. The result is the day of the visit before it, or null at the first.</summary>
    public async Task<DateOnly?> NoteAsync(long userIdentifier, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var row = await context.Set<IdentityUserToken<long>>()
            .SingleOrDefaultAsync(token => token.UserId == userIdentifier && token.LoginProvider == Provider && token.Name == Name, cancellationToken);
        var days = (row?.Value ?? string.Empty).Split(Separator, StringSplitOptions.RemoveEmptyEntries).Select(Read).OfType<DateOnly>().ToList();
        if (days.Count > 0 && days[^1] == today)
        {
            return days.Count > 1 ? days[0] : null;
        }

        DateOnly? before = days.Count > 0 ? days[^1] : null;
        var value = string.Join(Separator, new[] { before, today }.OfType<DateOnly>().Select(day => day.ToString(DayFormat, CultureInfo.InvariantCulture)));
        if (row is null)
        {
            context.Set<IdentityUserToken<long>>().Add(new IdentityUserToken<long> { UserId = userIdentifier, LoginProvider = Provider, Name = Name, Value = value });
        }
        else
        {
            row.Value = value;
        }

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Two tabs opened at the same moment, and the other one has noted it.
            context.ChangeTracker.Clear();
        }

        return before;
    }

    /// <summary>The noted days, for the copy of the data.</summary>
    public Task<string?> ReadAsync(long userIdentifier, CancellationToken cancellationToken) =>
        context.Set<IdentityUserToken<long>>().AsNoTracking()
            .Where(token => token.UserId == userIdentifier && token.LoginProvider == Provider && token.Name == Name)
            .Select(token => token.Value)
            .SingleOrDefaultAsync(cancellationToken);

    private static DateOnly? Read(string value) =>
        DateOnly.TryParseExact(value, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day) ? day : null;
}
