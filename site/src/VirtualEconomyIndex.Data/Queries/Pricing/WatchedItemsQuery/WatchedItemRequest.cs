#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>One watched address.</summary>
/// <param name="Path">The item page (<c>/cs2/items/ak-47-redline/</c>), one version of it (<c>/cs2/items/ak-47-redline/field-tested/</c>) or a case page (<c>/cs2/cases/kilowatt-case/</c>).</param>
/// <param name="AddedOn">The day it was put on the list, in Coordinated Universal Time.</param>
public sealed record WatchedItemRequest(string Path, DateOnly AddedOn);
