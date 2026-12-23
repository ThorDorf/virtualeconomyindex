namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>What every picture has around its prices.</summary>
public sealed record PriceCardFrame(string GameName, string DateText, string SourceNote, string StageColour, string GroundColour);

/// <summary>A change in words and its direction.</summary>
public sealed record PriceCardChange(string Text, bool Rises);

/// <summary>One item in a list of moves.</summary>
public sealed record PriceCardRow(string ItemName, string PriceText, PriceCardChange Change);
