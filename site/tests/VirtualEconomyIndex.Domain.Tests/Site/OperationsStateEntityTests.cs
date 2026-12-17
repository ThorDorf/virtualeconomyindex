using System.Reflection;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Domain.Tests.Site;

/// <summary>
/// Shape checks for <c>job_state</c> and <c>application_log</c> (data model section 2.6), which DAT-012 configures.
/// </summary>
public sealed class OperationsStateEntityTests
{
    public static TheoryData<Type, string, Type> Columns => new()
    {
        { typeof(JobState), "JobName", typeof(string) },
        { typeof(JobState), "SavedState", typeof(string) },
        { typeof(JobState), "HasPendingWork", typeof(bool) },
        { typeof(JobState), "CurrentRunStartedAtUtc", typeof(DateTime?) },
        { typeof(JobState), "LastCompletedRunStartedAtUtc", typeof(DateTime?) },
        { typeof(JobState), "LastCompletedAtUtc", typeof(DateTime?) },
        { typeof(JobState), "LastStepStartedAtUtc", typeof(DateTime?) },
        { typeof(JobState), "LastStepFinishedAtUtc", typeof(DateTime?) },
        { typeof(JobState), "RemainingCount", typeof(int?) },
        { typeof(JobState), "ConsecutiveFailureCount", typeof(int) },
        { typeof(JobState), "LastSummary", typeof(string) },
        { typeof(JobState), "CreatedAtUtc", typeof(DateTime) },
        { typeof(JobState), "UpdatedAtUtc", typeof(DateTime) },
        { typeof(ApplicationLogEntry), "Identifier", typeof(long) },
        { typeof(ApplicationLogEntry), "LoggedAtUtc", typeof(DateTime) },
        { typeof(ApplicationLogEntry), "Level", typeof(string) },
        { typeof(ApplicationLogEntry), "Category", typeof(string) },
        { typeof(ApplicationLogEntry), "Message", typeof(string) },
        { typeof(ApplicationLogEntry), "ExceptionText", typeof(string) },
        { typeof(ApplicationLogEntry), "TraceIdentifier", typeof(string) },
        { typeof(ApplicationLogEntry), "JobName", typeof(string) },
        { typeof(ApplicationLogEntry), "ConnectorName", typeof(string) },
        { typeof(ApplicationLogEntry), "JobRunIdentifier", typeof(long?) },
    };

    [Theory]
    [MemberData(nameof(Columns))]
    public void Column_has_a_property_of_the_documented_type(Type entityType, string propertyName, Type expectedType)
    {
        var property = entityType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);

        Assert.NotNull(property);
        Assert.Equal(expectedType, property.PropertyType);
    }

    [Theory]
    [InlineData(typeof(JobState), 13)]
    [InlineData(typeof(ApplicationLogEntry), 10)]
    public void Entity_has_exactly_the_documented_columns(Type entityType, int columnCount)
    {
        Assert.Equal(columnCount, entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance).Length);
        Assert.NotNull(entityType.GetConstructor(Type.EmptyTypes));
    }

    [Fact]
    public void Job_state_is_keyed_by_job_name_and_has_no_identifier()
    {
        Assert.Null(typeof(JobState).GetProperty("Identifier"));
    }
}
