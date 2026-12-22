namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist;

/// <summary>The result of one <see cref="ILaunchCheck"/>. <see cref="Detail"/> is operator text.</summary>
public sealed record LaunchCheckResult(string Name, LaunchCheckOutcome LaunchCheckOutcome, string Detail);
