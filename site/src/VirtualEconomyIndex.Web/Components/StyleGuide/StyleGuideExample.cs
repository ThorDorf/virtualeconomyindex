using System.Text;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>One example partial, for example <c>PriceDisplay</c>, <c>price-display</c>, <c>/Pages/StyleGuide/Examples/_PriceDisplay.cshtml</c>.</summary>
public sealed record StyleGuideExample(string Name, string KebabName, string ViewPath)
{
    /// <summary>Views below this path, named <c>_{Name}.cshtml</c>, are style guide examples.</summary>
    public const string PathPrefix = "/Pages/StyleGuide/Examples/_";

    private const string FileExtension = ".cshtml";

    /// <summary>Inserts a hyphen before each capital letter after the first and lowercases: <c>PriceDisplay</c> gives <c>price-display</c>.</summary>
    public static string ToKebabName(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        var builder = new StringBuilder(name.Length + 4);
        for (var index = 0; index < name.Length; index++)
        {
            var character = name[index];
            if (index > 0 && char.IsUpper(character))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
    }

    /// <summary>Returns the example for a view path, or <c>null</c> when the path is not <c>/Pages/StyleGuide/Examples/_{Name}.cshtml</c>.</summary>
    public static StyleGuideExample? FromViewPath(string viewPath)
    {
        ArgumentNullException.ThrowIfNull(viewPath);

        if (!viewPath.StartsWith(PathPrefix, StringComparison.Ordinal)
            || !viewPath.EndsWith(FileExtension, StringComparison.Ordinal))
        {
            return null;
        }

        var name = viewPath[PathPrefix.Length..^FileExtension.Length];
        if (name.Length == 0 || name.Contains('/', StringComparison.Ordinal))
        {
            return null;
        }

        return new StyleGuideExample(name, ToKebabName(name), viewPath);
    }
}
