using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// Sends the <c>.br</c> file that publishing puts beside every style sheet and script. Without it the web server compresses each answer
/// quickly and badly: site.css was 41 KB on the way to a visitor and is 18 KB in its <c>.br</c> file.
/// </summary>
public static class PrecompressedStaticFiles
{
    private const string BrotliExtension = ".br";
    private const string BrotliEncoding = "br";

    public static WebApplication UsePrecompressedStaticFiles(this WebApplication app)
    {
        var files = app.Environment.WebRootFileProvider;
        app.Use((context, next) =>
        {
            var request = context.Request;
            if (IsStyleSheetOrScript(request.Path) && AcceptsBrotli(request) && files.GetFileInfo(request.Path + BrotliExtension) is { Exists: true, IsDirectory: false })
            {
                request.Path += BrotliExtension;
            }

            return next(context);
        });
        app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = new OriginalContentTypeProvider(), OnPrepareResponse = PrepareResponse });
        return app;
    }

    private static bool IsStyleSheetOrScript(PathString path) =>
        path.Value is { } value && (value.EndsWith(".css", StringComparison.OrdinalIgnoreCase) || value.EndsWith(".js", StringComparison.OrdinalIgnoreCase));

    private static bool AcceptsBrotli(HttpRequest request) =>
        request.GetTypedHeaders().AcceptEncoding.Any(encoding => encoding.Value.Equals(BrotliEncoding, StringComparison.OrdinalIgnoreCase) && encoding.Quality is not 0);

    private static void PrepareResponse(StaticFileResponseContext file)
    {
        var headers = file.Context.Response.Headers;
        var path = file.Context.Request.Path;
        var isBrotli = path.Value!.EndsWith(BrotliExtension, StringComparison.OrdinalIgnoreCase);
        if (isBrotli)
        {
            headers.ContentEncoding = BrotliEncoding;
        }

        if (isBrotli || IsStyleSheetOrScript(path))
        {
            headers.Append(HeaderNames.Vary, HeaderNames.AcceptEncoding);
        }

        // "?v=" holds a hash of the content, so a changed file has another address.
        if (file.Context.Request.Query.ContainsKey("v"))
        {
            headers.CacheControl = "public, max-age=31536000, immutable";
        }
    }

    /// <summary>The type of <c>site.css.br</c> is the type of <c>site.css</c>.</summary>
    private sealed class OriginalContentTypeProvider : IContentTypeProvider
    {
        private readonly FileExtensionContentTypeProvider inner = new();

        public bool TryGetContentType(string subpath, [System.Diagnostics.CodeAnalysis.MaybeNullWhen(false)] out string contentType) =>
            inner.TryGetContentType(subpath.EndsWith(BrotliExtension, StringComparison.OrdinalIgnoreCase) ? subpath[..^BrotliExtension.Length] : subpath, out contentType);
    }
}
