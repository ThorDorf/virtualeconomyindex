#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>One figure a text can quote.</summary>
/// <param name="Key">The topic slug, a dot and the name, for example <c>cs2-case-prices.median-case-price</c>.</param>
/// <param name="Value">The number, or <c>null</c> for a text or a figure without data.</param>
/// <param name="TextValue">The text of a <see cref="StatisticsFigureUnit.Text"/> figure.</param>
/// <param name="Unit">How the figure is printed.</param>
/// <param name="ObservedAtUtc">When the figure was observed.</param>
public sealed record StatisticsFigureReadModel(string Key, decimal? Value, string? TextValue, StatisticsFigureUnit Unit, DateTime? ObservedAtUtc)
{
    public bool HasValue => Value is not null || TextValue is not null || (Unit == StatisticsFigureUnit.Date && ObservedAtUtc is not null);
}
