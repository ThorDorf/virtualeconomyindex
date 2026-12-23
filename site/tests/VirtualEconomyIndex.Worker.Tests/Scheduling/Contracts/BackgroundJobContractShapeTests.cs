using System.Reflection;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

/// <summary>Pins the background job contracts to architecture section 2.3.</summary>
public sealed class BackgroundJobContractShapeTests
{
    private static string[] ConstructorParameters(Type type)
    {
        var constructor = Assert.Single(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance), candidate =>
            candidate.GetParameters().Length != 1 || candidate.GetParameters()[0].ParameterType != type);
        return constructor.GetParameters().Select(parameter => $"{Describe(parameter.ParameterType)} {parameter.Name}").ToArray();
    }

    private static string Describe(Type type)
    {
        var underlying = Nullable.GetUnderlyingType(type);
        if (underlying is not null)
        {
            return underlying.Name + "?";
        }

        return type.IsGenericType
            ? $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(", ", type.GetGenericArguments().Select(Describe))}>"
            : type.Name;
    }

    [Fact]
    public void Background_job_has_a_name_and_exactly_one_method()
    {
        var type = typeof(IBackgroundJob);
        Assert.True(type.IsInterface);

        var methods = type.GetMethods().Where(method => !method.IsSpecialName).ToList();
        var method = Assert.Single(methods);
        Assert.Equal("RunStepAsync", method.Name);
        Assert.Equal(typeof(Task<JobStepResult>), method.ReturnType);
        Assert.Equal(
            ["JobStepContext context", "CancellationToken cancellationToken"],
            method.GetParameters().Select(parameter => $"{parameter.ParameterType.Name} {parameter.Name}"));

        var property = Assert.Single(type.GetProperties());
        Assert.Equal("Name", property.Name);
        Assert.Equal(typeof(string), property.PropertyType);
        Assert.True(property.CanRead);
        Assert.False(property.CanWrite);
    }

    [Fact]
    public void Background_job_source_creates_jobs()
    {
        var method = Assert.Single(typeof(IBackgroundJobSource).GetMethods());
        Assert.Equal("CreateJobs", method.Name);
        Assert.Equal(typeof(IEnumerable<IBackgroundJob>), method.ReturnType);
        Assert.Empty(method.GetParameters());
    }

    [Fact]
    public void Job_step_context_has_the_fields_of_the_architecture()
    {
        Assert.True(typeof(JobStepContext).IsSealed);
        Assert.Equal(
            [
                "Int64 JobRunIdentifier",
                "DateTime StepStartedAtUtc",
                "DateTime DeadlineUtc",
                "DateTime RunStartedAtUtc",
                "DateTime? PreviousSuccessStartedAtUtc",
                "String SavedState",
            ],
            ConstructorParameters(typeof(JobStepContext)));
    }

    [Fact]
    public void Job_step_result_has_the_fields_and_factories_of_the_architecture()
    {
        var type = typeof(JobStepResult);
        Assert.True(type.IsSealed);
        Assert.Equal(
            ["Boolean IsComplete", "String SavedState", "Int32 ProcessedCount", "Int32 FailedCount", "Int32? RemainingCount", "String Summary"],
            ConstructorParameters(type));

        var completed = type.GetMethod(nameof(JobStepResult.Completed), BindingFlags.Public | BindingFlags.Static)!;
        Assert.Equal(type, completed.ReturnType);
        Assert.Equal(
            ["Int32 processedCount", "Int32 failedCount", "String summary"],
            completed.GetParameters().Select(parameter => $"{Describe(parameter.ParameterType)} {parameter.Name}"));

        var continueMethod = type.GetMethod(nameof(JobStepResult.Continue), BindingFlags.Public | BindingFlags.Static)!;
        Assert.Equal(type, continueMethod.ReturnType);
        Assert.Equal(
            ["String savedState", "Int32 processedCount", "Int32 failedCount", "Int32? remainingCount", "String summary"],
            continueMethod.GetParameters().Select(parameter => $"{Describe(parameter.ParameterType)} {parameter.Name}"));
    }

    [Fact]
    public void Job_schedule_options_and_progress_snapshot_have_the_fields_of_the_task()
    {
        Assert.Equal(
            [
                "String Name",
                "Boolean Enabled",
                "Int32? IntervalSeconds",
                "TimeOnly? DailyAtUtc",
                "Int32 TimeoutSeconds",
                "Boolean RunAtStartup",
                "IReadOnlyList<DayOfWeek> DaysOfWeek",
                "Int32? DayOfMonth",
            ],
            ConstructorParameters(typeof(JobScheduleOptions)));

        Assert.Equal(
            ["Boolean HasPendingWork", "DateTime? LastStepFinishedAtUtc", "DateTime? LastCompletedRunStartedAtUtc", "DateTime FirstSeenAtUtc", "Boolean HasFailed"],
            ConstructorParameters(typeof(JobProgressSnapshot)));
    }
}
