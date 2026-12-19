using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample content for the glossary term layout style guide examples and its layout test.</summary>
public static class GlossaryTermLayoutFixtures
{
    /// <summary>A long realistic term name, 61 characters.</summary>
    public const string LongTermName = "Market capitalisation based on listed supply, per marketplace";

    public static IReadOnlyList<BreadcrumbItem> Trail { get; } =
    [
        new("Home", "/"),
        new("Glossary", "/glossary/"),
        new("Lowest ask", null),
    ];

    public static IHtmlContent Definition { get; } = new HtmlString(
        "The lowest price a seller currently asks for one item on one marketplace. The reference price of an item is the median of these lowest asks.");

    public static IReadOnlyList<GlossaryLink> RelatedTerms { get; } =
    [
        new("Median price", "/glossary/median-price/"),
        new("Reference price", "/glossary/reference-price/"),
    ];

    public static IReadOnlyList<GlossaryLink> SeeAlso { get; } =
    [
        new("Counter-Strike 2 prices", "/cs2/"),
        new("VEI CS2 100 index", "/indexes/vei-cs2-100/"),
    ];

    /// <summary>The example section of the page, as the glossary text writes it.</summary>
    public static IHtmlContent ExampleBody { get; } = new HtmlString(
        "<p>Three marketplaces list the same knife at $100, $104 and $120. Their lowest asks are those three prices, and the reference price is their median, $104.</p>");

    /// <summary>The live example section, which the real pages fill with one price or statistic.</summary>
    public static IHtmlContent LiveExampleBody { get; } = new HtmlString(
        "<p>On the sample date the lowest ask for this item is $104.00 on one marketplace.</p>");

    /// <summary>The full term page: every section.</summary>
    public static GlossaryTermLayoutModel Full { get; } = new("Lowest ask", Trail, Definition, RelatedTerms, SeeAlso);

    /// <summary>A term with the longest realistic name.</summary>
    public static GlossaryTermLayoutModel LongTerm { get; } = new(
        LongTermName,
        [new("Home", "/"), new("Glossary", "/glossary/"), new(LongTermName, null)],
        Definition,
        RelatedTerms,
        SeeAlso);

    /// <summary>A term with neither related terms nor "Where you can see this" links.</summary>
    public static GlossaryTermLayoutModel WithoutLinks { get; } = new("Lowest ask", Trail, Definition, [], []);
}
