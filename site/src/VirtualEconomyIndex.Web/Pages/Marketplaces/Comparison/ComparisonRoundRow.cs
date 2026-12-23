namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Comparison;

/// <summary>One round as the page prints it.</summary>
/// <param name="Name">What is measured.</param>
/// <param name="First">The number of the first marketplace, formatted.</param>
/// <param name="Second">The number of the second marketplace, formatted.</param>
/// <param name="FirstPercent">The length of the bar of the first marketplace, of its half of the page.</param>
/// <param name="SecondPercent">The length of the bar of the second marketplace.</param>
/// <param name="Better">The side with the better number.</param>
/// <param name="Text">The round in a sentence, or null when the numbers say it all.</param>
public sealed record ComparisonRoundRow(
    string Name,
    string First,
    string Second,
    decimal FirstPercent,
    decimal SecondPercent,
    ComparisonSide Better,
    string? Text);
