namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Marks a browser of ours, so that our own visits are not counted. Only a page behind the owner key sets it; no visitor gets it,
/// and it changes nothing on any page.
/// </summary>
public static class OwnVisitCookie
{
    private const string Name = "own-visit";
    private const string Value = "1";

    /// <summary>The longest that browsers keep a cookie; every visit to an owner page starts it anew.</summary>
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(400);

    public static bool IsSet(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return request.Cookies.ContainsKey(Name);
    }

    public static void Set(HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Append(Name, Value, new CookieOptions { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = Lifetime });
    }
}
