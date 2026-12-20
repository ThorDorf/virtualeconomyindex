namespace VirtualEconomyIndex.Web.Pages.Errors;

/// <summary>
/// The 404 page (design document section 4.10). It never sets the status code: the status code pages middleware
/// re-executes it with the original 404 in place (architecture section 3.7).
/// </summary>
public sealed class NotFoundModel : ErrorPageModelBase
{
}
