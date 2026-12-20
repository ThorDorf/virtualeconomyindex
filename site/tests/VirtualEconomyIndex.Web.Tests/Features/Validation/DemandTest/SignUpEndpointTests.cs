using System.Net;
using VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

public sealed class SignUpEndpointTests
{
    [Fact]
    public async Task A_valid_sign_up_is_stored_for_12_months_and_counted_once()
    {
        var signUps = new InMemorySignUpWriter();
        var events = new RecordingWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields());

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        var row = Assert.Single(signUps.Rows);
        Assert.Equal("visitor@example.com", row.Request.NormalizedEmail);
        Assert.Equal("alerts", row.Request.ChoiceKeys);
        Assert.Equal(DemandTestHost.SlotName, row.Request.PageType);
        Assert.Equal(DemandTestHost.Now.UtcDateTime.AddMonths(12), row.DeleteAfterUtc);
        Assert.Equal([(DateOnly.FromDateTime(DemandTestHost.Now.UtcDateTime), DemandTestHost.ExperimentKey, "variant", "sign-up")], events.Calls);
    }

    [Fact]
    public async Task A_second_sign_up_with_the_same_address_adds_no_row_and_no_count()
    {
        var signUps = new InMemorySignUpWriter();
        var events = new RecordingWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();

        using var first = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields("visitor@example.com"));
        using var second = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields(" VISITOR@example.com "));

        Assert.Equal(HttpStatusCode.NoContent, second.StatusCode);
        Assert.Single(signUps.Rows);
        Assert.Single(events.Calls);
    }

    [Fact]
    public async Task A_honeypot_hit_answers_204_and_stores_nothing()
    {
        var signUps = new InMemorySignUpWriter();
        var events = new RecordingWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();
        var fields = DemandTestHost.ValidFields();
        fields.RemoveAll(field => field.Key == "website");
        fields.Add(new("website", "https://spam.example"));

        using var response = await DemandTestHost.PostAsync(client, fields);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(signUps.Rows);
        Assert.Empty(events.Calls);
    }

    [Theory]
    [InlineData("email", "not-an-address")]
    [InlineData("email", "")]
    [InlineData("experiment", "val-unknown")]
    [InlineData("arm", "unknown-arm")]
    [InlineData("page-type", "Not A Key")]
    public async Task An_invalid_field_answers_400_and_stores_nothing(string field, string value)
    {
        var signUps = new InMemorySignUpWriter();
        var events = new RecordingWriter();
        using var host = new DemandTestHost(signUps, events);
        using var client = host.Factory.CreateClient();
        var fields = DemandTestHost.ValidFields();
        fields.RemoveAll(pair => pair.Key == field);
        fields.Add(new(field, value));

        using var response = await DemandTestHost.PostAsync(client, fields);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Rows);
        Assert.Empty(events.Calls);
    }

    [Theory]
    [InlineData(true, false, "2027-03-01", "2027-03-31")]
    [InlineData(true, true, "2027-03-11", "2027-03-31")]
    [InlineData(true, true, "2027-03-01", "2027-03-09")]
    public async Task A_disabled_or_expired_experiment_answers_400(bool enabled, bool experimentEnabled, string startsOn, string endsOn)
    {
        var signUps = new InMemorySignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingWriter(), enabled: enabled, experimentEnabled: experimentEnabled, startsOn: startsOn, endsOn: endsOn);
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(signUps.Rows);
    }

    [Fact]
    public async Task With_validation_switched_off_the_endpoint_is_not_mapped()
    {
        var signUps = new InMemorySignUpWriter();
        using var host = new DemandTestHost(signUps, new RecordingWriter(), enabled: false);
        using var client = host.Factory.CreateClient();

        using var response = await DemandTestHost.PostAsync(client, DemandTestHost.ValidFields());

        Assert.NotEqual(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(signUps.Rows);
    }
}
