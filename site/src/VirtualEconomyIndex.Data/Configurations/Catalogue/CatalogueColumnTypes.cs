namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>
/// Store types and the collation of data model section 0 that the catalogue configurations set explicitly, so the
/// columns match the documented MySQL types whatever the provider's default mapping is.
/// </summary>
internal static class CatalogueColumnTypes
{
    /// <summary><c>DATETIME(0)</c> in Coordinated Universal Time.</summary>
    public const string DateTime = "datetime";

    /// <summary>Calendar day in Coordinated Universal Time.</summary>
    public const string Date = "date";

    /// <summary>Booleans are <c>TINYINT(1)</c>.</summary>
    public const string Boolean = "tinyint(1)";

    /// <summary>Game-specific attributes (data model section 0).</summary>
    public const string Json = "json";

    public const string Text = "text";

    /// <summary>Column collation of exact-match text: slugs, paths, source keys, market hash names.</summary>
    public const string BinaryCollation = "utf8mb4_0900_bin";

    /// <summary>Length of every enumeration column (data model section 0).</summary>
    public const int EnumerationLength = 32;

    /// <summary>The <c>created_at_utc</c> value of every seed row (DAT-010 step 2).</summary>
    public static readonly System.DateTime SeedCreatedAtUtc = new(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc);
}
