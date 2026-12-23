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

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 23);

    public int? Tint => 5;

    public string? ImageKey => "object:crate-green";
}
