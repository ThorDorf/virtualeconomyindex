using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Company.About;

/// <summary>
/// The footer column "Company" with its links "About" and "Contact" (WEB-010 navigation table). A link is supplied only
/// while its content file is served (<see cref="INavigationTargetAvailability"/>); the heading entry is not a link and
/// is always supplied, and the footer leaves out a column without links.
/// </summary>
public sealed class CompanyNavigationEntryProvider(INavigationTargetAvailability availability) : INavigationEntryProvider
{
    private static readonly NavigationEntry Heading =
        new(NavigationArea.Footer, "CompanyHeading", typeof(CompanyNavigationEntryProvider), CompanyPageModel.AboutPath, 70, null);

    private static readonly IReadOnlyList<NavigationEntry> Links =
    [
        new(NavigationArea.Footer, "AboutLabel", typeof(CompanyNavigationEntryProvider), CompanyPageModel.AboutPath, 71, CompanyPageModel.AboutPath),
        new(NavigationArea.Footer, "ContactLabel", typeof(CompanyNavigationEntryProvider), CompanyPageModel.ContactPath, 72, CompanyPageModel.AboutPath),
    ];

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var entries = new List<NavigationEntry> { Heading };
        foreach (var link in Links)
        {
            if (await availability.IsContentAvailableAsync(link.Path, cancellationToken))
            {
                entries.Add(link);
            }
        }

        return entries;
    }
}
