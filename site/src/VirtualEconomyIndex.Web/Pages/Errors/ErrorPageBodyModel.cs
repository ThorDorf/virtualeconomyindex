namespace VirtualEconomyIndex.Web.Pages.Errors;

/// <summary>The model of <c>_ErrorPageBody.cshtml</c>, shared by the two error pages and the style guide example.</summary>
/// <param name="Kind">Which page to render.</param>
/// <param name="SearchInputIdentifier">The <c>id</c> of the search input (404 page only).</param>
/// <param name="RequestIdentifier">The request identifier printed on the 500 page; null on the 404 page.</param>
public sealed record ErrorPageBodyModel(ErrorPageKind Kind, string SearchInputIdentifier, string? RequestIdentifier)
{
    /// <summary>The <c>id</c> of the search input on the real 404 page.</summary>
    public const string DefaultSearchInputIdentifier = "error-search-input";
}
