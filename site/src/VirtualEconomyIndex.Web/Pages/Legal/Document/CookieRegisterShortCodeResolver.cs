using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary>
/// <c>{{cookie-register}}</c> on a line of its own: the cookie table of the legal cookies page, from
/// <c>legal/cookie-register.json</c>. Written inline it is missing data and shows the dash.
/// </summary>
public sealed class CookieRegisterShortCodeResolver(ICookieRegisterReader reader) : IShortCodeResolver
{
    public const string CodeName = "cookie-register";

    /// <summary>The partial view that writes the table.</summary>
    public const string PartialPath = "~/Pages/Legal/Document/_CookieRegister.cshtml";

    public bool CanResolve(ShortCodeInvocation invocation)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        return string.Equals(invocation.Name, CodeName, StringComparison.Ordinal);
    }

    public async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(invocation);
        ArgumentNullException.ThrowIfNull(context);

        if (!invocation.IsBlock || invocation.Arguments.Count != 0)
        {
            return null;
        }

        var entries = await reader.ReadAsync(cancellationToken);
        return entries is null ? null : new BlockShortCodeResult(PartialPath, entries);
    }
}
