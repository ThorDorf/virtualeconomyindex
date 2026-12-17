namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>
/// Collects the component scripts one request needs. Components call <see cref="Require"/> through
/// <c>&lt;require-script name="…" /&gt;</c>; the layout prints every name once through <c>&lt;page-scripts /&gt;</c>.
/// </summary>
public interface IPageScriptRegistry
{
    /// <summary>The required names, in the order they were first required, each name once.</summary>
    IReadOnlyList<string> RequiredScriptNames { get; }

    /// <summary>
    /// Requires <c>wwwroot/scripts/{scriptName}.js</c>. Throws <see cref="InvalidOperationException"/> when the name is not
    /// lowercase words joined by hyphens or when the file does not exist.
    /// </summary>
    void Require(string scriptName);
}
