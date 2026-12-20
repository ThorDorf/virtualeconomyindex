using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

/// <summary>The footer column "Company" with its links "About" and "Contact" (WEB-010 navigation table).</summary>
public sealed class CompanyNavigationEntryProvider : INavigationEntryProvider
{
    private static readonly IReadOnlyList<NavigationEntry> Entries =
    [
        new(NavigationArea.Footer, "CompanyHeading", typeof(CompanyNavigationEntryProvider), CompanyPageModel.AboutPath, 70, null),
        new(NavigationArea.Footer, "AboutLabel", typeof(CompanyNavigationEntryProvider), CompanyPageModel.AboutPath, 71, CompanyPageModel.AboutPath),
        new(NavigationArea.Footer, "ContactLabel", typeof(CompanyNavigationEntryProvider), CompanyPageModel.ContactPath, 72, CompanyPageModel.AboutPath),
    ];

    public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken) =>
        ValueTask.FromResult(Entries);
}
