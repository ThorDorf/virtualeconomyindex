using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob;

public static class DataRetentionJobServiceCollectionExtensions
{
    public static IServiceCollection AddDataRetentionJob(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<DataRetentionJobOptions>()
            .Bind(configuration.GetSection(DataRetentionJobOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services
            .AddOptions<NewsletterConfirmationOptions>()
            .Bind(configuration.GetSection(NewsletterConfirmationOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddRetentionDeleter();
        AddRule<PriceObservationRetentionRule>(services);
        AddRule<HourlyPriceRollupRetentionRule>(services);
        AddRule<HourlyReferencePriceRetentionRule>(services);
        AddRule<JobRunRetentionRule>(services);
        AddRule<CacheInvalidationEventRetentionRule>(services);
        AddRule<HourlyIndexValueRetentionRule>(services);
        AddRule<IntradayMarketCapitalisationSnapshotRetentionRule>(services);
        AddRule<AlertEventRetentionRule>(services);
        AddRule<AffiliateClickRetentionRule>(services);
        AddRule<NotificationOutboxRetentionRule>(services);
        AddRule<MagicLinkTokenRetentionRule>(services);
        AddRule<BillingWebhookEventRetentionRule>(services);
        AddRule<AccountDeletionRetentionRule>(services);
        AddRule<NotificationThrottleCounterRetentionRule>(services);
        AddRule<ExportUsageCounterRetentionRule>(services);
        AddRule<InventoryImportRetentionRule>(services);
        AddRule<NewsletterSubscriptionRetentionRule>(services);
        AddRule<ApplicationLogRetentionRule>(services);
        services.AddBackgroundJob<DataRetentionJob>();
        return services;
    }

    private static void AddRule<TRule>(IServiceCollection services)
        where TRule : class, IRetentionRule
    {
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IRetentionRule, TRule>());
    }
}
