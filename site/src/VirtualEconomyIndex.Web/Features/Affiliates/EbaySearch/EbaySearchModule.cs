using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.Affiliates.EbaySearch;

/// <summary>Registers the link from a card page to eBay.</summary>
public sealed class EbaySearchModule : IFeatureModule
{
    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<EbaySearchOptions>()
            .Bind(configuration.GetSection(EbaySearchOptions.SectionName))
            .Validate(
                options => options.CampaignIdentifier.Length == 0
                    || (options.CampaignIdentifier.All(char.IsAsciiDigit) && options.UrlTemplate.StartsWith("https://", StringComparison.Ordinal)
                        && options.UrlTemplate.Contains("{query}", StringComparison.Ordinal) && options.UrlTemplate.Contains("{campaign}", StringComparison.Ordinal)),
                "EbaySearch:CampaignIdentifier must be digits, and EbaySearch:UrlTemplate an https address with {query} and {campaign}.")
            .ValidateOnStart();
        services.TryAddSingleton<EbaySearchLinkBuilder>();
    }
}
