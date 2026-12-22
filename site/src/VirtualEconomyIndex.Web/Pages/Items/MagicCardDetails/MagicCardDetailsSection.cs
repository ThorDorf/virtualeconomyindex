using System.Text.RegularExpressions;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.MagicCardDetails;

/// <summary>
/// "About this card" of a Magic: The Gathering card: which printing the price belongs to, and the notice the publisher's Fan
/// Content Policy asks for. Null for every other game.
/// </summary>
public sealed partial class MagicCardDetailsSection(IStringLocalizer<MagicCardDetailsSection> text) : IPageSection<ItemPageContext>
{
    private const string GameSlug = "mtg";

    public int Order => 350;

    public string PartialPath => "~/Pages/Items/MagicCardDetails/_MagicCardDetails.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (item.Game.Slug != GameSlug
            || GameAttributeSerializer.Deserialize<MagicTheGatheringCard>(item.Item.AttributesJson) is not { } card
            || GameAttributeSerializer.Deserialize<MagicTheGatheringPrinting>(context.SelectedVariant?.AttributesJson) is not { } printing)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var facts = new List<string> { text["Type", card.TypeLine].Value };
        if (item.Item.RarityName is { } rarity)
        {
            facts.Add(text["Rarity", rarity].Value);
        }

        if (!string.IsNullOrEmpty(card.ManaCost))
        {
            facts.Add(text["ManaCost", ReadableManaCost(card.ManaCost)].Value);
        }

        object model = new MagicCardDetailsModel(
            text["Heading"].Value,
            text["Printing", printing.SetName, printing.CollectorNumber].Value,
            facts,
            text["FanContentNotice"].Value);
        return ValueTask.FromResult<object?>(model);
    }

    /// <summary>"{1}{G}" as players write it, "1G". A hybrid symbol keeps brackets: "2(W/U)".</summary>
    private static string ReadableManaCost(string manaCost) => SymbolPattern().Replace(
        manaCost,
        symbol => symbol.Groups[1].Value is var name && name.Contains('/', StringComparison.Ordinal) ? "(" + name + ")" : name);

    [GeneratedRegex(@"\{([^}]+)\}")]
    private static partial Regex SymbolPattern();
}

/// <summary>The model of <c>_MagicCardDetails.cshtml</c>.</summary>
public sealed record MagicCardDetailsModel(string Heading, string PrintingText, IReadOnlyList<string> Facts, string FanContentNotice);
