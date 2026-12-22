using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PokemonCardDetails;

/// <summary>
/// "About this card" of a Pokémon card: its set, number and rarity, what the market price means, and the notice the source of
/// the prices asks for. Null for every other game.
/// </summary>
public sealed class PokemonCardDetailsSection(IStringLocalizer<PokemonCardDetailsSection> text) : IPageSection<ItemPageContext>
{
    private const string GameSlug = "pokemon";

    public int Order => 350;

    public string PartialPath => "~/Pages/Items/PokemonCardDetails/_PokemonCardDetails.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (item.Game.Slug != GameSlug || GameAttributeSerializer.Deserialize<PokemonCard>(item.Item.AttributesJson) is not { } card)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var facts = new List<string> { text["Set", card.SetName].Value, text["Number", card.Number].Value };
        if (card.Rarity is not null)
        {
            facts.Add(text["Rarity", card.Rarity].Value);
        }

        if (card.CardType is not null)
        {
            facts.Add(text["CardType", card.CardType].Value);
        }

        object model = new PokemonCardDetailsModel(text["Heading"].Value, text["Price"].Value, facts, text["SourceNotice"].Value);
        return ValueTask.FromResult<object?>(model);
    }
}

/// <summary>The model of <c>_PokemonCardDetails.cshtml</c>.</summary>
public sealed record PokemonCardDetailsModel(string Heading, string PriceText, IReadOnlyList<string> Facts, string SourceNotice);
