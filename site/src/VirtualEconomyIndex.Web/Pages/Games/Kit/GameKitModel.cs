namespace VirtualEconomyIndex.Web.Pages.Games.Kit;

/// <summary>The kit of a game: one skin per slot and what they cost together. The first item of a slot is its cheapest.</summary>
public sealed record GameKitModel(string TotalText, IReadOnlyList<GameKitSlot> Slots);

public sealed record GameKitSlot(string Name, IReadOnlyList<GameKitItem> Items);

/// <summary>One skin. The invariant price has a decimal point, for the script.</summary>
public sealed record GameKitItem(string Name, string Path, string ImageKey, string PriceText, string InvariantPrice, string? Tint);
