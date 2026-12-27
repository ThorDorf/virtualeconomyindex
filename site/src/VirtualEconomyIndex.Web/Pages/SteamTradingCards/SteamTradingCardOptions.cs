using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>The section <c>SteamTradingCards</c>: the seasonal sales of Steam and the cards of each.</summary>
public sealed class SteamTradingCardOptions
{
    public const string SectionName = "SteamTradingCards";

    /// <summary>The number of the items of Steam itself in the address of a market page.</summary>
    [Required]
    public string SourceGameKey { get; set; } = string.Empty;

    /// <summary>The file with the prices read since the site was published, from the content root.</summary>
    [Required]
    public string PriceFile { get; set; } = string.Empty;

    /// <summary>How old the prices of a card may be before the page of the card is read again.</summary>
    [Range(30, 10080)]
    public int RefreshMinutes { get; set; }

    /// <summary>The experience of one badge.</summary>
    [Range(1, 10000)]
    public int BadgeExperience { get; set; }

    /// <summary>How many days count as the beginning of a sale.</summary>
    [Range(1, 14)]
    public int EarlyDays { get; set; }

    /// <summary>The newest sale first.</summary>
    [MinLength(1)]
    public List<SteamSaleOptions> Sales { get; set; } = [];
}

/// <summary>One seasonal sale.</summary>
public sealed class SteamSaleOptions
{
    /// <summary>The number Steam gave the sale; the market name of each card begins with it.</summary>
    [Range(1, int.MaxValue)]
    public int ApplicationIdentifier { get; set; }

    [Required]
    [RegularExpression("^[a-z0-9-]+$")]
    public string Slug { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    public DateOnly StartsOn { get; set; }

    public DateOnly EndsOn { get; set; }

    /// <summary>The last day the cards can be sold or made into a badge.</summary>
    public DateOnly CardsExpireOn { get; set; }

    [MinLength(1)]
    public List<SteamTradingCardEntryOptions> Cards { get; set; } = [];

    public string MarketNameOf(SteamTradingCardEntryOptions card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{ApplicationIdentifier}-{card.Name}");
    }
}

public sealed class SteamTradingCardEntryOptions
{
    [Required]
    public string Name { get; set; } = string.Empty;

    /// <summary>The key of the picture on the picture host of Steam.</summary>
    [Required]
    public string Picture { get; set; } = string.Empty;
}
