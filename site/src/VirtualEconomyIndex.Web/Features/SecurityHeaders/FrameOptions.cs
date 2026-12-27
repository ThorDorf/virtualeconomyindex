namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// The <c>Security:Frames</c> section: the pages that named other sites may show inside a frame. Every other page, and every
/// other site, stays refused. Only pages without an account, a payment or anything else a visitor could be tricked into pressing belong here.
/// </summary>
public sealed class FrameOptions
{
    /// <summary>The paths of the pages, each with its closing slash.</summary>
    public IList<string> Paths { get; } = [];

    /// <summary>The origins that may show them, such as <c>https://www.example.com</c>. Empty: none.</summary>
    public IList<string> Ancestors { get; } = [];

    /// <summary>Whether another site may show the page in a frame.</summary>
    public bool Allows(PathString path) =>
        Ancestors.Count > 0 && Paths.Contains(path.Value ?? string.Empty, StringComparer.OrdinalIgnoreCase);
}
