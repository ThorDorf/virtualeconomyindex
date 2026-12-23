using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>The <c>CasePage</c> configuration section (task WEB-027).</summary>
public sealed class CasePageOptions
{
    /// <summary>The slug under which the expected value calculator registers itself.</summary>
    public const string CalculatorToolSlug = "case-expected-value";

    public const string SectionName = "CasePage";

    /// <summary>The expected value calculator; <c>{0}</c> is the game slug and <c>{1}</c> the container slug.</summary>
    [Required]
    public string CalculatorPathFormat { get; set; } = "/{0}/tools/case-expected-value/?case={1}";

    /// <summary>The methodology page of the price after fees, linked under the comparison table.</summary>
    [Required]
    public string AfterFeesMethodologyPath { get; set; } = "/methodology/marketplace-fees/";

    /// <summary>The methodology page of the expected value, linked next to the figure.</summary>
    [Required]
    public string ExpectedValueMethodologyPath { get; set; } = "/methodology/case-expected-value/";

    /// <summary>The width of the image named in the <c>Product</c> node; one of the configured image sizes.</summary>
    [Range(1, 4096)]
    public int ProductImageWidthPixels { get; set; } = 512;

    /// <summary>The items of one rarity that the contents show at once; the others open on request.</summary>
    [Range(1, 1000)]
    public int ContentsShownPerRarity { get; set; } = 14;

    /// <summary>The items that add most to the expected value and are shown under it; the calculator has all of them.</summary>
    [Range(1, 100)]
    public int LargestContributionsShown { get; set; } = 5;

    /// <summary>The newest cases among which the related cases, those with the nearest release dates, are looked for.</summary>
    [Range(1, 500)]
    public int RelatedCaseCandidates { get; set; } = 100;

    /// <summary>The fewest sentences the data summary may have; with fewer the section is left out.</summary>
    [Range(1, 6)]
    public int SummaryMinimumSentences { get; set; } = 2;

    /// <summary>The most sentences of the data summary (playbook section 3.4).</summary>
    [Range(1, 6)]
    public int SummaryMaximumSentences { get; set; } = 6;
}
