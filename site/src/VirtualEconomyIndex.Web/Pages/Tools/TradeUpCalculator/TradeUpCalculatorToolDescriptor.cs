using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

public sealed class TradeUpCalculatorToolDescriptor : IToolDescriptor
{
    public const string Slug = "trade-up-calculator";

    public string ToolSlug => Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(TradeUpCalculatorModel);

    public int Order => 60;

    public IReadOnlyList<string> RelatedToolSlugs { get; } = ["float-ranges", "steam-fee-calculator"];

    public IReadOnlyList<string> RelatedGlossarySlugs { get; } = ["trade-up-contract", "float-value", "rarity-grade"];

    public string? MethodologySlug => "reference-price";

    public DateOnly LastModifiedOn => new(2026, 12, 22);

    public int? Tint => 1;

    public string? ImageKey => "object:card-red";
}
