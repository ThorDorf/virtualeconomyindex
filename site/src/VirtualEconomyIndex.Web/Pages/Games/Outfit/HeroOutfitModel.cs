namespace VirtualEconomyIndex.Web.Pages.Games.Outfit;

/// <summary>One complete set per hero; the first one is shown when the page opens.</summary>
public sealed record HeroOutfitsModel(IReadOnlyList<HeroOutfitModel> Outfits);

public sealed record HeroOutfitModel(string Hero, string SetName, string TotalText, IReadOnlyList<HeroOutfitPart> Parts, HeroOutfitPart? WholeSet);

public sealed record HeroOutfitPart(string Name, string Path, string ImageKey, string PriceText, string MarketplaceName, string? Tint);
