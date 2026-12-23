using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.ProfitCalculator;

public sealed class ProfitCalculatorToolDescriptor : IToolDescriptor
{
    public string ToolSlug => ProfitCalculatorModel.Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(ProfitCalculatorModel);

    public int Order => 30;

    public IReadOnlyList<string> RelatedToolSlugs { get; } = ["steam-fee-calculator", "case-expected-value"];

    public IReadOnlyList<string> RelatedGlossarySlugs { get; } = ["lowest-ask", "steam-wallet", "cash-out"];

    public string? MethodologySlug => null;

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 22);

    public int? Tint => 5;

    public string? ImageKey => "object:crate-green";
}
