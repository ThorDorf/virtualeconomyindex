using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Finds programs that pose as a browser by headers that no real browser sends together. A program that runs an unchanged
/// browser is not found. Nothing is kept but how often each reason was found.
/// </summary>
public sealed class VisitorCheck(IOptions<VisitorOptions> options)
{
    private const string ChromiumToken = "Chrome/";

    /// <summary>The systems of computers. Browsers inside phone apps may leave the brand out, so only computers are asked for it.</summary>
    private static readonly string[] ComputerTokens = ["Windows NT", "Macintosh", "X11"];

    public bool IsProgram(HttpRequest request) => FindReason(request) is not null;

    /// <summary>Why the request is taken for one of a program, or null for a person.</summary>
    public ProgramReason? FindReason(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var userAgent = request.Headers.UserAgent.ToString();
        var brands = request.Headers["Sec-CH-UA"].ToString();
        if (options.Value.ProgramTokens.Exists(token => Contains(userAgent, token) || Contains(brands, token)))
        {
            return ProgramReason.NamesItself;
        }

        // Every browser says which languages its user reads.
        if (string.IsNullOrEmpty(userAgent) || string.IsNullOrEmpty(request.Headers.AcceptLanguage.ToString()))
        {
            return ProgramReason.NoLanguage;
        }

        // Only browsers built on Chromium send their brand, and on a computer over a safe connection they always do.
        var isChromium = Contains(userAgent, ChromiumToken);
        if (!isChromium)
        {
            return brands.Length > 0 ? ProgramReason.WrongBrand : null;
        }

        return brands.Length == 0 && request.IsHttps && Array.Exists(ComputerTokens, token => Contains(userAgent, token)) ? ProgramReason.NoBrand : null;
    }

    private static bool Contains(string text, string token) => text.Contains(token, StringComparison.OrdinalIgnoreCase);
}
