namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>The colours of a picture: the paper, the area under the graph, the words and the quieter words.</summary>
public sealed record PriceCardColours(string Paper, string Ground, string Ink, string Quiet)
{
    private static readonly Dictionary<string, PriceCardColours> ByName = new(StringComparer.Ordinal)
    {
        ["red"] = new("#ffd9d6", "#ffc1bc", "#4a0d0a", "#a12a23"),
        ["orange"] = new("#ffe2bd", "#ffd097", "#4b2600", "#985300"),
        ["gold"] = new("#ffeeb0", "#ffe07a", "#3f2f00", "#806000"),
        ["green"] = new("#cdf0d6", "#aee3bc", "#0b3a1b", "#1f7a3e"),
        ["teal"] = new("#c8efee", "#a5e1df", "#053836", "#0f716d"),
        ["blue"] = new("#d3e2ff", "#b5cfff", "#0c2452", "#2856a8"),
        ["violet"] = new("#e6dcff", "#d3c2ff", "#2a1259", "#6640b5"),
        ["neutral"] = new("#f1ece2", "#e2dacb", "#1f1c17", "#6f6758"),
    };

    /// <summary>The names that a drawing can end with.</summary>
    public static IReadOnlyCollection<string> Names => ByName.Keys;

    public static PriceCardColours Of(string name) => ByName.GetValueOrDefault(name) ?? ByName["neutral"];
}

/// <summary>One side of a question.</summary>
/// <param name="ItemName">The name of the item.</param>
/// <param name="Picture">Our drawing of such a thing, as a data address.</param>
/// <param name="Colours">The colours of its half.</param>
public sealed record PriceCardSide(string ItemName, string Picture, PriceCardColours Colours);
