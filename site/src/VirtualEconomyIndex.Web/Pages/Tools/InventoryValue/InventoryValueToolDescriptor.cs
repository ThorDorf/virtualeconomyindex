using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.InventoryValue;

public sealed class InventoryValueToolDescriptor : IToolDescriptor
{
    public string ToolSlug => InventoryValueModel.Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(InventoryValueModel);

    public int Order => 1;

    public IReadOnlyList<string> RelatedToolSlugs { get; } = ["profit-calculator", "trade-up-calculator"];

    public IReadOnlyList<string> RelatedGlossarySlugs { get; } = ["reference-price", "steam-community-market", "liquidity"];

    public string? MethodologySlug => "reference-price";

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 22);

    public int? Tint => 7;
}
