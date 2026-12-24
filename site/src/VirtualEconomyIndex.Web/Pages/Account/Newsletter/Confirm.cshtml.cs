using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;

namespace VirtualEconomyIndex.Web.Pages.Account.Newsletter;

/// <summary>
/// <c>/account/newsletter/confirm/</c>, the page of the link in the confirmation email. Opening it changes nothing, because mail
/// programs open links by themselves; its button puts the address on the list.
/// </summary>
[AccountPage(AllowsSignedOut = true, NeedsNewsletter = true)]
public sealed class ConfirmModel(INewsletterService newsletterService, WeeklyEmailContentReader contentReader, AccountSceneBuilder sceneBuilder, IOptions<NewsletterOptions> options, IStringLocalizer<ConfirmModel> text) : AccountPageModel
{
    public bool IsValid { get; private set; }

    /// <summary>The move that the email would open with today, or null.</summary>
    public AccountScene? Scene { get; private set; }

    public bool IsDone { get; private set; }

    /// <summary>Where the button posts to: the address of the link itself.</summary>
    public string FormAddress { get; private set; } = string.Empty;

    public int ExpiryDays => options.Value.ConfirmationExpiryHours / 24;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.NewsletterConfirm;

    public async Task OnGetAsync([FromQuery(Name = NewsletterService.TokenParameter)] string? token, CancellationToken cancellationToken)
    {
        IsValid = await newsletterService.CanConfirmAsync(token, cancellationToken);
        Scene = await sceneBuilder.ForMoveAsync((await contentReader.ReadAsync(cancellationToken))?.Lead, cancellationToken);
        FormAddress = PagePath + QueryString.Create(NewsletterService.TokenParameter, token ?? string.Empty);
        Scene = await sceneBuilder.ForMoveAsync((await contentReader.ReadAsync(cancellationToken))?.Lead, cancellationToken);
    }

    public async Task<IActionResult> OnPostAsync([FromQuery(Name = NewsletterService.TokenParameter)] string? token, CancellationToken cancellationToken)
    {
        IsDone = await newsletterService.ConfirmAsync(token, cancellationToken);
        Scene = await sceneBuilder.ForMoveAsync((await contentReader.ReadAsync(cancellationToken))?.Lead, cancellationToken);
        return Page();
    }
}
