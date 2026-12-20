namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>Decides which experiments are live: enabled, inside their dates, and with at least one arm.</summary>
public static class DemandTestSchedule
{
    /// <summary>True when <paramref name="experiment"/> runs on <paramref name="today"/>.</summary>
    public static bool IsLive(DemandTestOptions options, DemandTestExperimentOptions? experiment, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(options);

        return options.Enabled
            && experiment is not null
            && experiment.Enabled
            && experiment.Arms.Count > 0
            && today >= experiment.StartsOn
            && today <= experiment.EndsOn;
    }

    /// <summary>The live experiments of a slot, in configured order; an unknown slot has none.</summary>
    public static IReadOnlyList<(string Key, DemandTestExperimentOptions Experiment)> LiveExperiments(DemandTestOptions options, string slotName, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!options.Enabled || !options.Slots.TryGetValue(slotName, out var keys))
        {
            return [];
        }

        var live = new List<(string, DemandTestExperimentOptions)>();
        foreach (var key in keys)
        {
            if (options.Experiments.TryGetValue(key, out var experiment) && IsLive(options, experiment, today))
            {
                live.Add((key, experiment));
            }
        }

        return live;
    }
}
