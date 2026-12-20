using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>The <c>Content:InlineShortCodes</c> configuration section (fragment <c>Configuration/Web.ContentInlineShortCodes.json</c>).</summary>
public sealed class InlineShortCodeOptions
{
    public const string SectionName = "Content:InlineShortCodes";

    /// <summary>The game used when the page the body is shown on is not a game page.</summary>
    [Required]
    [MinLength(1)]
    public string GameSlug { get; set; } = "cs2";

    /// <summary>The slug of the case whose key <c>{{key-price}}</c> shows. Unset: the code shows the missing value.</summary>
    public string? KeyPriceContainerSlug { get; set; }

    /// <summary>The date of the site's first price observation. Unset: <c>{{first-observation-date}}</c> shows the missing value.</summary>
    public DateOnly? FirstObservationDate { get; set; }

    /// <summary>How many days back the newest capitalisation snapshot is looked for.</summary>
    [Range(1, 365)]
    public int MarketCapitalisationLookbackDays { get; set; } = 7;
}
