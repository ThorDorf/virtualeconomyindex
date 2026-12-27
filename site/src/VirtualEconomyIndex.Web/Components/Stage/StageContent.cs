using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.StageGraph;
using VirtualEconomyIndex.Web.Components.TradingCard;

namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>
/// What a stage shows: one name, one large number and its line. Everything but <paramref name="Name"/> may be missing; the
/// stage then leaves it out instead of printing a placeholder.
/// </summary>
/// <param name="Name">The name, printed in full ink.</param>
/// <param name="Kind">The quieter line above the name, such as "AK-47" or "Marketplace".</param>
/// <param name="Lead">One sentence below the name.</param>
/// <param name="ImageKey">The picture address of the catalogue. Null for a page without a picture: the number and the line carry it.</param>
/// <param name="ImageAlternativeText">The alternative text of the picture; empty when the name says the same.</param>
/// <param name="Tint">The background colour: hue step 0 to 11 (30 degrees each), or null for the neutral ground.</param>
/// <param name="Number">The large number as printed, such as "$31.65" or "4,120".</param>
/// <param name="Unit">The unit in words after the number, such as "gold".</param>
/// <param name="ChangePercent">The change shown beside the number. Leave it out beside a line: the stage then prints the change over the days it draws.</param>
/// <param name="ChangeWindow">The words after <paramref name="ChangePercent"/>, such as "in 24 hours".</param>
/// <param name="Note">What the number is, such as "Typical price, Field-Tested".</param>
/// <param name="UpdatedAt">When the number was last updated.</param>
/// <param name="Points">The line, oldest first. Less than a week draws none.</param>
/// <param name="PointFormat">How the script prints a value of the line; must match <paramref name="Number"/>.</param>
/// <param name="Choices">The choices of the line, such as time ranges: plain links.</param>
/// <param name="ChoicesLabel">The accessible name of <paramref name="Choices"/>.</param>
/// <param name="ActionText">The text of the one solid button.</param>
/// <param name="ActionUrl">Where the button leads.</param>
/// <param name="Extra">Markup of the page itself beside the button, such as a form.</param>
/// <param name="Identifier">The id of the stage, for links to it.</param>
/// <param name="Trail">The breadcrumb, printed on the ground above the name.</param>
/// <param name="Cards">Drawn trading cards in place of the picture: one stands alone, several stand as a fan.</param>
public sealed record StageContent(
    string Name,
    string? Kind = null,
    string? Lead = null,
    string? ImageKey = null,
    string ImageAlternativeText = "",
    int? Tint = null,
    string? Number = null,
    string? Unit = null,
    decimal? ChangePercent = null,
    string? ChangeWindow = null,
    string? Note = null,
    DateTimeOffset? UpdatedAt = null,
    IReadOnlyList<ChartPoint>? Points = null,
    StageNumberFormat? PointFormat = null,
    IReadOnlyList<ChoiceItem>? Choices = null,
    string? ChoicesLabel = null,
    string? ActionText = null,
    string? ActionUrl = null,
    IHtmlContent? Extra = null,
    string? Identifier = null,
    IReadOnlyList<BreadcrumbItem>? Trail = null,
    IReadOnlyList<TradingCardContent>? Cards = null)
{
    /// <summary>One price per hour in place of <see cref="Points"/>.</summary>
    public HourlyPrices? Hours { get; init; }

    /// <summary>False when the change over the line says nothing, such as that of a small difference between two large amounts; the stage then prints none.</summary>
    public bool HasMeaningfulChange { get; init; } = true;

    /// <summary>True when the kind is a small line above the name, such as the name of the page above that of the item it opens with. Beside a name of the same size it reads as its first words.</summary>
    public bool HasSmallKind { get; init; }
}
