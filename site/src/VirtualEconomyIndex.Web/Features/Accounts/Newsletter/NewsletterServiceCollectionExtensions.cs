using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

public static class NewsletterServiceCollectionExtensions
{
    private const int MinimumSecretLength = 32;

    public static IServiceCollection AddNewsletter(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        services
            .AddOptions<NewsletterOptions>()
            .Bind(configuration.GetSection(NewsletterOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => !configuration.GetValue<bool>(NewsletterOptions.FeatureKey) || options.UnsubscribeTokenSecret.Length >= MinimumSecretLength,
                "Features:Newsletter is on, but Newsletter:UnsubscribeTokenSecret has fewer than 32 characters.")
            .ValidateOnStart();
        services.TryAddSingleton<NewsletterTokens>();
        services.TryAddScoped<INewsletterService, NewsletterService>();
        services.TryAddScoped<WeeklyEmailContentReader>();
        services.TryAddScoped<WeeklyWatchlistReader>();
        services.TryAddScoped<WeeklyEmailComposer>();
        services.TryAddScoped<WeeklyEmailEditor>();
        services.AddScoped<INavigationEntryProvider, NewsletterNavigationEntryProvider>();
        services.AddBackgroundJob<WeeklyEmailJob>();
        return services;
    }
}
