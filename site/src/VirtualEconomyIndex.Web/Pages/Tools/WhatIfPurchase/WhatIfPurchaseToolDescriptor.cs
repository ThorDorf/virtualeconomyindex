using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

public sealed class WhatIfPurchaseToolDescriptor : IToolDescriptor
{
    public string ToolSlug => WhatIfPurchaseModel.Slug;

    public string GameSlug => "cs2";

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(WhatIfPurchaseModel);

    public int Order => 5;

    public IReadOnlyList<string> RelatedToolSlugs { get; } = ["profit-calculator", "steam-fee-calculator", "case-expected-value"];

    public IReadOnlyList<string> RelatedGlossarySlugs { get; } = ["reference-price", "daily-close", "return-on-investment"];

    public string? MethodologySlug => null;

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 22);

    public int? Tint => 2;

    public string? ImageKey => "object:coins-gold";
}
