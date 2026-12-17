#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public sealed record CounterStrike2ItemAttributes(string? WeaponName, string? FinishName, decimal? MinimumFloat, decimal? MaximumFloat) : IItemAttributes;
