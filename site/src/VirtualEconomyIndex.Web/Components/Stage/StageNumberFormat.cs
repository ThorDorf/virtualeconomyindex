namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>How the value of a day is printed while the pointer is on the line: "$1,234.50" is prefix "$" and 2 decimals.</summary>
/// <param name="Prefix">Before the number.</param>
/// <param name="Decimals">The decimals of the number.</param>
/// <param name="Suffix">After the number.</param>
/// <param name="IsCopper">The value counts copper and is printed as gold, silver and copper, without the other three.</param>
public sealed record StageNumberFormat(string Prefix = "", int Decimals = 0, string Suffix = "", bool IsCopper = false)
{
    /// <summary>US dollars, without cents from ten thousand, as the display formatter prints prices.</summary>
    public static StageNumberFormat Dollars { get; } = new("$", 2);

    /// <summary>The coins of Old School RuneScape, as the display formatter prints them.</summary>
    public static StageNumberFormat Gold { get; } = new(Suffix: " gp");

    /// <summary>Copper, printed as "2g 9s 99c".</summary>
    public static StageNumberFormat Copper { get; } = new(IsCopper: true);

    /// <summary>The platinum of Warframe.</summary>
    public static StageNumberFormat Platinum { get; } = new(Suffix: " platinum");

    /// <summary>The format for the prices of a page.</summary>
    /// <param name="gameCurrencyCode">The currency of the game when its prices are in it; null for United States dollars.</param>
    public static StageNumberFormat ForPage(string? gameCurrencyCode) => gameCurrencyCode switch
    {
        null => Dollars,
        "GWCOPPER" => Copper,
        "PLATINUM" => Platinum,
        _ => Gold,
    };
}
