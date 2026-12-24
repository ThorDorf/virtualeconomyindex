using System.Text.Json;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>The prices of <c>prime-sets.json</c> within the days the settings allow, and what they have in common.</summary>
public sealed class PrimeSetPrices
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Pages.PrimeSets.prime-sets.json";

    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web);

    public PrimeSetPrices(IOptions<PrimeSetOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        using var stream = typeof(PrimeSetPrices).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        var file = JsonSerializer.Deserialize<PrimeSetFile>(stream, Format) ?? throw new InvalidOperationException($"The resource {ResourceName} is empty.");
        LastDay = file.LastDay;
        ReturnedForGood = file.ReturnedForGood;
        ReturnFrom = file.ReturnFrom;
        ReturnUntil = file.ReturnUntil;
        Returning = file.Returning;

        var firstDay = LastDay.AddDays(-options.Value.HistoryDays);
        Vaulted = [.. file.Vaulted
            .Where(set => set.Vaulted >= firstDay)
            .Select(set => set with { Weeks = [.. set.Weeks.Select((price, index) => set.Vaulted.AddDays(7 * (index - PrimeSet.WeeksBefore)) >= firstDay ? price : null)] })
            .OrderByDescending(set => set.Vaulted)];
        AfterThreeMonths = PrimeSetOutcome.Of(Vaulted, set => set.AfterThreeMonths);
        AfterYear = PrimeSetOutcome.Of(Vaulted, set => set.AfterYear);
        TypicalGains = [.. Enumerable.Range(0, PrimeSet.WeeksBefore + PrimeSet.WeeksAfter + 1).Select(week => GainInWeek(Vaulted, week))];
    }

    public DateOnly LastDay { get; }

    /// <summary>The newest first.</summary>
    public IReadOnlyList<PrimeSet> Vaulted { get; }

    public PrimeSetOutcome AfterThreeMonths { get; }

    public PrimeSetOutcome AfterYear { get; }

    /// <summary>For every week the middle difference to the price at vaulting.</summary>
    public IReadOnlyList<decimal?> TypicalGains { get; }

    public IReadOnlyList<ReturnedPrimeSet> ReturnedForGood { get; }

    public DateOnly ReturnFrom { get; }

    public DateOnly ReturnUntil { get; }

    public IReadOnlyList<ReturningPrimeSet> Returning { get; }

    /// <summary>The middle value: half are higher, half are lower. Null without values.</summary>
    public static decimal? Middle(IEnumerable<decimal> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? null : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2m;
    }

    private static decimal? GainInWeek(IReadOnlyList<PrimeSet> sets, int week) =>
        Middle(sets.Where(set => set.Weeks[week] is not null).Select(set => set.Weeks[week]!.Value - set.AtVaulting));

    private sealed record PrimeSetFile(
        DateOnly LastDay,
        IReadOnlyList<PrimeSet> Vaulted,
        IReadOnlyList<ReturnedPrimeSet> ReturnedForGood,
        DateOnly ReturnFrom,
        DateOnly ReturnUntil,
        IReadOnlyList<ReturningPrimeSet> Returning);
}

/// <summary>What sets did in one length of time.</summary>
/// <param name="Count">How many sets were vaulted that long ago.</param>
/// <param name="Rose">How many of them cost more than at vaulting.</param>
/// <param name="Gain">The middle difference in platinum.</param>
public sealed record PrimeSetOutcome(int Count, int Rose, decimal Gain)
{
    public static PrimeSetOutcome Of(IReadOnlyList<PrimeSet> sets, Func<PrimeSet, decimal?> later)
    {
        var gains = sets.Where(set => later(set) is not null).Select(set => later(set)!.Value - set.AtVaulting).ToList();
        return new PrimeSetOutcome(gains.Count, gains.Count(gain => gain > 0m), PrimeSetPrices.Middle(gains) ?? 0m);
    }
}
