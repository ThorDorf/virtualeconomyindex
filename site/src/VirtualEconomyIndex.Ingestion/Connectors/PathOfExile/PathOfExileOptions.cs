using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Connectors.PathOfExile;

/// <summary>The keys of <c>Connectors:PathOfExile</c> and <c>Connectors:PathOfExile2</c> that only these connectors read; named options by connector name.</summary>
public sealed class PathOfExileOptions
{
    /// <summary>The trades of one hour, relative to the base address; <c>{0}</c> is the start of the hour in Unix seconds.</summary>
    [Required]
    [RegularExpression(@".*\{0\}.*")]
    public string HourPath { get; set; } = string.Empty;

    /// <summary>The league whose prices are shown, spelled as the source spells it. A new league is a change of this value and of <see cref="LeagueStartsOn"/>.</summary>
    [Required]
    public string League { get; set; } = string.Empty;

    /// <summary>The first full day of the league. No price of an earlier day is imported.</summary>
    [Required]
    public DateOnly? LeagueStartsOn { get; set; }

    /// <summary>The identifier of the currency all prices are in (Chaos Orb, or Exalted Orb in Path of Exile 2).</summary>
    [Required]
    public string ReferenceItem { get; set; } = string.Empty;

    /// <summary>The second currency many items are traded for (Divine Orb). Its own price converts those trades.</summary>
    [Required]
    public string SecondReferenceItem { get; set; } = string.Empty;

    /// <summary>The code of the game currency (<c>currencies.code</c>) the prices are in.</summary>
    [Required]
    [RegularExpression("[A-Z]{4,10}")]
    public string CurrencyCode { get; set; } = string.Empty;

    /// <summary>A price is that of the last hour with trades, at most this many hours ago. The volume is that of all these hours.</summary>
    [Range(1, 168)]
    public int WindowHours { get; set; }

    /// <summary>When the newest published hour started longer ago than this, a poll passes on no prices.</summary>
    [Range(1, 24)]
    public int MaximumHoursBehind { get; set; }

    /// <summary>The most hours one poll requests. After a start the window fills over several polls.</summary>
    [Range(1, 168)]
    public int MaximumHoursPerPoll { get; set; }
}
