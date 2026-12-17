using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Contracts;

public sealed class JobScheduleReaderReadTests
{
    private static IConfiguration Configuration(params (string Key, string? Value)[] values)
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();
    }

    private static JobConfigurationException ReadFails(IConfiguration configuration, string jobName)
    {
        return Assert.Throws<JobConfigurationException>(() => JobScheduleReader.Read(configuration, jobName));
    }

    [Fact]
    public void A_missing_section_throws_with_the_job_name()
    {
        var exception = ReadFails(Configuration(("Jobs:OtherJob:IntervalSeconds", "60")), "HourlyRollupJob");

        Assert.Contains("HourlyRollupJob", exception.Message, StringComparison.Ordinal);
        Assert.Equal("HourlyRollupJob", exception.JobName);
        Assert.Equal("Jobs:HourlyRollupJob", exception.ConfigurationKey);
    }

    [Fact]
    public void An_interval_job_gets_the_defaults()
    {
        var schedule = JobScheduleReader.Read(Configuration(("Jobs:HourlyRollupJob:IntervalSeconds", "600")), "HourlyRollupJob");

        Assert.Equal("HourlyRollupJob", schedule.Name);
        Assert.True(schedule.Enabled);
        Assert.Equal(600, schedule.IntervalSeconds);
        Assert.Null(schedule.DailyAtUtc);
        Assert.Equal(600, schedule.TimeoutSeconds);
        Assert.False(schedule.RunAtStartup);
        Assert.Empty(schedule.DaysOfWeek);
        Assert.Null(schedule.DayOfMonth);
    }

    [Fact]
    public void Every_key_is_read()
    {
        var schedule = JobScheduleReader.Read(
            Configuration(
                ("Jobs:IndexationWeeklyCheckJob:Enabled", "false"),
                ("Jobs:IndexationWeeklyCheckJob:DailyAtUtc", "07:00"),
                ("Jobs:IndexationWeeklyCheckJob:TimeoutSeconds", "30"),
                ("Jobs:IndexationWeeklyCheckJob:RunAtStartup", "true"),
                ("Jobs:IndexationWeeklyCheckJob:DaysOfWeek:0", "Monday"),
                ("Jobs:IndexationWeeklyCheckJob:DaysOfWeek:1", "thursday")),
            "IndexationWeeklyCheckJob");

        Assert.False(schedule.Enabled);
        Assert.Null(schedule.IntervalSeconds);
        Assert.Equal(new TimeOnly(7, 0), schedule.DailyAtUtc);
        Assert.Equal(30, schedule.TimeoutSeconds);
        Assert.True(schedule.RunAtStartup);
        Assert.Equal([DayOfWeek.Monday, DayOfWeek.Thursday], schedule.DaysOfWeek);
    }

    [Fact]
    public void A_monthly_job_reads_its_day_of_month()
    {
        var schedule = JobScheduleReader.Read(
            Configuration(("Jobs:MonthlyJob:DailyAtUtc", "00:10"), ("Jobs:MonthlyJob:DayOfMonth", "28")),
            "MonthlyJob");

        Assert.Equal(28, schedule.DayOfMonth);
    }

    [Fact]
    public void A_name_with_a_colon_addresses_the_nested_section()
    {
        var schedule = JobScheduleReader.Read(
            Configuration(("Jobs:ConnectorPollingJob:Skinport:IntervalSeconds", "300")),
            "ConnectorPollingJob:Skinport");

        Assert.Equal("ConnectorPollingJob:Skinport", schedule.Name);
        Assert.Equal(300, schedule.IntervalSeconds);
    }

    [Fact]
    public void A_connector_polling_job_without_an_interval_uses_the_polling_interval_of_the_connector()
    {
        var schedule = JobScheduleReader.Read(
            Configuration(
                ("Jobs:ConnectorPollingJob:Skinport:Enabled", "true"),
                ("Connectors:Skinport:PollingIntervalSeconds", "900")),
            "ConnectorPollingJob:Skinport");

        Assert.Equal(900, schedule.IntervalSeconds);
    }

    [Fact]
    public void A_connector_polling_job_interval_wins_over_the_polling_interval_of_the_connector()
    {
        var schedule = JobScheduleReader.Read(
            Configuration(
                ("Jobs:ConnectorPollingJob:Skinport:IntervalSeconds", "300"),
                ("Connectors:Skinport:PollingIntervalSeconds", "900")),
            "ConnectorPollingJob:Skinport");

        Assert.Equal(300, schedule.IntervalSeconds);
    }

    [Fact]
    public void A_connector_polling_interval_below_one_names_the_connector_key()
    {
        var exception = ReadFails(
            Configuration(
                ("Jobs:ConnectorPollingJob:Skinport:Enabled", "true"),
                ("Connectors:Skinport:PollingIntervalSeconds", "0")),
            "ConnectorPollingJob:Skinport");

        Assert.Equal("Connectors:Skinport:PollingIntervalSeconds", exception.ConfigurationKey);
    }

    [Fact]
    public void A_startup_delay_is_accepted_and_ignored()
    {
        var schedule = JobScheduleReader.Read(
            Configuration(("Jobs:CatalogueImportJob:IntervalSeconds", "21600"), ("Jobs:CatalogueImportJob:StartupDelaySeconds", "30")),
            "CatalogueImportJob");

        Assert.Equal(21600, schedule.IntervalSeconds);
    }

    [Fact]
    public void Neither_interval_nor_daily_time_throws()
    {
        var exception = ReadFails(Configuration(("Jobs:SomeJob:Enabled", "true")), "SomeJob");

        Assert.Contains("SomeJob", exception.Message, StringComparison.Ordinal);
        Assert.Contains("IntervalSeconds", exception.Message, StringComparison.Ordinal);
        Assert.Contains("DailyAtUtc", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Both_interval_and_daily_time_throw()
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:IntervalSeconds", "60"), ("Jobs:SomeJob:DailyAtUtc", "05:00")),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:IntervalSeconds", exception.ConfigurationKey);
        Assert.Contains("DailyAtUtc", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    public void An_interval_below_one_throws(string value)
    {
        var exception = ReadFails(Configuration(("Jobs:SomeJob:IntervalSeconds", value)), "SomeJob");

        Assert.Equal("SomeJob", exception.JobName);
        Assert.Equal("Jobs:SomeJob:IntervalSeconds", exception.ConfigurationKey);
        Assert.Contains("Jobs:SomeJob:IntervalSeconds", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("5:00")]
    [InlineData("24:00")]
    [InlineData("05:60")]
    [InlineData("05:00:00")]
    [InlineData("five")]
    public void A_daily_time_that_is_not_hours_and_minutes_throws(string value)
    {
        var exception = ReadFails(Configuration(("Jobs:SomeJob:DailyAtUtc", value)), "SomeJob");

        Assert.Equal("Jobs:SomeJob:DailyAtUtc", exception.ConfigurationKey);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void A_timeout_below_one_throws(string value)
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:IntervalSeconds", "60"), ("Jobs:SomeJob:TimeoutSeconds", value)),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:TimeoutSeconds", exception.ConfigurationKey);
    }

    [Fact]
    public void Days_of_week_without_a_daily_time_throw()
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:IntervalSeconds", "60"), ("Jobs:SomeJob:DaysOfWeek:0", "Monday")),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:DaysOfWeek", exception.ConfigurationKey);
    }

    [Fact]
    public void Day_of_month_without_a_daily_time_throws()
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:IntervalSeconds", "60"), ("Jobs:SomeJob:DayOfMonth", "1")),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:DayOfMonth", exception.ConfigurationKey);
    }

    [Fact]
    public void Days_of_week_together_with_day_of_month_throw()
    {
        var exception = ReadFails(
            Configuration(
                ("Jobs:SomeJob:DailyAtUtc", "05:00"),
                ("Jobs:SomeJob:DaysOfWeek:0", "Monday"),
                ("Jobs:SomeJob:DayOfMonth", "1")),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:DayOfMonth", exception.ConfigurationKey);
        Assert.Contains("DaysOfWeek", exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Montag")]
    [InlineData("Mon")]
    [InlineData("1")]
    public void A_day_name_that_is_not_english_throws(string value)
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:DailyAtUtc", "05:00"), ("Jobs:SomeJob:DaysOfWeek:0", value)),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:DaysOfWeek", exception.ConfigurationKey);
        Assert.Contains(value, exception.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("29")]
    [InlineData("31")]
    public void A_day_of_month_outside_1_to_28_throws(string value)
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:DailyAtUtc", "05:00"), ("Jobs:SomeJob:DayOfMonth", value)),
            "SomeJob");

        Assert.Equal("Jobs:SomeJob:DayOfMonth", exception.ConfigurationKey);
    }

    [Theory]
    [InlineData("Enabled", "yes")]
    [InlineData("RunAtStartup", "1")]
    [InlineData("TimeoutSeconds", "ten")]
    public void A_value_of_the_wrong_type_throws_with_its_key(string key, string value)
    {
        var exception = ReadFails(
            Configuration(("Jobs:SomeJob:IntervalSeconds", "60"), ($"Jobs:SomeJob:{key}", value)),
            "SomeJob");

        Assert.Equal($"Jobs:SomeJob:{key}", exception.ConfigurationKey);
    }
}
