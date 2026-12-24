using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>The way from the list of prime sets to the page; nothing on every other list.</summary>
public sealed class PrimeSetListLinkViewComponent(PrimeSetPrices prices, IOptions<PrimeSetOptions> options, IStringLocalizer<WhenToSellPrimeSetModel> text) : ViewComponent
{
    public IViewComponentResult Invoke(string listPath)
    {
        if (listPath != options.Value.ListPath)
        {
            return Content(string.Empty);
        }

        var set = prices.Vaulted.FirstOrDefault(candidate => candidate.Slug == options.Value.OpeningSet) ?? prices.Vaulted[0];
        return View("~/Pages/PrimeSets/_PrimeSetLink.cshtml", new PrimeSetLink(
            options.Value.PictureAddress + set.Picture,
            text["LinkText"].Value,
            text["LinkNoteOfAll", prices.AfterThreeMonths.Rose, prices.AfterThreeMonths.Count].Value));
    }
}
