using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary><c>/{game}/{category}/</c></summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class CategoryListModel(ItemListPageServices services) : ItemListPageModelBase(services)
{
    public Task<IActionResult> OnGetAsync(string gameSlug, string categorySlug, CancellationToken cancellationToken) =>
        HandleAsync(gameSlug, categorySlug, cancellationToken);
}
