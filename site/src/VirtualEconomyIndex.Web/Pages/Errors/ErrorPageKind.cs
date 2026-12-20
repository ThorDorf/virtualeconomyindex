namespace VirtualEconomyIndex.Web.Pages.Errors;

/// <summary>Which of the two error pages <c>_ErrorPageBody.cshtml</c> renders.</summary>
public enum ErrorPageKind
{
    /// <summary>The 404 page: search and links to the main areas.</summary>
    NotFound,

    /// <summary>The 500 page: reload button and the request identifier.</summary>
    ServerError,
}
