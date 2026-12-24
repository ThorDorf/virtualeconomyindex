namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>A skin in one exterior with its price.</summary>
public sealed record LoadoutOffer(LoadoutSkin Skin, string Weapon, string Name, string Exterior, int Cents, string PagePath, string ImageSourceUrl)
{
    public decimal Price => Cents / 100m;
}
