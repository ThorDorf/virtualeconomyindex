using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.SealedBoxes;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;

/// <summary>
/// "About this card" of a Pokémon or Yu-Gi-Oh! card: its set, number and rarity, what the market price means, and the notice the source of
/// the prices asks for. Null for every other game.
/// </summary>
public sealed class TradingCardDetailsSection(IStringLocalizer<TradingCardDetailsSection> text,
    IPageIndexStateResolver indexStates,
    SealedBoxReader boxes,
    ITradingCardSetStore sets,
    IDisplayFormatter formatter) : IPageSection<ItemPageContext>
{
    public int Order => 350;

    public string PartialPath => "~/Pages/Items/TradingCardDetails/_TradingCardDetails.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (SealedTradingCardProduct.TryRead(item.Item.AttributesJson) is { } product)
        {
            return await CreateSealedModelAsync(item, product, cancellationToken);
        }

        TradingCardDetailsModel? model = item.Game.Slug switch
        {
            TradingCardGames.Pokemon when GameAttributeSerializer.Deserialize<PokemonCard>(item.Item.AttributesJson) is { } card =>
                CreateModel(TradingCardGames.Pokemon, card.SetName, card.Number, card.Rarity, card.CardType),
            TradingCardGames.YuGiOh when GameAttributeSerializer.Deserialize<YuGiOhCard>(item.Item.AttributesJson) is { } card =>
                CreateModel(TradingCardGames.YuGiOh, card.SetName, card.Number, card.Rarity, card.CardType),
            _ => null,
        };
        return model is null ? null : model with { StageLead = await ReadYearAsync(item, cancellationToken) };
    }

    /// <summary>"From a set of 1999", so that whoever has a box of old cards knows whether this one can be in it.</summary>
    private async Task<string?> ReadYearAsync(ItemPageReadModel item, CancellationToken cancellationToken)
    {
        var gamePath = "/" + item.Game.Slug + "/";
        return item.Breadcrumb.Count > 1
            && item.Breadcrumb[^2].Path is { } setPath
            && setPath.StartsWith(gamePath, StringComparison.Ordinal)
            && await sets.GetReleasedOnAsync(item.Game.Slug, setPath[gamePath.Length..].TrimEnd('/'), cancellationToken) is { } releasedOn
            ? text["Year", releasedOn.Year.ToString(CultureInfo.InvariantCulture)].Value
            : null;
    }

    /// <summary>The words about a sealed product: what its kind is, its set and the way to the cards that can be inside.</summary>
    private async Task<TradingCardDetailsModel> CreateSealedModelAsync(ItemPageReadModel item, SealedTradingCardProduct product, CancellationToken cancellationToken)
    {
        var facts = new List<TradingCardFact>();
        string? setPath = null;
        if (product.SetName is { } setName)
        {
            facts.Add(new TradingCardFact(text["Set"].Value, setName));
            if (product.SetReleasedOn is { } releasedOn)
            {
                facts.Add(new TradingCardFact(text["SetReleased"].Value, formatter.FormatDate(new DateTimeOffset(releasedOn.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero))));
            }

            var kindSlug = SlugGenerator.Generate(product.SealedKind!, nameof(ItemCategory), product.ProductIdentifier).Value;
            if (boxes.Read(item.Game.Slug, kindSlug, item.Item.Name, product)?.ShopPrice is { } shopPrice)
            {
                facts.Add(new TradingCardFact(text["ShopPrice"].Value, formatter.FormatPrice(shopPrice)));
            }

            // A set without a page of its own, or with an address that was already taken, gets no link.
            var path = $"/{item.Game.Slug}/{SlugGenerator.Generate(setName, nameof(ItemCategory), product.SetIdentifier).Value}/";
            setPath = await indexStates.ResolveAsync(path, cancellationToken) == IndexState.Hidden ? null : path;
        }

        var about = text["About." + SlugGenerator.Generate(product.SealedKind!, nameof(ItemCategory), product.ProductIdentifier).Value];
        return new TradingCardDetailsModel(
            text["SealedHeading"].Value,
            text["SealedPrice"].Value,
            facts,
            text["SourceNotice"].Value,
            about.ResourceNotFound ? null : about.Value,
            setPath,
            setPath is null ? null : text["SetLink", product.SetName!].Value);
    }

    private TradingCardDetailsModel CreateModel(string gameSlug, string setName, string number, string? rarity, string? cardType)
    {
        var facts = new List<TradingCardFact> { new(text["Set"].Value, setName), new(text.ForGame("Number", gameSlug), number) };
        if (rarity is not null)
        {
            facts.Add(new TradingCardFact(text["Rarity"].Value, rarity));
        }

        if (cardType is not null)
        {
            facts.Add(new TradingCardFact(text["CardType"].Value, cardType));
        }

        return new TradingCardDetailsModel(text["Heading"].Value, text["Price"].Value, facts, text["SourceNotice"].Value);
    }
}

/// <summary>One fact about a card, such as its rarity.</summary>
public sealed record TradingCardFact(string Label, string Value);

/// <summary>The model of <c>_TradingCardDetails.cshtml</c>.</summary>
public sealed record TradingCardDetailsModel(string Heading, string PriceText, IReadOnlyList<TradingCardFact> Facts, string SourceNotice, string? About = null, string? SetPath = null, string? SetLinkText = null, string? StageLead = null) : IItemStageLead;
