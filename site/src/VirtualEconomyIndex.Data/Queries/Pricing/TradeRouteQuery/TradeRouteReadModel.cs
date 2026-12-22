#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One item bought for the lowest offer of one market and sold in another. <paramref name="Profit"/> is per piece, after the tax.</summary>
public sealed record TradeRouteReadModel(
    int VariantIdentifier,
    string ItemName,
    string PagePath,
    string BuyConnectorName,
    string BuyMarketName,
    decimal BuyPrice,
    string SellConnectorName,
    string SellMarketName,
    decimal SellPrice,
    decimal Profit,
    decimal? ReferencePrice);
