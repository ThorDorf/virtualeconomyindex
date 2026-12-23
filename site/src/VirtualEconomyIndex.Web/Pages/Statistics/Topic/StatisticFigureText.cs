using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>Prints a figure by its unit.</summary>
public sealed class StatisticFigureText(IDisplayFormatter formatter)
{
    public string? Format(StatisticsFigureReadModel figure)
    {
        ArgumentNullException.ThrowIfNull(figure);

        if (figure.Unit == StatisticsFigureUnit.Text)
        {
            return figure.TextValue;
        }

        if (figure.Unit == StatisticsFigureUnit.Date)
        {
            return figure.ObservedAtUtc is { } observedAtUtc ? formatter.FormatDate(new DateTimeOffset(observedAtUtc, TimeSpan.Zero)) : null;
        }

        return figure.Value is not { } value
            ? null
            : figure.Unit switch
            {
                StatisticsFigureUnit.Money => formatter.FormatPrice(value),
                StatisticsFigureUnit.ChangePercent => formatter.FormatChangePercent(value),
                StatisticsFigureUnit.Percent => formatter.FormatSharePercent(value),
                StatisticsFigureUnit.Count => formatter.FormatCount((long)value, CountContext.Tile),
                StatisticsFigureUnit.IndexValue => formatter.FormatIndexValue(value),
                _ => throw new ArgumentOutOfRangeException(nameof(figure), figure.Unit, "The unit has no format."),
            };
    }
}
