using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.TradingCardsHistoryImportJob;

/// <summary>The settings of <see cref="TradingCardsHistoryImportJob"/> outside its schedule, from the section <c>HistoryImport:TradingCards</c>.</summary>
public sealed class TradingCardsHistoryImportJobOptions : IValidatableObject
{
    public const string SectionName = "HistoryImport:TradingCards";

    /// <summary>The card games whose history is imported, by game slug.</summary>
    [Required]
    [MinLength(1)]
    public Dictionary<string, TradingCardGameOptions> Games { get; } = new(StringComparer.Ordinal);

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

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        var results = new List<ValidationResult>();
        foreach (var game in Games.Values)
        {
            Validator.TryValidateObject(game, new ValidationContext(game), results, validateAllProperties: true);
        }

        return results;
    }
}

/// <summary>One card game of <see cref="TradingCardsHistoryImportJobOptions.Games"/>.</summary>
public sealed class TradingCardGameOptions
{
    /// <summary>The connector with the daily prices; the history is imported only while it is switched on.</summary>
    [Required]
    public string ConnectorName { get; set; } = string.Empty;

    [Required]
    public string MarketplaceSlug { get; set; } = string.Empty;

    /// <summary>The job that imports the cards; the history waits for it.</summary>
    [Required]
    public string CatalogueJobName { get; set; } = string.Empty;

    /// <summary>The <c>job_state</c> row with the progress. It is not a job, so the runner never runs or changes it. A new name imports everything again.</summary>
    [Required]
    public string ProgressName { get; set; } = string.Empty;

    /// <summary>Nothing is imported before the game has this many cards, because every day is read only once.</summary>
    [Range(1, 100000)]
    public int MinimumCards { get; set; }

    /// <summary>The first this many cards get every imported day, the later ones only the newest <see cref="LaterCardsMaximumDays"/>, which keeps the database small. 0 gives every card every day.</summary>
    [Range(0, 100000)]
    public int CardsWithFullHistory { get; set; }

    /// <summary>Days of history of the cards after <see cref="CardsWithFullHistory"/>.</summary>
    [Range(1, 3650)]
    public int LaterCardsMaximumDays { get; set; } = 90;
}
