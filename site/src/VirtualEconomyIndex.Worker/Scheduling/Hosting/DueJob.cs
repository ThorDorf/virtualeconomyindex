namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>A job that is due, and the time from which it is due (architecture section 4.1 step 5).</summary>
/// <param name="JobName">The job name.</param>
/// <param name="DueSinceUtc">The time from which it is due.</param>
/// <param name="Position">Its place in the call: a lower number goes first (<see cref="Running.JobRunnerOptions.FirstJobs"/>).</param>
/// <param name="IsOverdue">The last job that waited too long: its first step goes before every other job.</param>
/// <param name="HasFailed">Its last step failed a short time ago, so it goes behind the others of its place.</param>
/// <param name="NeededTime">With less of the call left, it waits for the next call.</param>
public sealed record DueJob(string JobName, DateTime DueSinceUtc, int Position, bool IsOverdue, bool HasFailed = false, TimeSpan NeededTime = default);
