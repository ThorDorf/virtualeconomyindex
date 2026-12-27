using System.ComponentModel.DataAnnotations;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;
using VirtualEconomyIndex.Worker.Jobs.MoversJob;

namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>The <c>MoveEmails</c> section: the email about a watchlist on which something moved a lot.</summary>
public sealed class MoveEmailOptions
{
    public const string SectionName = "MoveEmails";

    /// <summary>How much an item has to rise or fall in 24 hours.</summary>
    [Range(1, 100)]
    public decimal MinimumChangePercent { get; set; }

    /// <summary>The changes cover 24 hours, so with 24 hours between two emails no move is told twice and none is left out.</summary>
    [Range(1, 720)]
    public int HoursBetweenEmails { get; set; }

    [Range(1, 72)]
    public int MaximumPriceAgeHours { get; set; }

    /// <summary>
    /// None is written when this many alert, weekly and move emails were sent or wait today. Below <c>Notifications:Dispatch:MaximumAlertsPerDay</c>,
    /// so that alerts at a price still get through.
    /// </summary>
    [Range(1, 1000000)]
    public int MaximumEmailsPerDay { get; set; }

    [Range(1, 20)]
    public int ItemsPerEmail { get; set; }

    /// <summary>The lowest price of an item, in percent of what the lists of rises and falls ask for: who follows a cheap case wants to know, but a cent more is no news.</summary>
    [Range(0, 100)]
    public int MinimumPricePercentOfMovers { get; set; }

    /// <summary>
    /// For a game that confirms its moves by the cheapest offer (<see cref="MoversGameOptions.ConfirmedByOffersAbovePercent"/>): only moves above this
    /// limit are. The cheapest offer always lies some percent below the typical price, so a smaller real rise would never pass;
    /// that one has to hold for hours instead (<see cref="SteadyOffers"/>).
    /// </summary>
    [Range(0, 1000)]
    public int ConfirmedByOffersAbovePercent { get; set; }

    /// <summary>How long the price has to hold at both ends of the day in such a game.</summary>
    [Required]
    public MoversSteadyPriceOptions SteadyOffers { get; set; } = new();

    /// <summary>The filters of a game without an entry in <c>Movers:Games</c>.</summary>
    [Required]
    public MoversGameOptions OtherGames { get; set; } = new();

    /// <summary>These emails are alerts, for an account. The link that stops them needs the secret of the unsubscribe links.</summary>
    public static bool IsOn(IConfiguration configuration) =>
        configuration.GetValue<bool>(AccountsOptions.FeatureKey) && configuration.GetValue<bool>(AlertsOptions.FeatureKey)
        && !string.IsNullOrEmpty(configuration[$"{NewsletterOptions.SectionName}:{nameof(NewsletterOptions.UnsubscribeTokenSecret)}"]);
}
