using Microsoft.Extensions.Options;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>
/// Deletes rows of <c>newsletter_subscriptions</c> that were never confirmed within <c>Newsletter:ConfirmationExpiryHours</c>,
/// and <c>Unsubscribed</c> rows once the proof of consent has been kept <c>Retention:NewsletterConsentProofDays</c>
/// (data model section 2.5, data sources section 8.1).
/// </summary>
public sealed class NewsletterSubscriptionRetentionRule(
    MySqlDataSource dataSource,
    IOptions<DataRetentionJobOptions> retentionOptions,
    IOptions<NewsletterConfirmationOptions> newsletterOptions) : SqlRetentionRule(dataSource)
{
    public override string TableName => "newsletter_subscriptions";

    protected override string Statement =>
        "DELETE FROM newsletter_subscriptions WHERE "
        + "(status = 'PendingConfirmation' AND COALESCE(confirmation_sent_at_utc, created_at_utc) < @confirmationCutoff) "
        + "OR (status = 'Unsubscribed' AND unsubscribed_at_utc IS NOT NULL AND unsubscribed_at_utc < @proofCutoff) "
        + "LIMIT @batchSize";

    protected override void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc)
    {
        parameters.AddWithValue("@confirmationCutoff", nowUtc.AddHours(-newsletterOptions.Value.ConfirmationExpiryHours));
        parameters.AddWithValue("@proofCutoff", nowUtc.AddDays(-retentionOptions.Value.NewsletterConsentProofDays));
    }
}
