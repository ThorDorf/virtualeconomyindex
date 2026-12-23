namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>A set of a hero with the cheapest offer for each part, in United States dollars. The whole set is the same set sold as one item, when it has an offer.</summary>
public sealed record HeroOutfitReadModel(string Hero, string SetName, IReadOnlyList<HeroOutfitPartReadModel> Parts, HeroOutfitPartReadModel? WholeSet)
{
    public decimal TotalPrice => Parts.Sum(part => part.LowestPrice);
}

public sealed record HeroOutfitPartReadModel(string Name, string PagePath, string ImageSourceUrl, decimal LowestPrice, string MarketplaceName);
