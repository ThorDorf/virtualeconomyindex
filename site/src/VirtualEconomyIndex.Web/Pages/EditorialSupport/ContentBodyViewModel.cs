using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Pages.EditorialSupport;

/// <summary>
/// The model of <c>_ContentBody.cshtml</c>: a body and how many <c>InContent</c> advertising slots (0 to 2) it may hold.
/// The slots go after the fifth and the tenth paragraph segment.
/// </summary>
public sealed record ContentBodyViewModel
{
    /// <summary>The most <c>InContent</c> slots a body holds.</summary>
    public const int MaximumInContentSlotCount = 2;

    /// <summary>A slot follows every this many paragraph segments.</summary>
    public const int ParagraphsPerInContentSlot = 5;

    public ContentBodyViewModel(ContentBody body, int inContentSlotCount)
    {
        ArgumentNullException.ThrowIfNull(body);
        ArgumentOutOfRangeException.ThrowIfNegative(inContentSlotCount);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(inContentSlotCount, MaximumInContentSlotCount);

        Body = body;
        InContentSlotCount = inContentSlotCount;
        InContentSlotSegmentIndexes = PlanSlots(body, inContentSlotCount);
    }

    public ContentBody Body { get; }

    public int InContentSlotCount { get; }

    /// <summary>The indexes in <see cref="ContentBody.Segments"/> of the segments an <c>InContent</c> slot follows.</summary>
    public IReadOnlySet<int> InContentSlotSegmentIndexes { get; }

    private static HashSet<int> PlanSlots(ContentBody body, int inContentSlotCount)
    {
        var indexes = new HashSet<int>();
        var paragraphCount = 0;
        for (var index = 0; index < body.Segments.Count && indexes.Count < inContentSlotCount; index++)
        {
            if (body.Segments[index] is HtmlContentSegment { IsParagraph: true })
            {
                paragraphCount++;
                if (paragraphCount % ParagraphsPerInContentSlot == 0)
                {
                    indexes.Add(index);
                }
            }
        }

        return indexes;
    }
}
