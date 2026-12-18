using System.Net;
using System.Net.Http.Json;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.Counter;

public sealed class ValidationEventEndpointTests
{
    [Theory]
    [InlineData("val-unknown", "control", "click")]
    [InlineData("val-e99", "unknown-arm", "click")]
    [InlineData("val-e99", "control", "unknown-event")]
    [InlineData(null, "control", "click")]
    [InlineData("val-e99", null, "click")]
    [InlineData("val-e99", "control", null)]
    public async Task An_unknown_experiment_arm_or_event_returns_400_and_writes_nothing(string? experimentKey, string? armKey, string? eventName)
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        using var response = await ValidationTestHost.PostAsync(client, experimentKey, armKey, eventName);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(writer.Calls);
    }

    [Fact]
    public async Task A_body_that_is_not_JSON_returns_400()
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        using var response = await client.PostAsync(new Uri("/validation/events/", UriKind.Relative), new StringContent("not json", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(writer.Calls);
    }

    [Theory]
    [InlineData("2027-03-11", "2027-03-31")]
    [InlineData("2027-03-01", "2027-03-09")]
    public async Task A_day_outside_the_experiment_dates_returns_400_and_writes_nothing(string startsOn, string endsOn)
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer, startsOn: startsOn, endsOn: endsOn);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        using var response = await ValidationTestHost.PostAsync(client, "val-e99", "control", "click");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(writer.Calls);
    }

    [Theory]
    [InlineData("2027-03-10", "2027-03-10")]
    [InlineData("2027-03-01", "2027-03-31")]
    public async Task A_valid_post_returns_204_with_no_store_and_counts_once_for_the_day(string startsOn, string endsOn)
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer, startsOn: startsOn, endsOn: endsOn);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        using var response = await ValidationTestHost.PostAsync(client, "val-e99", "variant", "click");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Equal([(new DateOnly(2027, 3, 10), "val-e99", "variant", "click")], writer.Calls);
    }

    [Fact]
    public async Task An_arrival_is_counted_under_a_campaign_arm_that_is_not_in_the_registry()
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        using var accepted = await ValidationTestHost.PostAsync(client, "val-e99", "reddit-launch-post", "arrival");
        using var rejected = await ValidationTestHost.PostAsync(client, "val-e99", "Not Valid!", "arrival");

        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Single(writer.Calls);
    }

    [Fact]
    public async Task A_crawler_is_answered_with_204_and_not_counted()
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer);
        using var client = ValidationTestHost.CreateClient(host.Factory, "Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)");

        using var response = await ValidationTestHost.PostAsync(client, "val-e99", "control", "exposure");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(writer.Calls);
    }

    [Fact]
    public async Task The_sixty_first_request_in_a_minute_from_one_address_is_rejected_with_429()
    {
        var writer = new RecordingWriter();
        using var host = new ValidationTestHost(writer, permitLimit: 3);
        using var client = ValidationTestHost.CreateClient(host.Factory);

        for (var request = 0; request < 3; request++)
        {
            using var allowed = await ValidationTestHost.PostAsync(client, "val-e99", "control", "click");
            Assert.Equal(HttpStatusCode.NoContent, allowed.StatusCode);
        }

        using var rejected = await ValidationTestHost.PostAsync(client, "val-e99", "control", "click");

        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal(3, writer.Calls.Count);
    }

    [Fact]
    public async Task The_endpoint_is_not_mapped_while_the_switch_is_off()
    {
        using var factory = new Hosting.HostingWebApplicationFactory();
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync(new Uri("/validation/events/", UriKind.Relative), new { experimentKey = "val-e99", armKey = "control", eventName = "click" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
