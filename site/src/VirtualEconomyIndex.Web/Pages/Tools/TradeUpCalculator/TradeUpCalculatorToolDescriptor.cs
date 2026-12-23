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

    public DateOnly LastModifiedOn => new(2026, 12, 23);

    public int? Tint => 1;

    public string? ImageKey => "object:card-red";
}
