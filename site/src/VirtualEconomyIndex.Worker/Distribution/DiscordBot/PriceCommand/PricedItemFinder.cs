using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;

/// <summary>
/// Finds names that hold every word the member typed, also half words. The search of the site ranks by likeness, which puts
/// unlike names first while a word is still being typed.
/// </summary>
internal sealed class PricedItemFinder(VirtualEconomyIndexDbContext context) : IPricedItemFinder
{
    /// <summary>Discord shows at most 25 suggestions.</summary>
    private const int MaximumSuggestions = 25;

    private const int MinimumTextLength = 2;
    private const int MaximumWords = 8;

    public async Task<IReadOnlyList<ItemSuggestion>> SuggestAsync(string text, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        var words = Simplify(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(MaximumWords).ToList();
        var start = string.Join(' ', words);
        if (start.Length < MinimumTextLength)
        {
            return [];
        }

        var named =
            from document in context.Set<SearchDocument>().AsNoTracking()
            where document.DocumentType == SearchDocumentType.Item || document.DocumentType == SearchDocumentType.Container
            join game in context.Set<Game>().AsNoTracking() on document.GameIdentifier equals game.Identifier
            where game.IsReleased
            join page in context.Set<PageIndexState>().AsNoTracking() on document.UrlPath equals page.UrlPath
            where page.State != IndexState.Hidden
            select new { document.Title, Name = document.Title.Replace("-", "").Replace("'", ""), GameName = game.Name, document.UrlPath, document.PopularityScore };
        foreach (var word in words)
        {
            named = named.Where(row => row.Name.Contains(word));
        }

        return await named
            .OrderByDescending(row => row.Name == start)
            .ThenByDescending(row => EF.Functions.Like(row.Name, start + "%"))
            .ThenByDescending(row => row.PopularityScore)
            .ThenBy(row => row.Title.Length)
            .ThenBy(row => row.Title)
            .Take(MaximumSuggestions)
            .Select(row => new ItemSuggestion(row.Title, row.GameName, row.UrlPath))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<FoundItem?> FindAsync(string textOrPagePath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(textOrPagePath);
        var path = textOrPagePath.StartsWith('/')
            ? textOrPagePath
            : (await SuggestAsync(textOrPagePath, cancellationToken).ConfigureAwait(false)).Select(item => item.PagePath).FirstOrDefault();
        if (path is null)
        {
            return null;
        }

        return await (
                from page in context.Set<PageIndexState>().AsNoTracking()
                where page.UrlPath == path && page.State != IndexState.Hidden
                join game in context.Set<Game>().AsNoTracking() on page.GameIdentifier equals game.Identifier
                where game.IsReleased
                from item in context.Set<Item>().AsNoTracking()
                where (page.PageType == PageType.Item && item.Identifier == page.EntityIdentifier)
                    || (page.PageType == PageType.Container
                        && context.Set<Container>().Any(container => container.Identifier == page.EntityIdentifier && container.ItemIdentifier == item.Identifier))
                select new FoundItem(game.Slug, item.Slug, page.UrlPath))
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Members write "ak47" and "mages book" for "AK-47" and "Mage's book".</summary>
    private static string Simplify(string text) =>
        text.Replace("-", string.Empty, StringComparison.Ordinal).Replace("'", string.Empty, StringComparison.Ordinal).Replace("’", string.Empty, StringComparison.Ordinal).Replace('|', ' ');
}
