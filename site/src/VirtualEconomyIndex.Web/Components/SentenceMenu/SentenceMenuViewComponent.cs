using Microsoft.AspNetCore.Mvc;

namespace VirtualEconomyIndex.Web.Components.SentenceMenu;

/// <summary>
/// A choice made inside a sentence: "Put <c>$100</c> into <c>a Glove Case</c>". It opens a list of links, so it works without
/// JavaScript; the shared menu script adds closing by Escape and by a click elsewhere.
/// </summary>
public sealed class SentenceMenuViewComponent : ViewComponent
{
    /// <param name="text">The words of the sentence that open the list.</param>
    /// <param name="label">What is being chosen, for screen readers, such as "Amount".</param>
    /// <param name="items">The entries, in the order they are shown.</param>
    public IViewComponentResult Invoke(string text, string label, IReadOnlyList<SentenceMenuItem> items)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);
        ArgumentException.ThrowIfNullOrWhiteSpace(label);
        ArgumentNullException.ThrowIfNull(items);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/SentenceMenu/Default.cshtml", new SentenceMenuViewModel(text, label, items));
    }
}
