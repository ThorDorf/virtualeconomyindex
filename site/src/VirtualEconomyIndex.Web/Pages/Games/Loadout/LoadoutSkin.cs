namespace VirtualEconomyIndex.Web.Pages.Games.Loadout;

/// <summary>A skin and how much of its picture has each colour, from 0 to 1 of the best skin of its slot. Written by <c>infrastructure/loadout_colours.py</c>.</summary>
public sealed record LoadoutSkin(string Slug, string Slot, IReadOnlyDictionary<string, double> Matches);
