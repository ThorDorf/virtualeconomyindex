namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>Decides whether an event is allowed by the registry at a given day.</summary>
public static class ExperimentRegistry
{
    /// <summary>The event name that carries an arm built from the campaign parameters of a link instead of a registered arm.</summary>
    public const string ArrivalEventName = "arrival";

    public static bool IsAllowed(ValidationOptions options, ValidationEventRequest request, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(request);

        if (request.ExperimentKey is null
            || request.ArmKey is null
            || request.EventName is null
            || !options.Experiments.TryGetValue(request.ExperimentKey, out var experiment)
            || !experiment.Enabled
            || today < experiment.StartsOn
            || today > experiment.EndsOn
            || !experiment.Events.Contains(request.EventName, StringComparer.Ordinal))
        {
            return false;
        }

        // An arrival is counted under "<utm_source>-<utm_campaign>" of the link, which no registry can list in advance.
        return request.EventName == ArrivalEventName
            ? ValidationOptionsValidator.IsValidKey(request.ArmKey)
            : experiment.Arms.Any(arm => string.Equals(arm.Name, request.ArmKey, StringComparison.Ordinal));
    }
}
