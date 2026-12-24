using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.SecurityHeaders;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>Serves the programs of the documentation page as files: the same text as on the page, and the price board as a page that works.</summary>
public sealed class FreeDataExampleFiles : IEndpointModule
{
    public const string BoardPath = "/api/examples/board.html";
    public const string DiscordPath = "/api/examples/discord.py";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>(ApiOptions.EnabledKey))
        {
            return;
        }

        var publicOrigin = endpoints.ServiceProvider.GetRequiredService<IOptions<SeoOptions>>().Value.PublicOrigin;
        var baseAddress = publicOrigin + ApiRouteGroups.VersionOnePrefix;
        var board = FreeDataExamples.PriceBoard(baseAddress, publicOrigin).Code.ReplaceLineEndings("\n");
        var discordMessage = FreeDataExamples.DiscordMessage(baseAddress, publicOrigin).Code.ReplaceLineEndings("\n");

        Map(endpoints, BoardPath, board, "text/html; charset=utf-8")
            .WithMetadata(new ContentSecurityPolicyMetadata(
                $"default-src 'none'; style-src '{HashOf(board, "<style>", "</style>")}'; script-src '{HashOf(board, "<script type=\"module\">", "</script>")}'; "
                + $"connect-src {publicOrigin}; base-uri 'none'; form-action 'none'; frame-ancestors 'none'"));
        Map(endpoints, DiscordPath, discordMessage, "text/plain; charset=utf-8");
    }

    private static RouteHandlerBuilder Map(IEndpointRouteBuilder endpoints, string path, string text, string contentType) => endpoints
        .MapGet(path, (HttpContext context) =>
        {
            context.Response.Headers["X-Robots-Tag"] = "noindex";
            return Results.Text(text, contentType);
        })
        .AllowAnonymous()
        .WithDisplayName("Example " + path);

    /// <summary>The policy names the one style sheet and the one script in the file by their hash, so nothing else can run there.</summary>
    private static string HashOf(string document, string opening, string closing)
    {
        var start = document.IndexOf(opening, StringComparison.Ordinal) + opening.Length;
        var end = document.IndexOf(closing, start, StringComparison.Ordinal);
        return "sha256-" + Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(document[start..end])));
    }
}
