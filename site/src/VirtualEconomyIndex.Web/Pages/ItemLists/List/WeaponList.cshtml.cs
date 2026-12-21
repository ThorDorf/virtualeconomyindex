using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary><c>/{game}/{category}/{weapon}/</c></summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class WeaponListModel(ItemListPageServices services) : ItemListPageModelBase(services)
{
    public Task<IActionResult> OnGetAsync(string gameSlug, string categorySlug, string subcategorySlug, CancellationToken cancellationToken) =>
        HandleAsync(gameSlug, categorySlug + "/" + subcategorySlug, cancellationToken);
}
