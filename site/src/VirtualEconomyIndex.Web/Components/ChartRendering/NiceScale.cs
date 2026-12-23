namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>
/// The value scale of a chart (design document section 6.1, "Value axis"): five ticks at a step of 1, 2, 2.5 or 5
/// times a power of ten that cover the data range padded by 8 percent on each side. The scale runs from the lowest
/// tick to the highest, so the ticks sit at 0, 25, 50, 75 and 100 percent of the plot height. The scale is never
/// forced to include zero; padding does not take a scale of values that are all zero or more below zero, because
/// a negative price cannot exist.
/// </summary>
public sealed class NiceScale
{
    /// <summary>The number of ticks.</summary>
    public const int TickCount = 5;

    /// <summary>The share of the data range added below the minimum and above the maximum.</summary>
    public const decimal PaddingFraction = 0.08m;

    private static readonly decimal[] StepMultipliers = [1m, 2m, 2.5m, 5m];

    /// <summary>More steps, so that lines around zero fill the plot.</summary>
    private static readonly decimal[] FineStepMultipliers = [1m, 1.5m, 2m, 2.5m, 3m, 4m, 5m, 6m, 8m];

    private NiceScale(decimal step, IReadOnlyList<decimal> ticks)
    {
        Step = step;
        Ticks = ticks;
    }

    /// <summary>The distance between two ticks.</summary>
    public decimal Step { get; }

    /// <summary>The five tick values from the lowest to the highest.</summary>
    public IReadOnlyList<decimal> Ticks { get; }

    /// <summary>The value at the bottom of the plot, the lowest tick.</summary>
    public decimal Minimum => Ticks[0];

    /// <summary>The value at the top of the plot, the highest tick.</summary>
    public decimal Maximum => Ticks[^1];

    /// <summary>
    /// The scale for data from <paramref name="dataMinimum"/> to <paramref name="dataMaximum"/>. When
    /// <paramref name="resolution"/> is above zero, only steps that are whole multiples of it are used, so that every
    /// tick prints a distinct label at the precision of the unit (one cent for prices). A flat series is padded by
    /// 8 percent of its value, or by 1 when the value is zero. <paramref name="hasFineSteps"/> allows steps such as 15 and 30.
    /// </summary>
    public static NiceScale Create(decimal dataMinimum, decimal dataMaximum, decimal resolution = 0m, bool hasFineSteps = false)
    {
        if (dataMinimum > dataMaximum)
        {
            throw new ArgumentException("The data minimum is above the data maximum.", nameof(dataMinimum));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(resolution);

        var span = dataMaximum - dataMinimum;
        var padding = span > 0m ? span * PaddingFraction : Math.Abs(dataMinimum) * PaddingFraction;
        if (padding == 0m)
        {
            padding = 1m;
        }

        var lower = dataMinimum - padding;
        var upper = dataMaximum + padding;
        if (dataMinimum >= 0m && lower < 0m)
        {
            lower = 0m;
        }

        var intervals = TickCount - 1;
        var rawStep = (upper - lower) / intervals;
        var power = 1m;
        while (power > rawStep)
        {
            power /= 10m;
        }

        while (power * 10m <= rawStep)
        {
            power *= 10m;
        }

        while (true)
        {
            foreach (var multiplier in hasFineSteps ? FineStepMultipliers : StepMultipliers)
            {
                var step = multiplier * power;
                if (step < rawStep || (resolution > 0m && (step < resolution || step % resolution != 0m)))
                {
                    continue;
                }

                var first = Math.Floor(lower / step) * step;
                if (first + (intervals * step) >= upper)
                {
                    var ticks = new decimal[TickCount];
                    for (var index = 0; index < TickCount; index++)
                    {
                        ticks[index] = first + (index * step);
                    }

                    return new NiceScale(step, ticks);
                }
            }

            power *= 10m;
        }
    }
}
