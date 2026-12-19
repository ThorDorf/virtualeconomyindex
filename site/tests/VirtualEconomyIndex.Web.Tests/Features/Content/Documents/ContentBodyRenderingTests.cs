using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Web.Tests.Components.AdvertisingSlot;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

/// <summary>Renders <c>_ContentBody</c> in the real host and checks where the <c>InContent</c> slots land.</summary>
public sealed class ContentBodyRenderingTests : IClassFixture<ContentBodyRenderingTests.Host>
{
    private readonly Host host;

    public ContentBodyRenderingTests(Host host)
    {
        this.host = host;
    }

    [Theory]
    [InlineData(4, 2, new string[0])]
    [InlineData(6, 2, new[] { "5" })]
    [InlineData(12, 2, new[] { "5", "10" })]
    [InlineData(12, 1, new[] { "5" })]
    [InlineData(12, 0, new string[0])]
    public async Task Slots_are_written_after_the_fifth_and_the_tenth_paragraph(int paragraphCount, int slotCount, string[] paragraphsBeforeSlots)
    {
        var html = await host.Factory.GetStringAsync($"{ContentBodyProbePage.RoutePath}?paragraphs={paragraphCount}&slots={slotCount}");

        var body = new HtmlParser().ParseDocument(html).QuerySelector("[data-test=body]")!;
        var slots = body.QuerySelectorAll(".advertising-slot");
        Assert.All(slots, slot => Assert.Equal("in-content", slot.GetAttribute("data-advertising-slot")));
        Assert.Equal(paragraphsBeforeSlots, slots.Select(slot => slot.PreviousElementSibling!.GetAttribute("data-paragraph")!).ToArray());
        Assert.Equal(paragraphCount, body.QuerySelectorAll("p[data-paragraph]").Length);
        Assert.Equal(paragraphCount + 1 + slots.Length, body.Children.Length);
    }

    [Fact]
    public async Task Segment_html_is_written_as_built_and_its_encoded_text_stays_encoded()
    {
        var html = await host.Factory.GetStringAsync($"{ContentBodyProbePage.RoutePath}?paragraphs=1&slots=0");

        Assert.Contains("<h2 id=\"start\">Start</h2>", html, StringComparison.Ordinal);
        Assert.Contains("<p data-paragraph=\"1\">Text &lt;b&gt;.</p>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_partial_segment_is_rendered_with_its_model()
    {
        var html = await host.Factory.GetStringAsync($"{ContentBodyProbePage.RoutePath}?paragraphs=1&slots=0&partial=1");

        var body = new HtmlParser().ParseDocument(html).QuerySelector("[data-test=body]")!;
        var slot = Assert.Single(body.QuerySelectorAll(".advertising-slot"));
        Assert.Equal("rail", slot.GetAttribute("data-advertising-slot"));
    }

    public sealed class Host : IDisposable
    {
        public AdvertisingSlotWebApplicationFactory Factory { get; } = new();

        public void Dispose() => Factory.Dispose();
    }
}
