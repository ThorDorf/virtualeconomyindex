using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Accounts.SignIn;

/// <summary>
/// Remembers in this browser, encrypted and for as long as the link works, which link it asked for. So the page after the form can
/// name the address and send the link again, and the link signs in at once when it opens in the same browser: a mail program that
/// opens links by itself does not have this cookie.
/// </summary>
public sealed class SignInRequestCookie(IDataProtectionProvider protection, IOptions<AccountsOptions> options)
{
    public const string Name = "__Secure-virtualeconomyindex-sign-in";

    private readonly ITimeLimitedDataProtector protector = protection.CreateProtector("VirtualEconomyIndex.SignInRequest").ToTimeLimitedDataProtector();

    public void Write(HttpContext httpContext, SignInRequest request)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        var lifetime = TimeSpan.FromMinutes(options.Value.SignInLinkExpiryMinutes);
        httpContext.Response.Cookies.Append(Name, protector.Protect(JsonSerializer.Serialize(request), lifetime), Settings(lifetime));
    }

    /// <summary>The link that this browser asked for, or null.</summary>
    public SignInRequest? Read(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        if (httpContext.Request.Cookies[Name] is not { Length: > 0 } value)
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<SignInRequest>(protector.Unprotect(value));
        }
        catch (Exception exception) when (exception is System.Security.Cryptography.CryptographicException or JsonException)
        {
            return null;
        }
    }

    public void Delete(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        httpContext.Response.Cookies.Delete(Name, Settings(null));
    }

    private static CookieOptions Settings(TimeSpan? lifetime) => new()
    {
        Path = AccountPaths.SignIn,
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        MaxAge = lifetime,
    };
}
