using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>The item of an alert on its own colour: picture, name, price now and the graph with the price of the alert.</summary>
/// <param name="Item">The item.</param>
/// <param name="Tint">The hue step of its picture.</param>
/// <param name="PriceText">The price now as printed, or empty.</param>
/// <param name="Graph">The graph, or null without history.</param>
/// <param name="CanSetPrice">True when the level on the graph can be dragged to another price.</param>
public sealed record AlertItemCard(AlertItem Item, int? Tint, string PriceText, AlertGraph? Graph, bool CanSetPrice = false);
