namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>The web process: when it started and how much memory it holds.</summary>
public sealed record ProcessFacts(DateTime StartedAtUtc, long WorkingSetBytes);
