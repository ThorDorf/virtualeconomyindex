using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>Chooses what the week was about, from every game, for the email and for the page that offers it.</summary>
public sealed class WeeklyEmailContentReader(
    IWeeklyMovesQuery movesQuery,
    IIndexListQuery indexListQuery,
    IItemImageUrlProvider imageUrlProvider,
    IOptions<NewsletterOptions> options,
    TimeProvider timeProvider)
{
    private const string NameSeparator = " | ";

    /// <summary>A move beyond this makes an item no more interesting than one at it.</summary>
    private const decimal FullSurprisePercent = 50m;

    /// <summary>What counts of a surprise when the item is the least valuable of its game.</summary>
    private const decimal SmallestWeight = 0.25m;

    /// <summary>The week, or null when there is not at least one rise and one fall to show besides the lead.</summary>
    public async Task<WeeklyEmailContent?> ReadAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var moves = (await movesQuery.GetAsync(timeProvider.GetUtcNow().UtcDateTime.AddHours(-settings.MaximumPriceAgeHours), cancellationToken))
            .Where(move => Math.Abs(move.ChangePercent) >= settings.MinimumChangePercent
                && Math.Abs(move.ChangePercent) <= settings.MaximumChangePercent
                && imageUrlProvider.GetUrl(move.ImageSourceUrl, WeeklyEmailComposer.LeadPictureWidth) is not null)
            .ToList();
        var ranked = moves
            .GroupBy(move => move.GameSlug)
            .SelectMany(game => game
                .OrderBy(move => move.ListedValue)
                .Select((move, position) => (Move: move, Interest: Interest(move.ChangePercent, (position + 1m) / game.Count()))))
            .OrderByDescending(entry => entry.Interest)
            .Select(entry => entry.Move)
            .DistinctBy(move => (move.GameSlug, FamilyOf(move.ItemName)))
            .ToList();
        if (ranked.Count == 0)
        {
            return null;
        }

        var lead = ranked.Find(HasLargePicture) ?? ranked[0];
        var up = Choose(MoversDirection.Gainers);
        var down = Choose(MoversDirection.Losers);
        if (up.Count == 0 || down.Count == 0)
        {
            return null;
        }

        var indexes = (await indexListQuery.GetAsync(cancellationToken)).Indexes
            .Where(index => index is { CurrentValue: not null, Change7DaysPercent: not null })
            .Take(settings.Indexes)
            .ToList();
        return new WeeklyEmailContent(lead, up, down, indexes);

        // The games take turns, so that the largest one does not fill the list.
        List<WeeklyMoveReadModel> Choose(MoversDirection direction) => ranked
            .Where(move => move.Direction == direction && move != lead)
            .GroupBy(move => move.GameSlug)
            .SelectMany(game => game.Select((move, turn) => (Move: move, Turn: turn)))
            .OrderBy(entry => entry.Turn)
            .Select(entry => entry.Move)
            .Take(settings.MovesPerDirection)
            .ToList();
    }

    /// <summary>
    /// Whether the picture stays sharp across the whole email. Only addresses that take a size give a larger picture for a
    /// larger width; the icons of the other games are about 100 pixels wide and look good in the small cards only.
    /// </summary>
    private bool HasLargePicture(WeeklyMoveReadModel move) =>
        imageUrlProvider.GetUrl(move.ImageSourceUrl, WeeklyEmailComposer.LeadPictureWidth) != imageUrlProvider.GetUrl(move.ImageSourceUrl, WeeklyEmailComposer.CardPictureWidth);

    /// <summary>A large move of something that much of the money of its game is in. Players know those items.</summary>
    private static decimal Interest(decimal changePercent, decimal rankInGame) =>
        Math.Min(Math.Abs(changePercent), FullSurprisePercent) * (SmallestWeight + ((1 - SmallestWeight) * rankInGame));

    /// <summary>"AK-47" of "AK-47 | Asiimov": one of each is enough.</summary>
    private static string FamilyOf(string itemName)
    {
        var end = itemName.IndexOf(NameSeparator, StringComparison.Ordinal);
        return end < 0 ? itemName : itemName[..end];
    }
}
