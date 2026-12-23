namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>The per-request style sheet registry (scoped); the files are looked up in the web root.</summary>
public sealed class PageStyleRegistry(IWebHostEnvironment environment) : IPageStyleRegistry
{
    private readonly List<string> requiredStyleNames = [];

    public IReadOnlyList<string> RequiredStyleNames => requiredStyleNames;

    public void Require(string styleName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(styleName);
        if (requiredStyleNames.Contains(styleName, StringComparer.Ordinal))
        {
            return;
        }

        var relativePath = StylePath(styleName);
        if (!environment.WebRootFileProvider.GetFileInfo(relativePath).Exists)
        {
            throw new InvalidOperationException($"The style sheet \"{styleName}\" does not exist: wwwroot/{relativePath} was not found.");
        }

        requiredStyleNames.Add(styleName);
    }

    /// <summary>The path of a style sheet below the web root, without a leading slash.</summary>
    public static string StylePath(string styleName) => $"styles/{styleName}.css";
}
