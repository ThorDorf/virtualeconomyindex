namespace VirtualEconomyIndex.Web.Features.Validation.Counter;

/// <summary>The JSON body of <c>POST /validation/events/</c>.</summary>
public sealed record ValidationEventRequest(string? ExperimentKey, string? ArmKey, string? EventName);
