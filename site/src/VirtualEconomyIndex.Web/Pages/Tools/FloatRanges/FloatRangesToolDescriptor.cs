using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.FloatRanges;

public sealed class FloatRangesToolDescriptor : IToolDescriptor
{
    public string ToolSlug => FloatRangesModel.Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(FloatRangesModel);

    public int Order => 20;

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 23);

    public int? Tint => 9;

    public string? ImageKey => "object:gem-blue";
}
