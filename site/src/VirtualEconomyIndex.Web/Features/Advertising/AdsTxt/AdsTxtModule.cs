using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Advertising.AdsTxt;

public sealed class AdsTxtModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddOptions<AdsTxtOptions>()
            .Bind(configuration.GetSection(AdsTxtOptions.SectionName))
            .Validate(options => !string.IsNullOrWhiteSpace(options.OwnerDomain), "Advertising:AdsTxt:OwnerDomain is empty.")
            .Validate(options => options.Mode != AdsTxtMode.Inline || options.Lines.Any(line => !string.IsNullOrWhiteSpace(line)), "Advertising:AdsTxt:Lines needs a line in the mode Inline.")
            .Validate(
                options => options.Mode != AdsTxtMode.Redirect || (Uri.TryCreate(options.RedirectUrl, UriKind.Absolute, out var target) && target.Scheme == Uri.UriSchemeHttps),
                "Advertising:AdsTxt:RedirectUrl must be an absolute https address in the mode Redirect.")
            .ValidateOnStart();
    }
}
