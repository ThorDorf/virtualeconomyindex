using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Channels.Email;

public static class EmailServiceCollectionExtensions
{
    /// <summary>Registers the email channel. With <c>Email:Provider</c> <c>Resend</c> the start fails without a key, so a missing key is seen at once.</summary>
    public static IServiceCollection AddEmailChannel(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services
            .AddOptions<EmailOptions>()
            .Bind(configuration.GetSection(EmailOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.Provider != EmailProvider.Resend || options.Resend.ApiKey.Length > 0, "Email:Provider is Resend, but Email:Resend:ApiKey is empty.")
            .Validate(options => Uri.TryCreate(options.Resend.BaseUrl, UriKind.Absolute, out var address) && address.Scheme == Uri.UriSchemeHttps, "Email:Resend:BaseUrl must be an https address.")
            .ValidateOnStart();
        services.TryAddSingleton<LogEmailTransport>();
        services.AddHttpClient<ResendEmailTransport>((serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<EmailOptions>>().Value;
            client.BaseAddress = new Uri(options.Resend.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });
        services.TryAddTransient<IEmailTransport>(serviceProvider => serviceProvider.GetRequiredService<IOptions<EmailOptions>>().Value.Provider switch
        {
            EmailProvider.Resend => serviceProvider.GetRequiredService<ResendEmailTransport>(),
            _ => serviceProvider.GetRequiredService<LogEmailTransport>(),
        });
        services.AddTransient<INotificationSender, EmailNotificationSender>();
        return services;
    }
}
