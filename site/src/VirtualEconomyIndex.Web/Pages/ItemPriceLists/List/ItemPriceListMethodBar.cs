namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>What the highest level costs with one training method.</summary>
/// <param name="Name">The method.</param>
/// <param name="CostText">The cost with its cheapest item that is traded enough.</param>
/// <param name="Note">The item, and how many of it.</param>
/// <param name="LengthPercent">The cost as a share of the most expensive method, 0 to 100.</param>
public sealed record ItemPriceListMethodBar(string Name, string CostText, string Note, int LengthPercent)
{
    /// <summary>The cost, by which the level bar scales <see cref="CostText"/>; below zero when the method earns gold.</summary>
    public required decimal Cost { get; init; }

    /// <summary>The number of items <see cref="Note"/> begins with.</summary>
    public required decimal Units { get; init; }

    /// <summary>The level the method needs, or null when it is not known.</summary>
    public int? RequiredLevel { get; init; }
}
