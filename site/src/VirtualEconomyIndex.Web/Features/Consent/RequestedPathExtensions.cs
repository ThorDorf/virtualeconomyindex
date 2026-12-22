using Microsoft.AspNetCore.Diagnostics;

namespace VirtualEconomyIndex.Web.Features.Consent;

internal static class RequestedPathExtensions
{
    /// <summary>The path the visitor asked for, also on an error page, which runs under a path of its own.</summary>
    public static PathString RequestedPath(this HttpContext context) =>
        context.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath
        ?? context.Features.Get<IExceptionHandlerPathFeature>()?.Path
        ?? context.Request.Path.Value;

    /// <summary>Whether the path, read with a trailing slash, starts with one of the prefixes; letter case does not matter.</summary>
    public static bool StartsWithAny(this PathString path, IEnumerable<string> prefixes)
    {
        var value = (path.Value ?? string.Empty).TrimEnd('/') + "/";
        return prefixes.Any(prefix => value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
    }
}
