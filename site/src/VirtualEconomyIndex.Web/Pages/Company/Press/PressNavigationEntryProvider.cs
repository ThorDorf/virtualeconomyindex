using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Company.About;

namespace VirtualEconomyIndex.Web.Pages.Company.Press;

/// <summary>The footer link "Press" in the column "Company", printed only while the page is served.</summary>
public sealed class PressNavigationEntryProvider(INavigationTargetAvailability availability) : INavigationEntryProvider
{
    /// <summary>Between "Contact" and "Pricing".</summary>
    public const int FooterOrder = 73;

    private static readonly NavigationEntry Link =
        new(NavigationArea.Footer, "PressLabel", typeof(PressNavigationEntryProvider), PressPaths.Press, FooterOrder, CompanyPageModel.AboutPath);

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        await availability.IsContentAvailableAsync(PressPaths.Press, cancellationToken) ? [Link] : [];
}
