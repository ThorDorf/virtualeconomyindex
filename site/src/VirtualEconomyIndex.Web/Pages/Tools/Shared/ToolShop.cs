namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>One marketplace button below a tool, printed by <c>_ToolShops.cshtml</c>.</summary>
/// <param name="Name">What the button says first, such as "CSFloat" or "Buy on CSFloat".</param>
/// <param name="PriceText">The price there, as printed.</param>
/// <param name="Url">The way there: always through our own counting address, never a marketplace address.</param>
/// <param name="Rel">The <c>rel</c> value of the link.</param>
/// <param name="LabelText">The label of a link that earns us something, or null.</param>
public sealed record ToolShop(string Name, string PriceText, string Url, string Rel, string? LabelText);

/// <summary>The marketplaces of the item a tool is about.</summary>
/// <param name="Label">What the buttons do, such as "Buy it now".</param>
/// <param name="Shops">The buttons, the lowest price first.</param>
public sealed record ToolShops(string Label, IReadOnlyList<ToolShop> Shops);
