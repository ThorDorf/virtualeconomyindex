using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>The values of the <c>Alerts</c> configuration section that the evaluation needs.</summary>
public sealed class AlertEvaluationJobOptions
{
    public const string SectionName = "Alerts";

    /// <summary>The switch of the whole feature, <c>Features:Alerts</c>.</summary>
    public const string FeatureKey = "Features:Alerts";

    /// <summary>How far, in percent, a value must move back before an alert can fire again.</summary>
    [Range(typeof(decimal), "0", "50", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)]
    public decimal RearmPercent { get; set; }

    /// <summary>The oldest listing that counts as the lowest price.</summary>
    [Range(1, 10080)]
    public int MaximumAskAgeMinutes { get; set; }

    [Range(1, 10000)]
    public int BatchSize { get; set; }
}
