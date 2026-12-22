namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>Questions a page asks the navigation before it prints links of its own.</summary>
public static class NavigationServiceExtensions
{
    /// <summary>The article hub, which links to the header as soon as the article pages exist.</summary>
    public const string ArticleHubPath = "/learn/";

    /// <summary>
    /// True while the header links to the article hub. The texts are imported before the pages that show them are published, so
    /// without this question a list of articles would link to pages that answer 404.
    /// </summary>
    public static async ValueTask<bool> AreArticlesServedAsync(this INavigationService navigationService, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(navigationService);

        var entries = await navigationService.GetEntriesAsync(NavigationArea.Header, cancellationToken);
        return entries.Any(entry => string.Equals(entry.Path, ArticleHubPath, StringComparison.Ordinal));
    }
}
