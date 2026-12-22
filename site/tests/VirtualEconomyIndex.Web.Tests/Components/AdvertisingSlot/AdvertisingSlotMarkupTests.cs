using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Tests.Layout;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot;

/// <summary>The advertising slot container (design document section 3.5, decisions MON-4, MON-7 and HOST-2).</summary>
public sealed partial class AdvertisingSlotMarkupTests : IClassFixture<AdvertisingSlotMarkupTests.Hosts>
{
    private const string AllSlots = "Leaderboard,Rail,InContent,AfterContent,Anchor";

    private readonly Hosts hosts;

    public AdvertisingSlotMarkupTests(Hosts hosts)
    {
        this.hosts = hosts;
    }

    public static TheoryData<AdvertisingSlotName> Slots() => new(Enum.GetValues<AdvertisingSlotName>());

    public static TheoryData<AdvertisingSlotName> SlotsWithHousePromotion() =>
        new(Enum.GetValues<AdvertisingSlotName>().Where(slot => slot != AdvertisingSlotName.Anchor));

    /// <summary>
    /// Any element the slot view writes: its container, its parts (class names starting with <c>advertising-slot</c>) or
    /// its data attribute. The whole page text is not searched because the canonical link of the probe page contains
    /// the probe route <c>/testing/advertising-slot-probe/</c>.
    /// </summary>
    private const string SlotMarkupSelector = "[class*=advertising-slot], [data-advertising-slot]";

    [Fact]
    public async Task With_default_configuration_no_slot_writes_any_markup()
    {
        var html = await hosts.Default.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?slots={AllSlots}");

        var document = Parse(html);
        Assert.Empty(document.QuerySelectorAll(SlotMarkupSelector));
        Assert.Empty(document.QuerySelector("[data-test=slots]")!.ChildNodes);
    }

    [Fact]
    public async Task With_default_configuration_the_layout_has_its_regions_without_slots()
    {
        var document = Parse(await hosts.Default.GetStringAsync(LayoutProbePage.RoutePath));

        Assert.Empty(document.QuerySelectorAll(".advertising-slot"));
        Assert.Equal("page", document.QuerySelector("header.site-header")!.NextElementSibling!.ClassName);
        Assert.Equal("consent-banner", document.QuerySelector("footer.site-footer")!.NextElementSibling!.Id);
    }

    [Fact]
    public async Task A_slot_that_is_not_enabled_in_configuration_writes_no_markup()
    {
        var document = Parse(await hosts.LeaderboardOnly.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?slots=Rail,InContent,AfterContent,Anchor"));

        var slot = Assert.Single(document.QuerySelectorAll(".advertising-slot"));
        Assert.Equal("leaderboard", slot.GetAttribute("data-advertising-slot"));
        Assert.Empty(document.QuerySelector("[data-test=slots]")!.Children);
    }

    [Theory]
    [InlineData("Mobile", "advertising-slot advertising-slot--in-content advertising-slot--desktop-only")]
    [InlineData("Desktop", "advertising-slot advertising-slot--in-content advertising-slot--mobile-only")]
    public async Task A_slot_for_one_width_only_says_so_in_its_class(string switchedOff, string expectedClass)
    {
        var placement = $"Advertising:PageTypes:{AdvertisingSlotProbePage.PageType}:InContent:";
        using var host = new AdvertisingSlotWebApplicationFactory(new Dictionary<string, string?>
        {
            ["Advertising:Enabled"] = "true",
            ["Advertising:Slots:InContent:Enabled"] = "true",
            [placement + "Desktop"] = "true",
            [placement + "Mobile"] = "true",
            [placement + switchedOff] = "false",
        });

        var document = Parse(await host.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?layout=0&slots=InContent"));

        Assert.Equal(expectedClass, Assert.Single(document.QuerySelectorAll(".advertising-slot")).ClassName);
    }

    [Fact]
    public async Task No_slot_is_written_when_advertising_is_switched_off_even_if_the_slot_is_enabled()
    {
        var document = Parse(await hosts.SlotsEnabledAdvertisingOff.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?slots={AllSlots}"));

        Assert.Empty(document.QuerySelectorAll(".advertising-slot"));
    }

    [Fact]
    public async Task The_layout_places_the_leaderboard_between_the_header_and_the_page()
    {
        var document = Parse(await hosts.HousePromotion.GetStringAsync(LayoutProbePage.RoutePath));

        var leaderboard = document.QuerySelector("header.site-header")!.NextElementSibling!;
        Assert.Equal("advertising-slot advertising-slot--leaderboard", leaderboard.ClassName);
        Assert.Equal("page", leaderboard.NextElementSibling!.ClassName);
        Assert.Equal(["a.skip-link", "header.site-header", "div.advertising-slot advertising-slot--leaderboard", "div.page"], document.Body!.Children.Take(4).Select(Describe));
    }

    [Fact]
    public async Task The_layout_places_the_anchor_after_the_footer_when_a_network_is_named()
    {
        var document = Parse(await hosts.Network.GetStringAsync(LayoutProbePage.RoutePath));

        var anchor = document.QuerySelector("footer.site-footer")!.NextElementSibling!;
        Assert.Equal("advertising-slot advertising-slot--anchor", anchor.ClassName);
        Assert.Equal("consent-banner", anchor.NextElementSibling!.Id);
    }

    [Fact]
    public async Task The_anchor_is_not_rendered_with_the_house_promotion()
    {
        var document = Parse(await hosts.HousePromotion.GetStringAsync(LayoutProbePage.RoutePath));
        var probe = Parse(await hosts.HousePromotion.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?layout=0&slots=Anchor"));

        Assert.Empty(document.QuerySelectorAll(".advertising-slot--anchor"));
        Assert.Empty(probe.QuerySelectorAll(".advertising-slot"));
    }

    [Fact]
    public async Task Hide_advertising_in_view_data_removes_every_slot()
    {
        var document = Parse(await hosts.Network.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?hide=1&slots={AllSlots}"));

        Assert.Empty(document.QuerySelectorAll(".advertising-slot"));
    }

    [Fact]
    public async Task The_server_never_reads_the_advertising_free_cookie()
    {
        var path = $"{AdvertisingSlotProbePage.RoutePath}?slots=Rail,InContent,AfterContent";

        var withoutCookie = await hosts.Network.GetStringAsync(path);
        var withCookie = await hosts.Network.GetStringAsync(path, "advertising-free=1");

        Assert.Equal(withoutCookie, withCookie);
        Assert.Equal(5, Parse(withCookie).QuerySelectorAll(".advertising-slot").Length);
    }

    [Theory]
    [MemberData(nameof(Slots))]
    public async Task The_override_not_rendered_writes_no_markup(AdvertisingSlotName slot)
    {
        var html = await hosts.HousePromotion.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?layout=0&mode=none&slots={slot}");

        Assert.Empty(Parse(html).QuerySelectorAll(SlotMarkupSelector));
    }

    [Theory]
    [MemberData(nameof(SlotsWithHousePromotion))]
    public async Task The_house_promotion_mode_shows_the_promotion_in_the_creative_box(AdvertisingSlotName slot)
    {
        var container = await LoadSingleSlotAsync(slot, "house");

        var kebabName = AdvertisingSlotViewComponent.ToKebabName(slot);
        Assert.Equal("DIV", container.TagName);
        Assert.Equal($"advertising-slot advertising-slot--{kebabName}", container.ClassName);
        Assert.Equal(kebabName, container.GetAttribute("data-advertising-slot"));
        Assert.Equal(["p.advertising-slot__label", "div.advertising-slot__creative"], container.Children.Select(Describe));
        Assert.Equal("From Virtual Economy Index", container.QuerySelector(".advertising-slot__label")!.TextContent);

        var promotion = container.QuerySelector(".advertising-slot__creative > .advertising-slot__promotion")!;
        Assert.False(promotion.HasAttribute("hidden"));
        AssertPromotionContent(promotion);
        Assert.Null(container.QuerySelector("button"));
    }

    [Theory]
    [MemberData(nameof(Slots))]
    public async Task The_network_mode_shows_an_empty_box_with_the_promotion_hidden(AdvertisingSlotName slot)
    {
        var container = await LoadSingleSlotAsync(slot, "network");

        var kebabName = AdvertisingSlotViewComponent.ToKebabName(slot);
        Assert.Equal($"advertising-slot advertising-slot--{kebabName}", container.ClassName);
        Assert.Equal(kebabName, container.GetAttribute("data-advertising-slot"));
        Assert.Equal("Advertisement", container.QuerySelector(".advertising-slot__label")!.TextContent);

        var creative = container.QuerySelector(".advertising-slot__creative")!;
        var promotion = Assert.Single(creative.Children);
        Assert.Equal("advertising-slot__promotion", promotion.ClassName);
        Assert.True(promotion.HasAttribute("hidden"));
        AssertPromotionContent(promotion);

        var closeButton = container.QuerySelector("button");
        if (slot == AdvertisingSlotName.Anchor)
        {
            Assert.NotNull(closeButton);
            Assert.Equal("advertising-slot__close", closeButton.ClassName);
            Assert.Equal("button", closeButton.GetAttribute("type"));
            Assert.Equal("Close advertisement", closeButton.GetAttribute("aria-label"));
            Assert.NotNull(closeButton.QuerySelector("svg"));
            Assert.Equal(["p.advertising-slot__label", "div.advertising-slot__creative", "button.advertising-slot__close"], container.Children.Select(Describe));
        }
        else
        {
            Assert.Null(closeButton);
            Assert.Equal(["p.advertising-slot__label", "div.advertising-slot__creative"], container.Children.Select(Describe));
        }
    }

    [Fact]
    public async Task The_override_replaces_configuration_and_hide_advertising()
    {
        var document = Parse(await hosts.Default.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?mode=house&hide=1&slots=InContent"));

        Assert.Equal(["leaderboard", "in-content"], document.QuerySelectorAll(".advertising-slot").Select(slot => slot.GetAttribute("data-advertising-slot")));
    }

    [Fact]
    public async Task Configuration_with_a_named_network_renders_every_enabled_slot_in_network_mode()
    {
        var document = Parse(await hosts.Network.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?layout=0&slots={AllSlots}"));

        var slots = document.QuerySelectorAll(".advertising-slot").ToList();
        Assert.Equal(["leaderboard", "rail", "in-content", "after-content", "anchor"], slots.Select(slot => slot.GetAttribute("data-advertising-slot")));
        Assert.All(slots, slot => Assert.Equal("Advertisement", slot.QuerySelector(".advertising-slot__label")!.TextContent));
        Assert.All(slots, slot => Assert.True(slot.QuerySelector(".advertising-slot__promotion")!.HasAttribute("hidden")));
    }

    [Fact]
    public void The_built_style_sheet_hides_every_slot_under_the_advertising_free_attribute()
    {
        var styleSheet = File.ReadAllText(Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot", "styles", "site.css"));
        var collapsed = Whitespace().Replace(styleSheet, " ");

        Assert.Contains("[data-advertising-free] .advertising-slot{display:none}", collapsed, StringComparison.Ordinal);
    }

    private static void AssertPromotionContent(IElement promotion)
    {
        Assert.Equal("Get an alert when a price moves", promotion.QuerySelector("p.advertising-slot__heading")!.TextContent);
        Assert.Equal("Free, by email, for any item.", promotion.QuerySelector("p.advertising-slot__text")!.TextContent);
        var action = promotion.QuerySelector("a")!;
        Assert.Equal("Create alert", action.TextContent.Trim());
        Assert.Equal(DefaultHousePromotionProvider.ActionUrl, action.GetAttribute("href"));
        Assert.Contains("button--tertiary", action.ClassList);
    }

    private async Task<IElement> LoadSingleSlotAsync(AdvertisingSlotName slot, string mode)
    {
        var document = Parse(await hosts.Default.GetStringAsync($"{AdvertisingSlotProbePage.RoutePath}?layout=0&mode={mode}&slots={slot}"));
        return Assert.Single(document.QuerySelectorAll(".advertising-slot"));
    }

    private static IHtmlDocument Parse(string html) => new HtmlParser().ParseDocument(html);

    private static string Describe(IElement element) =>
        element.Id is { Length: > 0 } id ? $"{element.LocalName}#{id}" : $"{element.LocalName}.{element.ClassName}";

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();

    /// <summary>One host per configuration under test.</summary>
    public sealed class Hosts : IDisposable
    {
        private readonly Lazy<AdvertisingSlotWebApplicationFactory> defaultHost = new(() => new AdvertisingSlotWebApplicationFactory());
        private readonly Lazy<AdvertisingSlotWebApplicationFactory> housePromotion = new(() => Create(enabled: true, network: "None", AllSlots));
        private readonly Lazy<AdvertisingSlotWebApplicationFactory> network = new(() => Create(enabled: true, network: "AdSense", AllSlots));
        private readonly Lazy<AdvertisingSlotWebApplicationFactory> leaderboardOnly = new(() => Create(enabled: true, network: "None", "Leaderboard"));
        private readonly Lazy<AdvertisingSlotWebApplicationFactory> slotsEnabledAdvertisingOff = new(() => Create(enabled: false, network: "None", AllSlots));

        public AdvertisingSlotWebApplicationFactory Default => defaultHost.Value;

        public AdvertisingSlotWebApplicationFactory HousePromotion => housePromotion.Value;

        public AdvertisingSlotWebApplicationFactory Network => network.Value;

        public AdvertisingSlotWebApplicationFactory LeaderboardOnly => leaderboardOnly.Value;

        public AdvertisingSlotWebApplicationFactory SlotsEnabledAdvertisingOff => slotsEnabledAdvertisingOff.Value;

        public void Dispose()
        {
            foreach (var host in new[] { defaultHost, housePromotion, network, leaderboardOnly, slotsEnabledAdvertisingOff })
            {
                if (host.IsValueCreated)
                {
                    host.Value.Dispose();
                }
            }
        }

        private static AdvertisingSlotWebApplicationFactory Create(bool enabled, string network, string slotNames)
        {
            var settings = new Dictionary<string, string?>
            {
                ["Advertising:Enabled"] = enabled ? "true" : "false",
                ["Advertising:Network"] = network,
                ["Advertising:Networks:AdSense:PublisherIdentifier"] = "pub-0000000000000000",
            };
            foreach (var slotName in slotNames.Split(','))
            {
                settings[$"Advertising:Slots:{slotName}:Enabled"] = "true";
                settings[$"Advertising:PageTypes:{AdvertisingSlotProbePage.PageType}:{slotName}:Desktop"] = "true";
                settings[$"Advertising:PageTypes:{AdvertisingSlotProbePage.PageType}:{slotName}:Mobile"] = "true";
            }

            return new AdvertisingSlotWebApplicationFactory(settings);
        }
    }
}
