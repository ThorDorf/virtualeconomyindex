using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Features.Advertising.HousePromotions;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Advertising;

/// <summary>Task MON-012: what an empty slot shows of our own.</summary>
public sealed class HousePromotionTests
{
    [Fact]
    public void The_same_page_always_gives_the_same_promotion_and_pages_differ()
    {
        using var factory = new HostingWebApplicationFactory();

        var first = Paths().Select(path => Get(factory, path).Key).ToList();
        var second = Paths().Select(path => Get(factory, path).Key).ToList();

        Assert.Equal(first, second);
        Assert.Equal(["HigherOrLower", "Methodology", "TradeUp"], first.Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_slots_of_one_page_show_different_promotions()
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<IHousePromotionProvider>();
        var context = new ViewContext { HttpContext = new DefaultHttpContext() };

        var keys = Enumerable.Range(0, 3).Select(_ => provider.GetPromotion(AdvertisingSlotName.InContent, context).Key).ToList();

        Assert.Equal(3, keys.Distinct().Count());
    }

    [Fact]
    public void The_style_guide_keeps_the_promotion_of_the_design_document()
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var context = new ViewContext { HttpContext = new DefaultHttpContext() };
        context.HttpContext.Items[AdvertisingSlotOverride.ItemKey] = new AdvertisingSlotOverride(true, "None");

        Assert.Equal("CreateAlert", scope.ServiceProvider.GetRequiredService<IHousePromotionProvider>().GetPromotion(AdvertisingSlotName.Rail, context).Key);
    }

    [Fact]
    public void A_promotion_waits_for_its_feature()
    {
        using var factory = new HostingWebApplicationFactory(additionalSettings: new Dictionary<string, string?> { ["Features:Alerts"] = "true" });

        Assert.Contains("CreateAlert", Paths().Select(path => Get(factory, path).Key));
    }

    [Fact]
    public void A_page_is_not_offered_itself()
    {
        using var factory = new HostingWebApplicationFactory();

        Assert.All(Enum.GetValues<AdvertisingSlotName>(), slot => Assert.NotEqual("HigherOrLower", Get(factory, "/play/higher-or-lower/", slot).Key));
    }

    [Fact]
    public void Every_promotion_has_its_texts()
    {
        using var factory = new HostingWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var text = scope.ServiceProvider.GetRequiredService<IStringLocalizer<HousePromotionTexts>>();

        Assert.All(
            factory.Services.GetRequiredService<IOptions<HousePromotionOptions>>().Value.Promotions.Keys,
            key => Assert.All(["Heading", "Text", "Action"], part => Assert.False(text[key + "." + part].ResourceNotFound, key + "." + part)));
    }

    private static IEnumerable<string> Paths() => Enumerable.Range(0, 40).Select(number => $"/cs2/items/{number}/");

    private static HousePromotion Get(HostingWebApplicationFactory factory, string path, AdvertisingSlotName slot = AdvertisingSlotName.Rail)
    {
        using var scope = factory.Services.CreateScope();
        var context = new ViewContext { HttpContext = new DefaultHttpContext() };
        context.HttpContext.Request.Path = path;
        return scope.ServiceProvider.GetRequiredService<IHousePromotionProvider>().GetPromotion(slot, context);
    }
}
