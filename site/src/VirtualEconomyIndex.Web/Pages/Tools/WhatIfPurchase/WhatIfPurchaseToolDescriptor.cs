using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;

/// <summary>The tool in one of the games of <see cref="WhatIfPurchaseOptions.Games"/>.</summary>
public sealed class WhatIfPurchaseToolDescriptor(string gameSlug) : IToolDescriptor
{
    public string ToolSlug => WhatIfPurchaseModel.Slug;

    public string GameSlug => gameSlug;

    public string TitleResourceKey => "Heading";

    public string SummaryResourceKey => "Purpose";

    public Type ResourceType => typeof(WhatIfPurchaseModel);

    public int Order => 5;

    public DateOnly LastModifiedOn { get; } = new(2026, 12, 23);

    public int? Tint => 2;

    public string? ImageKey => "object:coins-gold";
}
