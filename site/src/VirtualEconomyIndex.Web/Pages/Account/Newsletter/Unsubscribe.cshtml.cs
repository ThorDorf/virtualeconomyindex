using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

namespace VirtualEconomyIndex.Web.Pages.Account.Newsletter;

/// <summary>
/// <c>/account/newsletter/unsubscribe/</c>. The button of the page and that of a mail program (RFC 8058) send the same POST. It needs no
/// anti-forgery token, because the token in the address is the proof.
/// </summary>
[IgnoreAntiforgeryToken]
[AccountPage(AllowsSignedOut = true)]
public sealed class UnsubscribeModel(INewsletterService newsletterService, IStringLocalizer<UnsubscribeModel> text) : AccountPageModel
{
    public bool IsValid { get; private set; }

    public bool IsDone { get; private set; }

    /// <summary>Where the button posts to: the address of the link itself.</summary>
    public string FormAddress { get; private set; } = string.Empty;

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.NewsletterUnsubscribe;

    public async Task OnGetAsync([FromQuery(Name = NewsletterService.TokenParameter)] string? token, CancellationToken cancellationToken)
    {
        IsValid = await newsletterService.IsReaderAsync(token, cancellationToken);
        FormAddress = PagePath + QueryString.Create(NewsletterService.TokenParameter, token ?? string.Empty);
    }

    public async Task<IActionResult> OnPostAsync([FromQuery(Name = NewsletterService.TokenParameter)] string? token, CancellationToken cancellationToken)
    {
        IsDone = await newsletterService.UnsubscribeAsync(token, cancellationToken);
        return Page();
    }
}
