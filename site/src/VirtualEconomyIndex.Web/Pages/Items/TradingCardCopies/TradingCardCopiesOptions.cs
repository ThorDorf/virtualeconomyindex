namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardCopies;

/// <summary>The section <c>TradingCardCopies</c>.</summary>
public sealed class TradingCardCopiesOptions
{
    public const string SectionName = "TradingCardCopies";

    /// <summary>The article that shows how to tell the cards apart, by the end of the printed number: "/102" is the Base Set.</summary>
    public Dictionary<string, string> GuidesByNumberEnding { get; } = new(StringComparer.Ordinal);
}
