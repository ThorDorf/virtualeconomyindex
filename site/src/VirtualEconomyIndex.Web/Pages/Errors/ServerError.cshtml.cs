using System.Diagnostics;

namespace VirtualEconomyIndex.Web.Pages.Errors;

/// <summary>
/// The 500 page and the page of every other status code that has no page of its own (route <c>/errors/{statusCode:int}/</c>;
/// the literal <c>/errors/404/</c> wins). It never sets the status code: the exception handler and the status code pages
/// middleware keep the original one (architecture section 3.7).
/// </summary>
public sealed class ServerErrorModel : ErrorPageModelBase
{
    /// <summary>The identifier of the current activity, or the ASP.NET Core trace identifier when there is none.</summary>
    public string RequestIdentifier => Activity.Current?.Id ?? HttpContext.TraceIdentifier;
}
