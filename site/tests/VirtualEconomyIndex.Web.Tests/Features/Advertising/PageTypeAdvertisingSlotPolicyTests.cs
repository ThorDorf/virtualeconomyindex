using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.AdvertisingSlot;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Advertising.SlotPolicy;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Advertising;

/// <summary>Task MON-002: which pages show a slot once advertising is on (decisions MON-4, MON-7 and HOST-2).</summary>
public sealed class PageTypeAdvertisingSlotPolicyTests : IClassFixture<PageTypeAdvertisingSlotPolicyTests.EverythingOn>
{
    private readonly IServiceProvider services;

    public PageTypeAdvertisingSlotPolicyTests(EverythingOn host)
    {
        services = host.Factory.Services;
    }

    public static TheoryData<string> ForbiddenPrefixes() => new(ForbiddenAdvertisingPaths.Prefixes);

    [Fact]
    public void A_page_shows_the_slots_of_its_type()
    {
        Assert.Equal([AdvertisingSlotName.Leaderboard, AdvertisingSlotName.InContent, AdvertisingSlotName.AfterContent, AdvertisingSlotName.Anchor], Shown("/", "Home"));
        Assert.Equal([AdvertisingSlotName.Rail, AdvertisingSlotName.AfterContent], Shown("/search/", "SearchResults"));
    }

    [Fact]
    public void A_page_without_a_known_type_shows_nothing()
    {
        Assert.Empty(Shown("/cs2/", null));
        Assert.Empty(Shown("/cs2/", "Nonsense"));
        Assert.Empty(Shown("/cs2/", "home"));
    }

    [Theory]
    [MemberData(nameof(ForbiddenPrefixes))]
    public void A_forbidden_page_shows_nothing_whatever_its_type(string prefix)
    {
        Assert.Empty(Shown(prefix, "Home"));
        Assert.Empty(Shown(prefix.TrimEnd('/').ToUpperInvariant(), "Home"));
        Assert.Empty(Shown(prefix + "page/", "Home"));
    }

    [Fact]
    public void An_error_page_and_a_page_that_hides_advertising_show_nothing()
    {
        Assert.Empty(Shown("/cs2/", "Home", context => context.HttpContext.Response.StatusCode = StatusCodes.Status404NotFound));
        Assert.Empty(Shown("/cs2/", "Home", context => context.ViewData[LayoutViewDataKeys.HideAdvertising] = true));
    }

    [Theory]
    [InlineData("Home", 1)]
    [InlineData("Item", 2)]
    public void A_page_repeats_the_slot_in_the_content_as_often_as_its_type_allows(string pageType, int expected)
    {
        using var scope = services.CreateScope();
        var policy = scope.ServiceProvider.GetRequiredService<IAdvertisingSlotPolicy>();
        var context = CreateViewContext("/cs2/", pageType);

        Assert.Equal(expected, Enumerable.Range(0, 4).Count(_ => policy.IsRendered(AdvertisingSlotName.InContent, context)));
    }

    [Fact]
    public void A_tool_has_its_leaderboard_on_wide_screens_only()
    {
        using var scope = services.CreateScope();
        var widths = scope.ServiceProvider.GetRequiredService<IAdvertisingSlotBreakpointProvider>();

        Assert.Equal(new AdvertisingSlotBreakpoints(true, false), widths.GetBreakpoints(AdvertisingSlotName.Leaderboard, CreateViewContext("/cs2/tools/x/", "Tool")));
        Assert.Equal(AdvertisingSlotBreakpoints.Both, widths.GetBreakpoints(AdvertisingSlotName.Leaderboard, CreateViewContext("/", "Home")));
    }

    private List<AdvertisingSlotName> Shown(string path, string? pageType, Action<ViewContext>? change = null)
    {
        using var scope = services.CreateScope();
        var policy = scope.ServiceProvider.GetRequiredService<IAdvertisingSlotPolicy>();
        var context = CreateViewContext(path, pageType);
        change?.Invoke(context);
        return [.. Enum.GetValues<AdvertisingSlotName>().Where(slot => policy.IsRendered(slot, context)).OrderBy(slot => Array.IndexOf(Order, slot))];
    }

    private static readonly AdvertisingSlotName[] Order =
        [AdvertisingSlotName.Leaderboard, AdvertisingSlotName.InContent, AdvertisingSlotName.Rail, AdvertisingSlotName.AfterContent, AdvertisingSlotName.Anchor];

    private static ViewContext CreateViewContext(string path, string? pageType)
    {
        var context = new ViewContext
        {
            HttpContext = new DefaultHttpContext(),
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        context.HttpContext.Request.Path = path;
        context.ViewData[LayoutViewDataKeys.PageType] = pageType;
        return context;
    }

    public sealed class EverythingOn : IDisposable
    {
        public HostingWebApplicationFactory Factory { get; } = new(additionalSettings: Enum.GetNames<AdvertisingSlotName>()
            .ToDictionary(slot => $"Advertising:Slots:{slot}:Enabled", _ => (string?)"true")
            .Append(new("Advertising:Enabled", "true"))
            .Append(new("Advertising:PageTypes:Item:InContent:MaximumPerPage", "2"))
            .ToDictionary());

        public void Dispose() => Factory.Dispose();
    }
}
