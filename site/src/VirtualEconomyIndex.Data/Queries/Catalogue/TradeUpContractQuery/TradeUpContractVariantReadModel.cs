using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One exterior of a candidate with its reference price, or <c>null</c> when it has none.</summary>
public sealed record TradeUpContractVariantReadModel(Exterior Exterior, bool IsStatTrak, PriceReadModel? ReferencePrice);
