namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>The model of <c>_Calculator.cshtml</c>.</summary>
/// <param name="Title">The title of the link to the calculator.</param>
/// <param name="Text">What the calculator does.</param>
/// <param name="Url">The calculator with this marketplace as the place to sell.</param>
/// <param name="Sale">What is left of an example sale; null while the seller fee is not one known number.</param>
public sealed record CalculatorModel(string Title, string Text, string Url, SaleExample? Sale);
