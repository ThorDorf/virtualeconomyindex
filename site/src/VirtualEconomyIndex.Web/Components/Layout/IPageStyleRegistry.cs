namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>
/// Collects the style sheets one request needs besides <c>site.css</c>: those of components that only a few pages use
/// (<c>Styles/page-components/</c>). A component calls <see cref="Require"/> through <c>&lt;require-style name="…" /&gt;</c>;
/// the layout prints every name once in the head through <c>&lt;page-styles /&gt;</c>.
/// </summary>
public interface IPageStyleRegistry
{
    /// <summary>The required names, in the order they were first required, each name once.</summary>
    IReadOnlyList<string> RequiredStyleNames { get; }

    /// <summary>
    /// Requires <c>wwwroot/styles/{styleName}.css</c>. Throws <see cref="InvalidOperationException"/> when the file does not exist.
    /// </summary>
    void Require(string styleName);
}
