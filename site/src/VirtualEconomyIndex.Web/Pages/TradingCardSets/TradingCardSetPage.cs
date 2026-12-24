using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.TradingCardSets;

/// <summary>What the page of a set shows.</summary>
/// <param name="Name">The name of the set.</param>
/// <param name="Stage">What the whole set costs, beside its most valuable cards.</param>
/// <param name="Figures">What parts of the set cost.</param>
/// <param name="Orders">The orders of the list.</param>
/// <param name="Cards">Every card of the set.</param>
/// <param name="OtherSets">The sets that came out just before and after it.</param>
public sealed record TradingCardSetPage(
    string Name,
    StageContent Stage,
    IReadOnlyList<TradingCardSetFigure> Figures,
    IReadOnlyList<ChoiceItem> Orders,
    IReadOnlyList<TradingCardSetRow> Cards,
    IReadOnlyList<TradingCardSetTile> OtherSets)
{
    public required string GameSlug { get; init; }

    public required string CategoryPath { get; init; }

    public string ListHeading { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    /// <summary>The picture of a link to the page: its most valuable cards and what the whole set costs.</summary>
    public PageShareCard? ShareCard { get; init; }
}

/// <summary>One amount with the words for it.</summary>
public sealed record TradingCardSetFigure(string Label, string Price);

/// <summary>One card in the list; the address is null for a card without a page of its own, the picture for one the source has none of.</summary>
public sealed record TradingCardSetRow(string Name, string Number, string Price, string? Url, TradingCardPicture? Picture);

/// <summary>Another set.</summary>
public sealed record TradingCardSetTile(string Name, string Url, string Price, string CardCount, int? Hue, TradingCardPicture? Picture);
