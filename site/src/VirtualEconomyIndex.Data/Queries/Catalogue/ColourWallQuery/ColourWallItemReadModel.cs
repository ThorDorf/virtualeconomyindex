using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One item of a colour wall. The price is the reference price of the default variant; the colour always has a value.</summary>
public sealed record ColourWallItemReadModel(string Name, string PagePath, ItemColourAttributes Colour, decimal Price);
