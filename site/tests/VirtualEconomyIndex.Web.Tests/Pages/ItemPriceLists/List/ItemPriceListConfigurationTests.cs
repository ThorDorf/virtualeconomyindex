using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists.List;

/// <summary>The shipped lists are complete: a missing text would show its key on the page.</summary>
public sealed class ItemPriceListConfigurationTests
{
    private static readonly string[] RequiredTexts = ["LinkText", "Choice", "Action", "Heading", "Introduction", "PageTitle", "PageDescription"];

    [Fact]
    public void Every_list_has_its_texts_and_no_item_twice()
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var text = scope.ServiceProvider.GetRequiredService<IStringLocalizer<ItemPriceListModel>>();
        var lists = scope.ServiceProvider.GetRequiredService<IOptions<ItemPriceListOptions>>().Value.Games["osrs"].Lists;

        Assert.Equal(["most-traded", "prayer-training", "runes", "raid-gear", "herblore-supplies"], lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key));
        foreach (var (slug, list) in lists)
        {
            Assert.All(
                RequiredTexts,
                key => Assert.False(text[slug + "." + key].ResourceNotFound, slug + "." + key));
            Assert.InRange(text[slug + ".PageDescription"].Value.Length, 120, 155);
            Assert.Equal(list.Items.Count, list.Items.Select(item => item.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
        }

        Assert.All(lists["prayer-training"].Items, item => Assert.True(item.Experience > 0m, item.Name));
    }
}
