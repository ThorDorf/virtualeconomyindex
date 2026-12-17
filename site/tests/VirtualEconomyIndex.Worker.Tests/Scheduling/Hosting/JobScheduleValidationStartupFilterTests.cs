using VirtualEconomyIndex.Worker.Scheduling;
using VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Hosting;

public sealed class JobScheduleValidationStartupFilterTests
{
    [Fact]
    public void A_job_without_a_schedule_section_stops_the_application_at_start_with_its_name()
    {
        using var factory = new JobRunWebApplicationFactory([ScriptedJob.Completing("UnscheduledJob")], configureSchedules: false);

        var exception = Record.Exception(() => factory.CreateClient().Dispose());

        Assert.NotNull(exception);
        var configurationException = FindInner<JobConfigurationException>(exception);
        Assert.NotNull(configurationException);
        Assert.Equal("UnscheduledJob", configurationException.JobName);
        Assert.Contains("UnscheduledJob", configurationException.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Jobs_with_schedules_start()
    {
        using var factory = new JobRunWebApplicationFactory([ScriptedJob.Completing("ScheduledJob")]);

        using var client = factory.CreateClient();

        Assert.NotNull(client);
    }

    private static T? FindInner<T>(Exception exception)
        where T : Exception
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is T match)
            {
                return match;
            }

            if (current is AggregateException aggregate)
            {
                foreach (var inner in aggregate.InnerExceptions)
                {
                    if (FindInner<T>(inner) is { } found)
                    {
                        return found;
                    }
                }
            }
        }

        return null;
    }
}
