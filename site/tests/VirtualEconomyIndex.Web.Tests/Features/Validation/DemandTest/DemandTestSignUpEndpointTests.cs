using System.Net;
using VirtualEconomyIndex.Web.Features.Validation.DemandTest;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

public sealed class DemandTestSignUpEndpointTests
{
    [Fact]
    public async Task A_valid_sign_up_is_stored_normalised_with_a_deletion_date_12_months_ahead_and_counted_once()
    {
        var signUps = new RecordingSignUpWriter();
        var events = new RecordingEventWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("  Reader@Example.COM ", "variant", "telegram-alert", "email-alert"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var record = Assert.Single(signUps.Records);
        Assert.Equal("val-e99", record.ExperimentKey);
        Assert.Equal("variant", record.ArmKey);
        Assert.Equal("reader@example.com", record.NormalizedEmail);
        Assert.Equal("email-alert,telegram-alert", record.ChoiceKeys);
        Assert.Equal("slot-a", record.PageType);
        Assert.Equal(DemandTestHost.Now.UtcDateTime, record.CreatedAtUtc);
        Assert.Equal(new DateTime(2028, 3, 10, 12, 0, 0, DateTimeKind.Utc), record.DeleteAfterUtc);
        Assert.Equal([(new DateOnly(2027, 3, 10), "val-e99", "variant", "sign-up")], events.Calls);
    }

    [Fact]
    public async Task No_ticked_choice_is_stored_as_null()
    {
        var signUps = new RecordingSignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingEventWriter());
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields());

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Null(Assert.Single(signUps.Records).ChoiceKeys);
    }

    [Fact]
    public async Task A_repeated_address_answers_204_and_adds_no_count()
    {
        var signUps = new RecordingSignUpWriter(result: false);
        var events = new RecordingEventWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields());

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Single(signUps.Records);
        Assert.Empty(events.Calls);
    }

    [Fact]
    public async Task A_filled_honeypot_is_answered_204_and_nothing_is_stored_or_counted()
    {
        var signUps = new RecordingSignUpWriter();
        var events = new RecordingEventWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();
        var fields = DemandTestHost.ValidFields();
        fields.RemoveAll(field => field.Key == "Website");
        fields.Add(new("Website", "https://spam.example"));

        using var response = await DemandTestHost.PostAsync(client, fields);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(signUps.Records);
        Assert.Empty(events.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-an-address")]
    [InlineData("two@@example.com")]
    [InlineData("a b@example.com")]
    [InlineData("name@localhost")]
    public async Task A_bad_address_is_rejected(string email)
    {
        var signUps = new RecordingSignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingEventWriter());
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields(email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Records);
    }

    [Fact]
    public async Task An_address_longer_than_the_column_is_rejected()
    {
        var signUps = new RecordingSignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingEventWriter());
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields(new string('a', 250) + "@example.com"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Records);
    }

    [Theory]
    [InlineData("ExperimentKey", "val-e00")]
    [InlineData("ArmKey", "no-such-arm")]
    [InlineData("SlotName", "unknown-slot")]
    public async Task An_unknown_experiment_arm_or_slot_is_rejected(string field, string value)
    {
        var signUps = new RecordingSignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingEventWriter());
        using var client = host.Factory.CreateClient();
        var fields = DemandTestHost.ValidFields();
        fields.RemoveAll(item => item.Key == field);
        fields.Add(new(field, value));

        using var response = await DemandTestHost.PostAsync(client, fields);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Records);
    }

    [Fact]
    public async Task A_choice_that_is_not_configured_is_rejected()
    {
        var signUps = new RecordingSignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingEventWriter());
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("a@example.com", "control", "sms-alert"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Records);
    }

    [Theory]
    [InlineData(false, "2027-03-01", "2027-03-31")]
    [InlineData(true, "2027-03-11", "2027-03-31")]
    [InlineData(true, "2027-03-01", "2027-03-09")]
    public async Task A_disabled_or_expired_experiment_takes_no_sign_up(bool enabled, string startsOn, string endsOn)
    {
        var signUps = new RecordingSignUpWriter();
        var events = new RecordingEventWriter();
        using var host = new DemandTestHost(signUps, events, enabled: enabled, startsOn: startsOn, endsOn: endsOn);
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Records);
        Assert.Empty(events.Calls);
    }

    [Fact]
    public async Task A_body_that_is_not_a_form_is_rejected()
    {
        using var host = new DemandTestHost(new RecordingSignUpWriter(), new RecordingEventWriter());
        using var client = host.Factory.CreateClient();

        using var response = await client.PostAsync(new Uri(DemandTestSignUpEndpoint.Path, UriKind.Relative), new StringContent("{}", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
