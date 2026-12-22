using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;

/// <summary>
/// "About this card" of a Pokémon or Yu-Gi-Oh! card: its set, number and rarity, what the market price means, and the notice the source of
/// the prices asks for. Null for every other game.
/// </summary>
public sealed class TradingCardDetailsSection(IStringLocalizer<TradingCardDetailsSection> text) : IPageSection<ItemPageContext>
{
    private const string PokemonGameSlug = "pokemon";
    private const string YuGiOhGameSlug = "yu-gi-oh";

    public int Order => 350;

    public string PartialPath => "~/Pages/Items/TradingCardDetails/_TradingCardDetails.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        object? model = item.Game.Slug switch
        {
            PokemonGameSlug when GameAttributeSerializer.Deserialize<PokemonCard>(item.Item.AttributesJson) is { } card =>
                CreateModel(PokemonGameSlug, card.SetName, card.Number, card.Rarity, card.CardType),
            YuGiOhGameSlug when GameAttributeSerializer.Deserialize<YuGiOhCard>(item.Item.AttributesJson) is { } card =>
                CreateModel(YuGiOhGameSlug, card.SetName, card.Number, card.Rarity, card.CardType),
            _ => null,
        };
        return ValueTask.FromResult(model);
    }

    private TradingCardDetailsModel CreateModel(string gameSlug, string setName, string number, string? rarity, string? cardType)
    {
        var facts = new List<string> { text["Set", setName].Value, text.ForGame("Number", gameSlug, number) };
        if (rarity is not null)
        {
            facts.Add(text["Rarity", rarity].Value);
        }

        if (cardType is not null)
        {
            facts.Add(text["CardType", cardType].Value);
        }

        return new TradingCardDetailsModel(text["Heading"].Value, text.ForGame("Price", gameSlug), facts, text["SourceNotice"].Value);
    }
}

/// <summary>The model of <c>_TradingCardDetails.cshtml</c>.</summary>
public sealed record TradingCardDetailsModel(string Heading, string PriceText, IReadOnlyList<string> Facts, string SourceNotice);
