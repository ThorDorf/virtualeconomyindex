using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.AccountServices.InventoryRequests;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class InventoryFetchRequestServiceTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string Game = "cs2";
    private const string Redline = "AK-47 | Redline (Field-Tested)";
    private static readonly string Visitor = new('a', 64);

    private readonly FakeTimeProvider time = new(new DateTimeOffset(DatabaseFixture.SampleNowUtc));
    private ServiceProvider provider = null!;
    private AsyncServiceScope scope;

    private IInventoryFetchRequestService Service => scope.ServiceProvider.GetRequiredService<IInventoryFetchRequestService>();

    private DbSet<InventoryImport> Rows => scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<InventoryImport>();

    public Task InitializeAsync()
    {
        provider = fixture.CreateServiceProvider(services =>
        {
            services.AddSingleton<TimeProvider>(time);
            services.AddOptions<InventoryOptions>();
            services.AddScoped<IInventoryFetchRequestService, InventoryFetchRequestService>();
        });
        scope = provider.CreateAsyncScope();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await Rows.Where(row => row.RequesterAddressHash == Visitor).ExecuteDeleteAsync();
        await scope.DisposeAsync();
        await provider.DisposeAsync();
    }

    [Fact]
    public async Task A_finished_read_is_used_again_until_it_is_too_old_and_opens_until_it_expires()
    {
        const string identifier = "76561190000000011";
        var token = await RequestAsync(identifier);
        await Service.CompleteAsync(token, InventoryImportStatus.Done, identifier, [new InventoryLine(Redline, 2)], CancellationToken.None);

        Assert.Equal(token, await RequestAsync("https://steamcommunity.com/profiles/" + identifier));
        var result = await Service.GetAsync(token, CancellationToken.None);
        Assert.Equal(InventoryImportStatus.Done, result!.State);
        Assert.Equal([new InventoryLine(Redline, 2)], result.Lines);
        Assert.Single((await Service.FindRecentAsync(Game, identifier, CancellationToken.None))!);

        time.Advance(TimeSpan.FromMinutes(61));
        Assert.Null(await Service.FindRecentAsync(Game, identifier, CancellationToken.None));
        Assert.NotEqual(token, await RequestAsync(identifier));
        Assert.NotNull(await Service.GetAsync(token, CancellationToken.None));

        time.Advance(TimeSpan.FromHours(23));
        Assert.Null(await Service.GetAsync(token, CancellationToken.None));
    }

    [Fact]
    public async Task The_entered_name_is_gone_once_the_read_has_ended()
    {
        var token = await RequestAsync("steamcommunity.com/id/some-name");
        Assert.Equal("some-name", (await Service.GetAsync(token, CancellationToken.None))!.ProfileName);

        await Service.CompleteAsync(token, InventoryImportStatus.NotFound, null, [], CancellationToken.None);

        var row = await Rows.AsNoTracking().SingleAsync(candidate => candidate.ResultToken == token);
        Assert.Equal(InventoryImportStatus.NotFound, row.Status);
        Assert.DoesNotContain("some-name", row.ResultJson ?? string.Empty, StringComparison.Ordinal);
        Assert.DoesNotContain("some-name", row.SteamIdentifier, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_read_ends_once()
    {
        var token = await RequestAsync("76561190000000012");
        await Service.CompleteAsync(token, InventoryImportStatus.PrivateInventory, "76561190000000012", [], CancellationToken.None);
        await Service.CompleteAsync(token, InventoryImportStatus.Done, "76561190000000012", [new InventoryLine(Redline, 1)], CancellationToken.None);

        Assert.Equal(InventoryImportStatus.PrivateInventory, (await Service.GetAsync(token, CancellationToken.None))!.State);
    }

    [Fact]
    public async Task A_visitor_can_ask_for_five_profiles_an_hour()
    {
        for (var number = 0; number < 5; number++)
        {
            await RequestAsync($"7656119000000002{number}");
        }

        Assert.Equal(InventoryFetchRequestStatus.VisitorLimitReached, (await AskAsync("76561190000000030")).Status);
        time.Advance(TimeSpan.FromMinutes(61));
        Assert.Equal(InventoryFetchRequestStatus.Accepted, (await AskAsync("76561190000000030")).Status);
    }

    [Fact]
    public async Task What_is_not_a_profile_is_refused_and_an_unknown_token_has_no_result()
    {
        Assert.Equal(new InventoryFetchRequestResult(InventoryFetchRequestStatus.ProfileInvalid, null), await AskAsync("nonsense"));
        Assert.Null(await Service.GetAsync(new string('z', 22), CancellationToken.None));
        Assert.Null(await Service.GetAsync("short", CancellationToken.None));
    }

    [Fact]
    public async Task Holdings_keep_the_order_and_only_known_items_have_a_page_and_a_price()
    {
        var holdings = await Service.ReadHoldingsAsync(Game, [new InventoryLine("Loyalty Badge", 3), new InventoryLine(Redline, 2)], CancellationToken.None);

        Assert.Equal(["Loyalty Badge", Redline], holdings.Select(holding => holding.MarketHashName));
        Assert.Equal((3, null, null), (holdings[0].Quantity, holdings[0].ItemSlug, holdings[0].ReferencePrice));
        Assert.Equal((2, "ak-47-redline", 31.65m), (holdings[1].Quantity, holdings[1].ItemSlug, holdings[1].ReferencePrice));
    }

    private Task<InventoryFetchRequestResult> AskAsync(string profile) => Service.RequestAsync(Game, profile, Visitor, CancellationToken.None);

    private async Task<string> RequestAsync(string profile)
    {
        var answer = await AskAsync(profile);
        Assert.Equal(InventoryFetchRequestStatus.Accepted, answer.Status);
        return answer.ResultToken!;
    }
}
