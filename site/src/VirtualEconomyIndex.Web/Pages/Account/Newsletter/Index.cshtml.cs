using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;
using VirtualEconomyIndex.Web.Features.Accounts.Scene;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;

namespace VirtualEconomyIndex.Web.Pages.Account.Newsletter;

/// <summary><c>/account/newsletter/</c>: the sign-up for the weekly email, above the moves that it would hold today.</summary>
[AccountPage(AllowsSignedOut = true, NeedsNewsletter = true)]
public sealed class IndexModel(INewsletterService newsletterService, WeeklyEmailContentReader contentReader, AccountSceneBuilder sceneBuilder, IStringLocalizer<IndexModel> text) : AccountPageModel
{
    public const string SentParameter = "sent";

    private const int MovesPerDirection = 4;

    public string? Email { get; private set; }

    public bool IsSent { get; private set; }

    /// <summary>The move that the email would open with today, or null.</summary>
    public AccountScene? Scene { get; private set; }

    public IReadOnlyList<WeeklyMoveReadModel> Moves { get; private set; } = [];

    protected override string PageTitle => text["Title"].Value;

    protected override string PagePath => AccountPaths.Newsletter;

    public async Task<IActionResult> OnGetAsync([FromQuery(Name = SentParameter)] int sent, CancellationToken cancellationToken)
    {
        IsSent = sent == 1;
        if (!IsSent)
        {
            Email = User.FindFirstValue(ClaimTypes.Email);
        }

        await ReadMovesAsync(cancellationToken);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = SignInModel.EmailField)] string? email, CancellationToken cancellationToken)
    {
        Email = email;
        if (!EmailAddressText.TryRead(email, out var address))
        {
            ModelState.AddModelError(SignInModel.EmailField, text["EmailInvalid"].Value);
        }
        else if (await newsletterService.RequestAsync(address, IsSignedIn ? NewsletterSourceName.Settings : NewsletterSourceName.Footer, HttpContext))
        {
            return SeeOther(AccountPaths.Newsletter + QueryString.Create(SentParameter, "1"));
        }
        else
        {
            ModelState.AddModelError(SignInModel.EmailField, text["TooMany"].Value);
            Response.StatusCode = StatusCodes.Status429TooManyRequests;
        }

        await ReadMovesAsync(cancellationToken);
        return Page();
    }

    private async Task ReadMovesAsync(CancellationToken cancellationToken)
    {
        var content = await contentReader.ReadAsync(cancellationToken);
        Scene = await sceneBuilder.ForMoveAsync(content?.Lead, cancellationToken);
        Moves = content is null ? [] : [.. content.Up.Take(MovesPerDirection), .. content.Down.Take(MovesPerDirection)];
    }
}
