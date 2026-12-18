namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

public interface IValidationEventWriter
{
    /// <summary>Adds one to the counter of <paramref name="eventDate"/>, experiment, arm and event.</summary>
    Task IncrementAsync(DateOnly eventDate, string experimentKey, string armKey, string eventName, CancellationToken cancellationToken);
}
