using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.CaseExpectedValue;

public sealed class CaseExpectedValueToolDescriptor : IToolDescriptor
{
    public string ToolSlug => CaseExpectedValueModel.Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(CaseExpectedValueModel);

    public int Order => 40;

    public IReadOnlyList<string> RelatedToolSlugs { get; } = ["profit-calculator", "trade-up-calculator"];

    public IReadOnlyList<string> RelatedGlossarySlugs { get; } = ["expected-value", "return-on-investment", "case-key"];

    public string? MethodologySlug => "case-expected-value";

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 22);

    public int? Tint => 3;

    public string? ImageKey => "object:key-gold";
}
