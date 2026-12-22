using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.PokemonCardsHistoryImportJob;

/// <summary>The settings of <see cref="PokemonCardsHistoryImportJob"/> outside its schedule, from the section <c>HistoryImport:PokemonCards</c>.</summary>
public sealed class PokemonCardsHistoryImportJobOptions
{
    public const string SectionName = "HistoryImport:PokemonCards";

    [Required]
    public string GameSlug { get; set; } = string.Empty;

    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>Nothing is imported before the game has this many cards, because every day is read only once.</summary>
    [Range(1, 100000)]
    public int MinimumCards { get; set; }

    /// <summary>Days of history imported, counted from the day of the first import.</summary>
    [Range(1, 3650)]
    public int MaximumDays { get; set; }

    /// <summary>Days read by one run, one after another.</summary>
    [Range(1, 100)]
    public int DaysPerRun { get; set; }

    /// <summary>The pause between two of them; the source asks for one between requests.</summary>
    [Range(0, 60)]
    public int SecondsBetweenDays { get; set; }

    /// <summary>The wait after the source refused its archive, which it has closed for weeks before.</summary>
    [Range(1, 720)]
    public int HoursAfterRefusal { get; set; }

    /// <summary>A day without a usable answer is tried in this many runs, then passed.</summary>
    [Range(1, 100)]
    public int MaximumAttemptsPerDay { get; set; }
}
