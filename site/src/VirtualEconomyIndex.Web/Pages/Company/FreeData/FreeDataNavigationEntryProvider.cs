using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>The footer link to the documentation, supplied only while the data interface is switched on.</summary>
public sealed class FreeDataNavigationEntryProvider(IConfiguration configuration) : INavigationEntryProvider
{
    private static readonly NavigationEntry Link =
        new(NavigationArea.Footer, "FreeDataLabel", typeof(FreeDataNavigationEntryProvider), FreeDataModel.PagePath, 75, "/about/");

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult<IReadOnlyList<NavigationEntry>>(configuration.GetValue<bool>(ApiOptions.EnabledKey) ? [Link] : []);
}
