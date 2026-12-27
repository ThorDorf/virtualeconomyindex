using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

namespace VirtualEconomyIndex.Web.Features.Accounts.SignIn;

/// <summary>Sends a sign-in link with the alert it carries, and remembers it in this browser.</summary>
public sealed class SignInLinkSender(IMagicLinkService magicLinkService, IAlertService alertService, AlertText alertText, MoveEmailService moveEmailService, SignInRequestCookie cookie)
{
    /// <summary>False when the address or the visitor asked too often.</summary>
    public async Task<bool> SendAsync(SignInRequest request, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(httpContext);
        MagicLinkAlert? alert = null;
        if (AlertDraft.FromReturnPath(request.ReturnPath) is { Choice: { } choice } draft
            && draft.TryReadThreshold(out var threshold)
            && await alertService.FindItemAsync(draft.ItemPath, httpContext.RequestAborted) is { } item)
        {
            alert = new MagicLinkAlert(
                item.DisplayName,
                alertText.Condition(choice, threshold, draft.PriceBasis, item.CurrencyCode),
                ItemDrawing.RealPicture(item.ImageSourceUrl));
        }

        else if (await moveEmailService.FindAskAsync(request.ReturnPath, httpContext.RequestAborted) is { } ask)
        {
            alert = new MagicLinkAlert(ask.Names, ask.Condition, ItemDrawing.RealPicture(ask.FirstItem.ImageSourceUrl));
        }

        if (!await magicLinkService.RequestAsync(request.Address, request.ReturnPath, alert, httpContext))
        {
            return false;
        }

        cookie.Write(httpContext, request);
        return true;
    }
}
