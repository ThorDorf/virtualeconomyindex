using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary><c>/my-steam-items/{code}/</c>: the picture a friend sent. Everything it says stands in the address, so it costs Steam nothing and works for good.</summary>
public sealed class SharedSteamItemsModel(
    MySteamItemsCardCode codes,
    MySteamItemsPicture picture,
    IOwnedItemsQuery items,
    IConfiguration configuration,
    IStringLocalizer<MySteamItemsModel> text) : PublicPageModel
{
    public string Code { get; private set; } = string.Empty;

    public MySteamItemsCard Card { get; private set; } = null!;

    public string Hue { get; private set; } = string.Empty;

    public string Alternative => text["SharedAlternative", MySteamItemsPicture.Money(Card.Cash)].Value;

    public IStringLocalizer<MySteamItemsModel> Text => text;

    public async Task<IActionResult> OnGetAsync(string code, CancellationToken cancellationToken)
    {
        if (!configuration.GetValue<bool>(MySteamItemsOptions.EnabledKey) || codes.Read(code) is not { } card)
        {
            return NotFound();
        }

        (Code, Card) = (code, card);
        var known = await items.GetPicturesAsync([.. card.Items.Select(item => item.VariantIdentifier)], cancellationToken);
        Hue = ItemTintColour.AttributeValue(picture.HueOf(card.Items.Select(item => known.GetValueOrDefault(item.VariantIdentifier)?.ImageSourceUrl)));

        this.SetPageType(MySteamItemsModel.PageType);
        Metadata.Title = text["SharedTitle", MySteamItemsPicture.Money(card.Cash)].Value;
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = MySteamItemsPaths.Shared(code);
        Metadata.IndexState = IndexState.NoIndex;
        Metadata.OpenGraph.ImagePath = MySteamItemsPaths.LinkPicture(code);
        Metadata.OpenGraph.ImageAlternativeText = Alternative;
        return Page();
    }
}
