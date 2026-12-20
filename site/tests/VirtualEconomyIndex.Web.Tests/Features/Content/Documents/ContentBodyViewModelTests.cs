using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Documents;

public sealed class ContentBodyViewModelTests
{
    [Theory]
    [InlineData(4, 2, new int[0])]
    [InlineData(6, 2, new[] { 4 })]
    [InlineData(12, 2, new[] { 4, 9 })]
    [InlineData(12, 1, new[] { 4 })]
    [InlineData(12, 0, new int[0])]
    public void Slots_follow_the_fifth_and_the_tenth_paragraph_up_to_the_slot_count(int paragraphCount, int slotCount, int[] expectedIndexes)
    {
        var body = Body(Enumerable.Range(0, paragraphCount).Select(_ => Paragraph()).ToArray());

        var model = new ContentBodyViewModel(body, slotCount);

        Assert.Equal(expectedIndexes, model.InContentSlotSegmentIndexes.Order());
    }

    [Fact]
    public void Headings_lists_and_partials_are_not_counted_as_paragraphs()
    {
        // Segments: 0 heading, 1-3 paragraphs, 4 list, 5 partial, 6-7 paragraphs: the fifth paragraph is segment 7.
        var body = Body(
            Other(), Paragraph(), Paragraph(), Paragraph(), Other(), new PartialContentSegment("~/Pages/EditorialBlocks/Charts/_Chart.cshtml", new object()),
            Paragraph(), Paragraph(), Paragraph());

        var model = new ContentBodyViewModel(body, 2);

        Assert.Equal([7], model.InContentSlotSegmentIndexes);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void A_slot_count_outside_0_to_2_is_rejected(int slotCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ContentBodyViewModel(Body(Paragraph()), slotCount));
    }

    private static ContentBody Body(params ContentSegment[] segments) => new(segments, [], 0, []);

    private static HtmlContentSegment Paragraph() => new(new HtmlString("<p>Text.</p>"), IsParagraph: true);

    private static HtmlContentSegment Other() => new(new HtmlString("<h2>Heading</h2>"), IsParagraph: false);
}
