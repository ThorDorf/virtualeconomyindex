namespace VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;

/// <summary>The one place where tool pages read marketplace fees (technical decision TECH-13: no fee is a constant in code).</summary>
public interface IToolMarketplaceFeeProvider
{
    /// <summary>Every displayed marketplace, sorted by <see cref="ToolMarketplaceFee.Name"/>.</summary>
    IReadOnlyList<ToolMarketplaceFee> GetAll();

    /// <summary>The marketplace with this slug, or <see langword="null"/> when it is unknown or hidden.</summary>
    ToolMarketplaceFee? FindBySlug(string slug);
}
