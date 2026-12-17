using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>The per-request script registry (scoped); script files are looked up in the web root.</summary>
public sealed partial class PageScriptRegistry : IPageScriptRegistry
{
    /// <summary>The folder under the web root that holds component scripts.</summary>
    public const string ScriptsFolder = "scripts";

    private readonly IWebHostEnvironment environment;
    private readonly List<string> requiredScriptNames = [];

    public PageScriptRegistry(IWebHostEnvironment environment)
    {
        this.environment = environment;
    }

    public IReadOnlyList<string> RequiredScriptNames => requiredScriptNames;

    public void Require(string scriptName)
    {
        if (string.IsNullOrEmpty(scriptName) || !ScriptNamePattern().IsMatch(scriptName))
        {
            throw new InvalidOperationException(
                $"The script name \"{scriptName}\" is not valid. Use lowercase words joined by hyphens, for example \"price-chart\".");
        }

        if (requiredScriptNames.Contains(scriptName, StringComparer.Ordinal))
        {
            return;
        }

        var relativePath = ScriptPath(scriptName);
        if (!environment.WebRootFileProvider.GetFileInfo(relativePath).Exists)
        {
            throw new InvalidOperationException(
                $"The script \"{scriptName}\" does not exist: wwwroot/{relativePath} was not found.");
        }

        requiredScriptNames.Add(scriptName);
    }

    /// <summary>The path of a script below the web root, without a leading slash.</summary>
    public static string ScriptPath(string scriptName) => $"{ScriptsFolder}/{scriptName}.js";

    [GeneratedRegex("^[a-z]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex ScriptNamePattern();
}
