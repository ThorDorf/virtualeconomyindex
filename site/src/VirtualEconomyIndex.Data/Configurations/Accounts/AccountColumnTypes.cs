namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Store types of data model sections 2.5 and 2.6 that the catalogue types of <c>CatalogueColumnTypes</c> do not
/// already name.
/// </summary>
internal static class AccountColumnTypes
{
    /// <summary>Local time of day without a date (the quiet hours of a user).</summary>
    public const string Time = "time";

    /// <summary>Every <c>*_hash</c> column: SHA-256 as 64 hexadecimal characters, binary collation.</summary>
    public const string Hash = "char(64)";

    /// <summary>The <c>share_token</c> and <c>result_token</c> columns: 22 base-62 characters, binary collation.</summary>
    public const string Token = "char(22)";

    /// <summary>Totals named <c>total_value</c> and <c>total_cost</c>: <c>DECIMAL(20,4)</c>.</summary>
    public const int TotalPrecision = 20;

    /// <summary>Scale of every money column.</summary>
    public const int MoneyScale = 4;

    /// <summary><c>TINYINT</c> counters.</summary>
    public const string SmallCounter = "tinyint";
}
