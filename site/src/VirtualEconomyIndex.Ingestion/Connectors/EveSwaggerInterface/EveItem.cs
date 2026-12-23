namespace VirtualEconomyIndex.Ingestion.Connectors.EveSwaggerInterface;

/// <summary>One item that can be sold on the market of EVE Online.</summary>
/// <param name="Identifier">The type identifier of the game.</param>
/// <param name="Name">The English name.</param>
/// <param name="CategoryName">The top market group, for example "Ships".</param>
/// <param name="GroupName">The market group the item is listed in, for example "Caldari".</param>
public sealed record EveItem(int Identifier, string Name, string CategoryName, string GroupName);
