using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Components.AuthorBox;

/// <summary>
/// The card that introduces the author under an article (design document section 4.8). The portrait is decorative:
/// the name is printed beside it, so it has an empty alternative text.
/// </summary>
public sealed class AuthorBoxViewComponent : ViewComponent
{
    private readonly IStringLocalizer<AuthorBoxViewComponent> localizer;

    public AuthorBoxViewComponent(IStringLocalizer<AuthorBoxViewComponent> localizer)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Renders the author card. The portrait is omitted when <paramref name="portraitUrl"/> is empty.</summary>
    public IViewComponentResult Invoke(string name, string role, string biography, string profileUrl, string? portraitUrl = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(role);
        ArgumentException.ThrowIfNullOrWhiteSpace(biography);
        ArgumentException.ThrowIfNullOrWhiteSpace(profileUrl);

        var model = new AuthorBoxViewModel(
            Name: name,
            Role: role,
            Biography: biography,
            ProfileUrl: profileUrl,
            PortraitUrl: string.IsNullOrWhiteSpace(portraitUrl) ? null : portraitUrl,
            AsideLabel: localizer["AsideLabel"].Value,
            ProfileLinkText: localizer["ProfileLinkText", name].Value);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/AuthorBox/Default.cshtml", model);
    }
}
