using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

/// <summary>No user identifier exists in the click path (plan section 5.2 rule 4, decision HOST-2).</summary>
public sealed class AffiliateClickPrivacyTests
{
    [Fact]
    public void The_click_row_has_exactly_the_columns_of_data_model_section_2_6()
    {
        var names = typeof(AffiliateClick).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "AddressHash", "ClickedAtUtc", "CountryCode", "CreatedAtUtc", "DeviceClass", "Identifier", "IsAffiliateLink",
                "MarketplaceIdentifier", "PageType", "Placement", "VariantIdentifier",
            ],
            names);
    }

    [Fact]
    public void No_type_of_the_redirect_takes_a_user_or_a_claims_principal()
    {
        Type[] redirectTypes =
        [
            typeof(AffiliateRedirectEndpointModule), typeof(IAffiliateClickWriter), typeof(IAffiliateRedirectVariantResolver),
            typeof(DailySaltedAddressHasher), typeof(CrawlerUserAgentDetector), typeof(DeviceClassDetector), typeof(RefererPageTypeMapper),
        ];

        foreach (var type in redirectTypes)
        {
            var parameterTypes = type
                .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly)
                .SelectMany(method => method.GetParameters())
                .Select(parameter => parameter.ParameterType)
                .Concat(type.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.ParameterType));
            Assert.DoesNotContain(parameterTypes, parameterType => parameterType == typeof(System.Security.Claims.ClaimsPrincipal)
                || parameterType.Name.Contains("UserManager", StringComparison.Ordinal)
                || parameterType.Name.Contains("ApplicationUser", StringComparison.Ordinal));
        }
    }
}
