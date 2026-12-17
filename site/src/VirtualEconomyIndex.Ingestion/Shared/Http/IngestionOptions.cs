using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>Bound from <c>Ingestion</c> (architecture section 8; fragment <c>Configuration/Ingestion.Shared.json</c>).</summary>
public sealed class IngestionOptions : IValidatableObject
{
    public const string SectionName = "Ingestion";

    /// <summary>Sent on every outbound request (decision DATA-4, data sources section 1.2 rule 1).</summary>
    [Required]
    public string UserAgent { get; set; } = string.Empty;

    /// <summary>Requests that may wait for a token of one connector's rate limiter before a request fails.</summary>
    [Range(1, int.MaxValue)]
    public int RateLimiterQueueLimit { get; set; } = 1000;

    public ConnectorResilienceOptions Resilience { get; set; } = new();

    /// <summary>Validates the nested resilience options, which data annotation validation does not enter by itself.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        List<ValidationResult> results = [];
        Validator.TryValidateObject(Resilience, new ValidationContext(Resilience), results, validateAllProperties: true);
        return results;
    }
}
