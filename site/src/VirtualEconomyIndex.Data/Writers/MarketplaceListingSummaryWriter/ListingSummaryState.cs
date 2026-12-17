#pragma warning disable IDE0130 // Convention 1: the namespace is the project name plus the area folder only.
namespace VirtualEconomyIndex.Data.Writers;

/// <summary>The part of a listing summary that decides whether a poll changed anything: price and quantity.</summary>
public readonly record struct ListingSummaryState(decimal? LowestPrice, int? Quantity);
