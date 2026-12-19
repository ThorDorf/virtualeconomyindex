using System.Reflection;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.OrderNeutrality;

/// <summary>
/// The comparison read models carry no affiliate, sponsorship, featured or partner data, so nothing that is paid can reach the
/// order, the tie-break, the highlight or the "Lowest" badge of a comparison table (plan section 5.2 rule 7, decision MON-5).
/// The types are listed by name; the test never enumerates a namespace.
/// </summary>
public sealed class ComparisonReadModelShapeTests
{
    private static readonly string[] ForbiddenNameParts = ["Affiliate", "Sponsored", "Featured", "Partner"];

    private static readonly Type[] ComparisonReadModelTypes =
    [
        typeof(MarketplaceComparisonReadModel),
        typeof(MarketplaceComparisonRowReadModel),
        typeof(PriceReadModel),
    ];

    [Fact]
    public void Comparison_read_models_have_no_property_named_after_affiliate_sponsorship_or_partnership()
    {
        var offendingMembers = new List<string>();

        foreach (var readModelType in ComparisonReadModelTypes)
        {
            foreach (var property in readModelType.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                AddIfForbidden(offendingMembers, readModelType, property.Name);
            }

            foreach (var parameter in GetPrimaryConstructorParameterNames(readModelType))
            {
                AddIfForbidden(offendingMembers, readModelType, parameter);
            }
        }

        Assert.Empty(offendingMembers);
    }

    [Fact]
    public void Comparison_query_returns_only_the_listed_read_models()
    {
        var getMethod = typeof(IMarketplaceComparisonQuery).GetMethod(nameof(IMarketplaceComparisonQuery.GetAsync));

        Assert.NotNull(getMethod);
        Assert.Equal(typeof(Task<MarketplaceComparisonReadModel>), getMethod.ReturnType);
        var rowsProperty = typeof(MarketplaceComparisonReadModel).GetProperty(nameof(MarketplaceComparisonReadModel.Rows));
        Assert.NotNull(rowsProperty);
        Assert.Equal(typeof(MarketplaceComparisonRowReadModel), rowsProperty.PropertyType.GetGenericArguments()[0]);
    }

    private static void AddIfForbidden(List<string> offendingMembers, Type readModelType, string memberName)
    {
        if (ForbiddenNameParts.Any(part => memberName.Contains(part, StringComparison.OrdinalIgnoreCase)))
        {
            offendingMembers.Add($"{readModelType.Name}.{memberName}");
        }
    }

    private static IEnumerable<string> GetPrimaryConstructorParameterNames(Type readModelType) =>
        readModelType.GetConstructors().SelectMany(constructor => constructor.GetParameters()).Select(parameter => parameter.Name ?? string.Empty);
}
