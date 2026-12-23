using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Tools.HighAlchemy;

/// <summary>One item of the table.</summary>
/// <param name="Item">The item and what the spell gives for it.</param>
/// <param name="ProfitPerBuyLimit">What it earns until the buy limit starts again; null for an item that is hardly traded, because nobody can buy that many.</param>
public sealed record HighAlchemyRow(HighAlchemyItemReadModel Item, decimal? ProfitPerBuyLimit);
