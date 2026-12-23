namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>Everything a number of openings typically gives, as pictures.</summary>
public sealed record CaseWallViewModel(IReadOnlyList<CaseWallRow> Rows, string Paid, string Received, string PaidLabel, string ReceivedLabel, string Note);

/// <summary>The finds of one rarity, on the colour the game gives it, and what they are worth together.</summary>
public sealed record CaseWallRow(int? Tint, string Count, string Value, IReadOnlyList<CaseWallFind> Finds);

public sealed record CaseWallFind(string Name, string ImageKey, string Price, string Url);

/// <summary>Cases and what one dollar spent on opening them gives back on average.</summary>
public sealed record CaseBoardViewModel(IReadOnlyList<CaseBoardEntry> Cases, string Note);

public sealed record CaseBoardEntry(string Name, string? ImageKey, int? Tint, string Number, string Url);
