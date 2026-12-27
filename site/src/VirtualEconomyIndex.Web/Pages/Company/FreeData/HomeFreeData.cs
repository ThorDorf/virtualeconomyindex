namespace VirtualEconomyIndex.Web.Pages.Company.FreeData;

/// <summary>"Build with our prices" on the home page.</summary>
/// <param name="RequestsPerDay">What a free key may ask in a day.</param>
/// <param name="Request">An address of the data interface.</param>
/// <param name="ItemName">The item it answers with.</param>
/// <param name="Amount">Its price now, as the answer writes it.</param>
public sealed record HomeFreeData(string RequestsPerDay, string Request, string ItemName, string Amount);
