using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.SteamFeeCalculator;

public sealed class SteamFeeCalculatorToolDescriptor : IToolDescriptor
{
    public string ToolSlug => SteamFeeCalculatorModel.Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(SteamFeeCalculatorModel);

    public int Order => 10;

    public IReadOnlyList<string> RelatedToolSlugs { get; } = ["profit-calculator", "float-ranges"];

    public IReadOnlyList<string> RelatedGlossarySlugs { get; } = ["steam-market-fee", "steam-wallet", "cash-out"];

    public string? MethodologySlug => null;

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 22);

    public int? Tint => 7;

    public string? ImageKey => "object:coin-teal";
}
