using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>The values of the <c>Alerts</c> configuration section that the alert pages need.</summary>
public sealed class AlertsOptions
{
    public const string SectionName = "Alerts";

    /// <summary>The switch of the alert pages and of the links to them.</summary>
    public const string FeatureKey = "Features:Alerts";

    /// <summary>How long a repeating alert stays quiet after an email.</summary>
    [Range(1, 525600)]
    public int RepeatCooldownMinutes { get; set; }

    /// <summary>How far below the current price the form suggests an alert.</summary>
    [Range(1, 90)]
    public int SuggestedPriceDropPercent { get; set; }
}
