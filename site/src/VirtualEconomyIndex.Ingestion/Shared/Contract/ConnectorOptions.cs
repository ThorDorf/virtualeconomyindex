using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Bound from <c>Connectors:&lt;ConnectorName&gt;</c> (architecture section 8).</summary>
public sealed class ConnectorOptions : IValidatableObject
{
    public bool Enabled { get; set; }

    public bool DisplayEnabled { get; set; } = true;

    [Required]
    [Url]
    public string BaseAddress { get; set; } = string.Empty;

    /// <summary>The slug of the one game this source belongs to; null means <c>ConnectorPolling:DefaultGameSlug</c>.</summary>
    public string? GameSlug { get; set; }

    /// <summary>
    /// The games this source serves besides <see cref="GameSlug"/>, by game slug. Each is polled by its own job,
    /// <c>ConnectorPollingJob:&lt;ConnectorName&gt;:&lt;game slug&gt;</c>, with its own schedule.
    /// </summary>
    public Dictionary<string, ConnectorGameOptions> Games { get; set; } = [];

    [Range(1, 604800)]
    public int PollingIntervalSeconds { get; set; }

    public ConnectorRateLimitOptions RateLimit { get; set; } = new();

    public int MaximumItemsPerCycle { get; set; } = 2000;

    public bool IncludeInReferencePrice { get; set; } = true;

    /// <summary>
    /// True keeps every price of this source hidden until at least 2 marketplaces agree on a reference price near it, so that a wrong
    /// price unit can never reach a page. False, the default, accepts a price that nothing can be compared with.
    /// </summary>
    public bool RequiresReferencePrice { get; set; }

    public PriceBasis PriceBasis { get; set; } = PriceBasis.BuyerPays;

    public string AttributionText { get; set; } = string.Empty;

    public string TermsUrl { get; set; } = string.Empty;

    public string TermsReviewedOnDate { get; set; } = string.Empty;

    public string? ApiKey { get; set; }

    public string? ApiSecret { get; set; }

    public ConnectorBackoffOptions Backoff { get; set; } = new();

    /// <summary>Validates the nested option objects, which data annotation validation does not enter by itself.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(RateLimit, new ValidationContext(RateLimit), results, validateAllProperties: true);
        Validator.TryValidateObject(Backoff, new ValidationContext(Backoff), results, validateAllProperties: true);
        return results;
    }
}
