using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>The footer entry of the weekly email, while it is switched on.</summary>
public sealed class NewsletterNavigationEntryProvider(IConfiguration configuration) : INavigationEntryProvider
{
    private const string ParentPath = "/indexes/";
    private const int Order = 95;

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(NewsletterOptions.IsOn(configuration)
            ? [new NavigationEntry(NavigationArea.Footer, "WeeklyEmail", typeof(NewsletterNavigationEntryProvider), AccountPaths.Newsletter, Order, ParentPath)]
            : []);
}
