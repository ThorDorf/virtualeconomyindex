using System.Reflection;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class WebPageTypesTests
{
    // The rows of the table "Page types, cache policies and slots" in docs/tasks/WEB-pages.md, in table order.
    private static readonly string[] TableNames =
    [
        "Home", "GameHub", "ItemList", "ContainerList", "CollectionList", "Movers", "AllItems", "Item", "Variant", "Case",
        "Collection", "MarketplaceList", "MarketplaceProfile", "MarketplaceComparison", "IndexList", "Index", "Statistics",
        "Release", "Article", "Glossary", "Methodology", "EditorialHub", "Author", "Company", "Legal", "Pricing", "SearchResults",
    ];

    [Fact]
    public void The_constants_are_exactly_the_names_of_the_table_and_each_value_equals_its_name()
    {
        var constants = typeof(WebPageTypes)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string))
            .ToDictionary(field => field.Name, field => (string)field.GetRawConstantValue()!);

        Assert.Equal(TableNames.Order(StringComparer.Ordinal), constants.Keys.Order(StringComparer.Ordinal));
        Assert.All(constants, constant => Assert.Equal(constant.Key, constant.Value));
    }

    [Fact]
    public void All_lists_every_page_type_once_in_table_order()
    {
        Assert.Equal(TableNames, WebPageTypes.All);
    }
}
