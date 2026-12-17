using System.Globalization;

namespace VirtualEconomyIndex.Domain.Site;

/// <summary>The values of <c>slugs.scope_key</c> (data model section 2.4 and section 4).</summary>
public static class ScopeKeys
{
    /// <summary>Scope of marketplace slugs.</summary>
    public const string Marketplaces = "global:marketplace";

    /// <summary>Scope of index slugs.</summary>
    public const string Indexes = "global:index";

    /// <summary>Scope of content slugs.</summary>
    public const string Content = "global:content";

    /// <summary>Scope of item slugs of one game: <c>game:&lt;n&gt;:item</c>.</summary>
    public static string ForItems(short gameIdentifier) =>
        FormattableString.Invariant($"game:{gameIdentifier}:item");

    /// <summary>Scope of collection slugs of one game: <c>game:&lt;n&gt;:collection</c>.</summary>
    public static string ForCollections(short gameIdentifier) =>
        FormattableString.Invariant($"game:{gameIdentifier}:collection");

    /// <summary>Scope of update slugs of one game: <c>game:&lt;n&gt;:update</c>.</summary>
    public static string ForUpdates(short gameIdentifier) =>
        FormattableString.Invariant($"game:{gameIdentifier}:update");

    /// <summary>Scope of variant slugs of one item: <c>item:&lt;n&gt;:variant</c>.</summary>
    public static string ForVariants(int itemIdentifier) =>
        FormattableString.Invariant($"item:{itemIdentifier}:variant");

    /// <summary>
    /// Scope of category slugs of one game under one parent: <c>game:&lt;n&gt;:category:&lt;parent or root&gt;</c>.
    /// </summary>
    public static string ForCategories(short gameIdentifier, int? parentCategoryIdentifier)
    {
        var parent = parentCategoryIdentifier?.ToString(CultureInfo.InvariantCulture) ?? "root";
        return FormattableString.Invariant($"game:{gameIdentifier}:category:{parent}");
    }
}
