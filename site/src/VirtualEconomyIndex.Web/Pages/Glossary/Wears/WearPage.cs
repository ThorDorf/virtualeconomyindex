using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Wears;

/// <summary>The page of one wear: a skin in that wear beside its four other wears, the usual price differences and well-known skins.</summary>
/// <param name="Wear">The wear the page is about.</param>
/// <param name="Wears">All five, the cleanest first.</param>
/// <param name="Trail">The breadcrumb.</param>
/// <param name="Example">The skin that opens the page.</param>
/// <param name="ExamplePicture">Its picture in this wear.</param>
/// <param name="Tint">The colour behind it.</param>
/// <param name="Differences">What this wear usually costs next to each of the others.</param>
/// <param name="SkinCount">The number of skins behind <paramref name="Differences"/>.</param>
/// <param name="DearerThanCleaner">In how many of 100 skins this wear costs more than the next cleaner one, or null for the cleanest.</param>
/// <param name="Skins">The price table.</param>
/// <param name="CategoryPaths">The categories the page leads to.</param>
/// <param name="GameSlug">The game of the skins.</param>
public sealed record WearPage(
    WearStep Wear,
    IReadOnlyList<WearStep> Wears,
    IReadOnlyList<BreadcrumbItem> Trail,
    WearSkin Example,
    string? ExamplePicture,
    int? Tint,
    IReadOnlyList<WearDifference> Differences,
    int SkinCount,
    int? DearerThanCleaner,
    IReadOnlyList<WearSkin> Skins,
    IReadOnlyList<string> CategoryPaths,
    string GameSlug)
{
    /// <summary>The price of the wear in percent of that of the cleanest one, or null for the cleanest.</summary>
    public int? PercentOfCleanest => Differences.FirstOrDefault(difference => difference.Other == Wears[0]) is { } difference && Wear != Wears[0]
        ? (int)Math.Round(100m + difference.Percent)
        : null;

    /// <summary>The next cleaner wear, or null for the cleanest.</summary>
    public WearStep? Cleaner => Wears.TakeWhile(wear => wear != Wear).LastOrDefault();
}

/// <summary>One of the five wears.</summary>
/// <param name="Slug">The slug of its variants, which is also that of its page.</param>
/// <param name="Label">"Field-Tested".</param>
/// <param name="From">The lowest float.</param>
/// <param name="To">The float the next wear begins at.</param>
public sealed record WearStep(string Slug, string Label, decimal From, decimal To)
{
    public static IReadOnlyList<WearStep> All { get; } = [.. Enum.GetValues<Exterior>().Select(exterior =>
    {
        var (from, to) = ExteriorFloatBands.GetBand(exterior);
        var label = ExteriorFloatBands.GetLabel(exterior);
        return new WearStep(SlugOf(label), label, from, to);
    })];

    /// <summary>"field-tested" for "Field-Tested".</summary>
    public static string SlugOf(string label)
    {
        ArgumentNullException.ThrowIfNull(label);
        return label.ToLowerInvariant().Replace(' ', '-');
    }
}

/// <summary>A skin and its prices, in the order of the wears; null where it does not exist or has no price.</summary>
public sealed record WearSkin(string Name, string? Path, string? ImageKey, IReadOnlyList<decimal?> Prices);

/// <summary>The middle difference over all skins that have both wears, in percent.</summary>
public sealed record WearDifference(WearStep Other, decimal Percent);

/// <summary>What <c>_WearPage.cshtml</c> shows: the numbers, and the words and articles of the term.</summary>
public sealed record WearPageViewModel(WearPage Page, ContentBody Text, IReadOnlyList<EditorialTile> Articles);
