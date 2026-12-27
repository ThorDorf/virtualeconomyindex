using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.PageCompression;

/// <summary>The one form in which a visitor gets a page: Brotli, gzip or plain. The output cache stores a page once per form.</summary>
public static class PageEncoding
{
    public const string Brotli = "br";
    public const string Gzip = "gzip";

    /// <summary>
    /// Chooses the form and leaves only that one in the request, so that the cache and the compression cannot choose differently.
    /// Null when pages are not compressed here.
    /// </summary>
    public static string? Settle(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!request.HttpContext.RequestServices.GetRequiredService<IOptions<PageCompressionOptions>>().Value.Enabled)
        {
            return null;
        }

        var accepted = request.GetTypedHeaders().AcceptEncoding;
        bool Accepts(string name) => accepted.Any(encoding => encoding.Value.Equals(name, StringComparison.OrdinalIgnoreCase) && encoding.Quality is not 0);
        var encoding = Accepts(Brotli) ? Brotli : Accepts(Gzip) ? Gzip : string.Empty;
        request.Headers.AcceptEncoding = encoding;
        return encoding;
    }
}
