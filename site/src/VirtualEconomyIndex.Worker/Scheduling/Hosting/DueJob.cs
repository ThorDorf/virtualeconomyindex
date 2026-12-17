namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>A job that is due, and the time from which it is due (architecture section 4.1 step 5).</summary>
public sealed record DueJob(string JobName, DateTime DueSinceUtc);
