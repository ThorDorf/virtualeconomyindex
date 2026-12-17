using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace VirtualEconomyIndex.Worker.Scheduling.Hosting;

/// <summary>
/// Reads the schedule of every job when the application starts, so a job without a valid <c>Jobs:&lt;Name&gt;</c> section
/// stops the application at start with a <see cref="JobConfigurationException"/> that names it (architecture section 2.3).
/// </summary>
public sealed class JobScheduleValidationStartupFilter(JobScheduler scheduler) : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        scheduler.ReadSchedules();
        return next;
    }
}
