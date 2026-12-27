using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemGrid;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardCopies;

/// <summary>
/// The Pokémon cards with the same name and the same printed number, side by side with their prices: the Charizard 4/102 of 1999, its first
/// print without a shadow and the copies of later years. Whoever holds the card compares the pictures. Null when there is only one.
/// </summary>
public sealed class TradingCardCopiesSection(
    ISearchQuery searchQuery,
    IItemPictureColour pictureColour,
    IOptions<TradingCardCopiesOptions> options,
    IStringLocalizer<TradingCardCopiesSection> text) : IPageSection<ItemPageContext>
{
    private const int MaximumSearchResults = 12;

    /// <summary>Straight below the price: which card it is decides what it is worth.</summary>
    public int Order => 305;

    public string PartialPath => "~/Pages/Items/TradingCardCopies/_TradingCardCopies.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (item.Game.Slug != TradingCardGames.Pokemon
            || GameAttributeSerializer.Deserialize<PokemonCard>(item.Item.AttributesJson) is not { CardName.Length: > 0, Number.Length: > 0 } card)
        {
            return null;
        }

        var number = card.Number.TrimStart('0');
        if (!number.Contains('/', StringComparison.Ordinal) || number[0] == '/')
        {
            return null;
        }

        // "Pikachu (Red Cheeks)" and "Pikachu" are the same card to somebody who holds one of them.
        var name = card.CardName.Split(" (")[0];
        var found = await searchQuery.GetAsync($"{name} {number}", item.Game.Slug, SearchDocumentType.Item, MaximumSearchResults, cancellationToken);
        var copies = found.Results
            .Where(copy => copy.ReferencePrice is not null
                && copy.Title.StartsWith(name + " ", StringComparison.OrdinalIgnoreCase)
                && copy.Title.Split(' ').Any(word => word.TrimStart('0') == number))
            .OrderByDescending(copy => copy.ReferencePrice!.Amount)
            .ToList();
        var ownPath = ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug);
        if (copies.Count < 2 || copies.All(copy => copy.UrlPath != ownPath))
        {
            return null;
        }

        var cards = copies.Select(copy => new ItemGridEntry(
            SetOf(copy.Title),
            copy.UrlPath == ownPath ? null : copy.UrlPath,
            copy.ImageSourceUrl,
            copy.ReferencePrice!.Amount,
            Note: copy.UrlPath == ownPath ? text["ThisOne"].Value : null,
            Tint: pictureColour.GetHueStep(copy.ImageSourceUrl, item.Game.Slug),
            WatchPath: ItemGridEntry.NotWatchable)).ToList();
        var guide = options.Value.GuidesByNumberEnding.GetValueOrDefault(number[number.IndexOf('/', StringComparison.Ordinal)..]);
        return new TradingCardCopiesModel(text["Heading", number].Value, cards, guide);

        // The name and the number are the same on all of them; what is left is the set, and "(Red Cheeks)" when there is one.
        string SetOf(string title) => string.Join(' ', title[name.Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(word => word.TrimStart('0') != number));
    }
}

/// <summary>The model of <c>_TradingCardCopies.cshtml</c>.</summary>
public sealed record TradingCardCopiesModel(string Heading, IReadOnlyList<ItemGridEntry> Cards, string? GuidePath);
