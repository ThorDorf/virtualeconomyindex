namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>How the value of a day is printed while the pointer is on the line: "$1,234.50" is prefix "$" and 2 decimals.</summary>
public sealed record StageNumberFormat(string Prefix = "", int Decimals = 0, string Suffix = "")
{
    /// <summary>US dollars, without cents from ten thousand, as the display formatter prints prices.</summary>
    public static StageNumberFormat Dollars { get; } = new("$", 2);

    /// <summary>The coins of Old School RuneScape, as the display formatter prints them.</summary>
    public static StageNumberFormat Gold { get; } = new(Suffix: " gp");
}
