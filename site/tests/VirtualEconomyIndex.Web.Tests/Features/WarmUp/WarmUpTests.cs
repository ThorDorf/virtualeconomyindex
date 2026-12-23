using System.Collections.Concurrent;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition.Jobs;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Features.WarmUp;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Tests.Features.WarmUp;

public sealed class WarmUpTests
{
    private const string Origin = "https://virtualeconomyindex.com";

    private static readonly JobStepCompletion EndOfStep = new("PriceJob", "Succeeded", DateTime.UnixEpoch);

    private static readonly JobStepCompletion EndOfCall = new(null, null, DateTime.UnixEpoch);

    private readonly ConcurrentQueue<string> made = [];

    [Fact]
    public async Task The_pages_and_the_game_hubs_are_ready_for_the_first_visitor()
    {
        using var host = await StartAsync();

        await CompleteAsync(host, EndOfCall);

        Assert.Equal(["warm-up /", "warm-up /cs2/", "warm-up /osrs/"], made);
        using var client = host.GetTestClient();
        client.BaseAddress = new Uri(Origin);
        Assert.Equal("page /cs2/", await client.GetStringAsync("/cs2/"));
        Assert.Equal(3, made.Count);
        Assert.Equal("page /other/", await client.GetStringAsync("/other/"));
        Assert.Equal("visitor /other/", made.Last());
    }

    [Fact]
    public async Task It_runs_after_the_first_step_since_the_start_and_then_only_at_the_end_of_a_call()
    {
        using var host = await StartAsync(new() { ["WarmUp:IncludesGameHubs"] = "false", ["Test:Cached"] = "false" });

        await CompleteAsync(host, EndOfStep);
        Assert.Single(made);
        await CompleteAsync(host, EndOfStep);
        Assert.Single(made);
        await CompleteAsync(host, EndOfCall);
        Assert.Equal(2, made.Count);
    }

    [Fact]
    public async Task Switched_off_it_makes_no_page()
    {
        using var host = await StartAsync(new() { ["WarmUp:Enabled"] = "false" });

        await CompleteAsync(host, EndOfCall);

        Assert.Empty(made);
    }

    private static Task CompleteAsync(IHost host, JobStepCompletion completion) =>
        host.Services.GetRequiredService<IJobStepCompletedHandler>().OnStepCompletedAsync(completion, CancellationToken.None);

    private async Task<IHost> StartAsync(Dictionary<string, string?>? settings = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["WarmUp:Enabled"] = "true",
                ["WarmUp:IncludesGameHubs"] = "true",
                ["WarmUp:Paths:0"] = "/",
                ["WarmUp:Paths:1"] = "/cs2/",
            }.Where(pair => settings is null || pair.Key != "WarmUp:Paths:1"))
            .AddInMemoryCollection(settings ?? [])
            .Build();
        var host = new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(services =>
                {
                    services.AddOutputCache(options => options.AddBasePolicy(policy => policy.Expire(TimeSpan.FromHours(1))));
                    services.AddSingleton<IGameListQuery, TwoGames>();
                    services.Configure<SeoOptions>(options => options.PublicOrigin = Origin);
                    services.AddWarmUp(configuration);
                })
                .Configure(application =>
                {
                    if (configuration["Test:Cached"] != "false")
                    {
                        application.UseOutputCache();
                    }

                    application.Run(context =>
                    {
                        made.Enqueue($"{(RequestPipeline.IsWarmUp(context) ? "warm-up" : "visitor")} {context.Request.Path}");
                        return context.Response.WriteAsync($"page {context.Request.Path}");
                    });
                }))
            .Build();
        await host.StartAsync();
        return host;
    }

    private sealed class TwoGames : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel([new(1, "cs2", "Counter-Strike 2", "CS2", 1), new(2, "osrs", "Old School RuneScape", "OSRS", 1)]));
    }
}
