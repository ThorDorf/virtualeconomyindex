using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.SearchBox;

/// <summary>
/// The search form shell (design document section 4.5). It is a GET form to <c>/search/</c>, so it works without
/// JavaScript; the suggestions script of a later task upgrades it.
/// </summary>
public sealed class SearchBoxViewComponent : ViewComponent
{
    private readonly IStringLocalizer<SearchBoxViewComponent> localizer;

    public SearchBoxViewComponent(IStringLocalizer<SearchBoxViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the search form.</summary>
    /// <param name="identifier">The <c>id</c> of the input. A second box on a page passes another value.</param>
    /// <param name="query">The text the input is prefilled with, if any.</param>
    /// <param name="gameName">The name of that game, for the words in the empty field.</param>
    /// <param name="gameSlug">The game whose items are searched, or null for every game.</param>
    /// <param name="placeholder">The words in the empty field, in place of the usual ones.</param>
    public IViewComponentResult Invoke(string identifier = "search-input", string? query = null, string? gameName = null, string? gameSlug = null, string? placeholder = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identifier);

        var model = new SearchBoxViewModel(
            identifier,
            query,
            localizer["InputLabel"].Value,
            placeholder ?? (gameName is null ? localizer["Placeholder"] : localizer["PlaceholderGame", gameName]).Value,
            localizer["SubmitLabel"].Value,
            gameSlug);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SearchBox/Default.cshtml", model);
    }
}
