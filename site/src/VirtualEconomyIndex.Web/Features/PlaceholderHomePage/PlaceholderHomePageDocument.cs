using System.Text.Encodings.Web;

namespace VirtualEconomyIndex.Web.Features.PlaceholderHomePage;

/// <summary>The small static HTML document of the placeholder home page: no script, no style sheet, no cookie, <c>noindex</c>.</summary>
public static class PlaceholderHomePageDocument
{
    public const string ContentType = "text/html; charset=utf-8";

    public static string Render(PlaceholderHomePageOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var encoder = HtmlEncoder.Default;
        var title = encoder.Encode(options.Title);
        var message = encoder.Encode(options.Message);
        return $"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta name="robots" content="noindex">
            <title>{title}</title>
            </head>
            <body>
            <main>
            <h1>{title}</h1>
            <p>{message}</p>
            </main>
            </body>
            </html>

            """;
    }
}
