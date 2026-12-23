using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using AngleSharp;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Channels.Email;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.Accounts;

/// <summary>The account and alert pages through the real host and database; the email transport keeps the messages in memory.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed partial class AccountJourneyIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string ItemPath = "/cs2/items/ak-47-redline/";
    private const string SessionCookieName = "__Secure-virtualeconomyindex-session";
    private const string FormPath = "/account/alerts/create/";
    private const string Visitor = "visitor@example.test";

    private static readonly string[] DifferentPrices = ["20", "19", "18", "17"];

    private HostingWebApplicationFactory factory = null!;
    private int readMessages;

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        factory = CreateFactory();
    }

    public async Task DisposeAsync()
    {
        await factory.DisposeAsync();
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task AVisitorWithoutAnAccountGetsAnAlertWithOneFormAndOneLink()
    {
        using var client = CreateClient(factory);
        using (var item = await client.GetAsync(new Uri(ItemPath, UriKind.Relative)))
        {
            Assert.Contains($"href=\"{FormPath}?item=", await item.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }

        using var sent = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("25,50", ("email", Visitor)));
        Assert.Equal("/account/sign-in/sent/", Location(sent));

        var link = ReadLink();
        using (var opened = await client.GetAsync(new Uri(link, UriKind.Relative)))
        {
            Assert.Contains("Falls to $25.50", await opened.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }

        Assert.Equal(0, await CountAsync<ApplicationUser>(user => user.Email == Visitor));

        using var confirmed = await PostHiddenAsync(client, link);
        Assert.Equal("/account/alerts/?saved=true", Location(confirmed));
        var cookie = Assert.Single(confirmed.Headers.GetValues("Set-Cookie"), value => value.StartsWith(SessionCookieName, StringComparison.Ordinal));
        foreach (var attribute in new[] { "path=/account", "secure", "httponly", "samesite=lax" })
        {
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        }

        var list = await client.GetStringAsync(new Uri("/account/alerts/", UriKind.Relative));
        Assert.Contains("AK-47 | Redline (Field-Tested)", WebUtility.HtmlDecode(list), StringComparison.Ordinal);
        Assert.Contains("Falls to $25.50", list, StringComparison.Ordinal);

        var alert = Assert.Single(await AlertsOfAsync(Visitor));
        Assert.Equal(25.5m, alert.ThresholdValue);
        Assert.Equal(AlertConditionType.PriceBelow, alert.ConditionType);
        Assert.Single(alert.NotificationChannels);
    }

    [Fact]
    public async Task ALinkWorksOnce()
    {
        using var client = CreateClient(factory);
        using var sent = await PostAsync(client, "/account/sign-in/", "/account/sign-in/", ("email", Visitor));
        var link = ReadLink();
        var (first, second) = (CreateClient(factory), CreateClient(factory));

        var answers = await Task.WhenAll(PostHiddenAsync(first, link), PostHiddenAsync(second, link));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.SeeOther);
        Assert.Equal(1, await CountAsync<ApplicationUser>(user => user.Email == Visitor));
        Assert.Contains("no longer works", await client.GetStringAsync(new Uri(link, UriKind.Relative)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheAnswerIsTheSameWithAndWithoutAnAccount()
    {
        using var client = CreateClient(factory);
        foreach (var address in new[] { "free@example.test", "nobody@example.test" })
        {
            using var answer = await PostAsync(client, "/account/sign-in/", "/account/sign-in/", ("email", address));
            Assert.Equal(HttpStatusCode.SeeOther, answer.StatusCode);
            Assert.Equal("/account/sign-in/sent/", Location(answer));
        }

    }

    [Fact]
    public async Task TheFourthLinkInAnHourIsRefusedWithAnExplanation()
    {
        using var client = CreateClient(factory);
        for (var number = 0; number < 3; number++)
        {
            using var sent = await PostAsync(client, "/account/sign-in/", "/account/sign-in/", ("email", Visitor));
            Assert.Equal(HttpStatusCode.SeeOther, sent.StatusCode);
        }

        using var refused = await PostAsync(client, "/account/sign-in/", "/account/sign-in/", ("email", Visitor));

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Contains("Too many links", await refused.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AFiredAlertThatIsTurnedOnAgainWaitsForThePriceToGoBack()
    {
        using var client = await SignInAsync(Visitor);
        using var created = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("20"));
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<Alert>()
                .Where(alert => alert.ThresholdValue == 20m)
                .ExecuteUpdateAsync(update => update.SetProperty(alert => alert.State, AlertState.Triggered).SetProperty(alert => alert.ThresholdValue, 99m));
        }

        var identifier = Assert.Single(await AlertsOfAsync(Visitor)).Identifier.ToString(CultureInfo.InvariantCulture);
        using var resumed = await PostAsync(client, "/account/alerts/", "/account/alerts/", ("alert", identifier), ("action", "resume"));

        var stored = Assert.Single(await AlertsOfAsync(Visitor));
        Assert.Equal(AlertState.Active, stored.State);
        Assert.False(stored.IsArmed);
    }

    [Theory]
    [InlineData("/account/")]
    [InlineData("/account/sign-in/")]
    [InlineData("/account/sign-in/sent/")]
    [InlineData("/account/sign-in/confirm/")]
    [InlineData("/account/alerts/")]
    [InlineData(FormPath)]
    [InlineData("/account/settings/")]
    [InlineData("/account/delete/")]
    public async Task NoAccountPageExistsWhileAccountsAreSwitchedOff(string path)
    {
        await using var switchedOff = CreateFactory(accounts: false);
        using var client = CreateClient(switchedOff);

        using var read = await client.GetAsync(new Uri(path, UriKind.Relative));
        using var written = await client.PostAsync(new Uri(path, UriKind.Relative), new FormUrlEncodedContent([]));

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, written.StatusCode);
    }

    [Fact]
    public async Task ThePublicPagesShowNothingWhileSwitchedOffAndNothingPersonalWhenOn()
    {
        await using var switchedOff = CreateFactory(accounts: false);
        using var client = CreateClient(switchedOff);
        Assert.DoesNotContain("/account/alerts/", await client.GetStringAsync(new Uri(ItemPath, UriKind.Relative)), StringComparison.Ordinal);

        using var visitor = await SignInAsync(Visitor);
        using var page = await visitor.GetAsync(new Uri(ItemPath, UriKind.Relative));
        Assert.DoesNotContain(Visitor, await page.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.False(page.Headers.Contains("Set-Cookie"));
    }

    [Theory]
    [InlineData("/account/")]
    [InlineData("/account/alerts/")]
    [InlineData("/account/settings/")]
    [InlineData("/account/delete/")]
    public async Task APageOfAnAccountAsksForASignIn(string path)
    {
        using var client = CreateClient(factory);

        using var answer = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.SeeOther, answer.StatusCode);
        Assert.Equal("/account/sign-in/?return=" + Uri.EscapeDataString(path), Location(answer));
        Assert.Equal("no-store, private", string.Join(", ", answer.Headers.CacheControl!.ToString().Split(", ").Order()));
        Assert.Contains("noindex", answer.Headers.GetValues("X-Robots-Tag").Single(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task APostWithoutTheFormTokenIsRefused()
    {
        using var client = await SignInAsync(Visitor);

        using var answer = await client.PostAsync(new Uri("/account/delete/", UriKind.Relative), new FormUrlEncodedContent([]));

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Equal(1, await CountAsync<ApplicationUser>(user => user.Email == Visitor));
    }

    [Fact]
    public async Task NobodyCanReadOrChangeTheAlertOfSomebodyElse()
    {
        using var owner = await SignInAsync(Visitor);
        using var created = await PostAsync(owner, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("20"));
        var alert = Assert.Single(await AlertsOfAsync(Visitor));
        using var other = await SignInAsync("other@example.test");
        var identifier = alert.Identifier.ToString(CultureInfo.InvariantCulture);
        using var ownAlert = await PostAsync(other, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("21"));

        using var read = await other.GetAsync(new Uri($"{FormPath}?alert={identifier}", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        foreach (var action in new[] { "pause", "delete" })
        {
            using var answer = await PostAsync(other, "/account/alerts/", "/account/alerts/", ("alert", identifier), ("action", action));
            Assert.Equal(HttpStatusCode.SeeOther, answer.StatusCode);
        }

        using var changed = await PostAsync(other, $"{FormPath}?item={ItemPath}", FormPath, [.. AlertFields("1"), ("alert", identifier)]);
        Assert.Equal(HttpStatusCode.NotFound, changed.StatusCode);
        var untouched = Assert.Single(await AlertsOfAsync(Visitor));
        Assert.Equal(AlertState.Active, untouched.State);
        Assert.Equal(20m, untouched.ThresholdValue);
    }

    [Fact]
    public async Task AnAlertCanBePausedTurnedOnChangedAndDeleted()
    {
        using var client = await SignInAsync(Visitor);
        using var created = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("20"));
        using var twice = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("20"));
        var identifier = Assert.Single(await AlertsOfAsync(Visitor)).Identifier.ToString(CultureInfo.InvariantCulture);

        using var paused = await PostAsync(client, "/account/alerts/", "/account/alerts/", ("alert", identifier), ("action", "pause"));
        Assert.Equal(AlertState.Paused, Assert.Single(await AlertsOfAsync(Visitor)).State);
        using var resumed = await PostAsync(client, "/account/alerts/", "/account/alerts/", ("alert", identifier), ("action", "resume"));
        Assert.Equal(AlertState.Active, Assert.Single(await AlertsOfAsync(Visitor)).State);

        using var changed = await PostAsync(client, $"{FormPath}?alert={identifier}", FormPath, [.. AlertFields("15", ("repeat", "true")), ("alert", identifier)]);
        Assert.Equal("/account/alerts/?saved=true", Location(changed));
        var alert = Assert.Single(await AlertsOfAsync(Visitor));
        Assert.Equal(15m, alert.ThresholdValue);
        Assert.True(alert.IsRepeating);

        using var deleted = await PostAsync(client, "/account/alerts/", "/account/alerts/", ("alert", identifier), ("action", "delete"));
        Assert.Empty(await AlertsOfAsync(Visitor));
    }

    [Fact]
    public async Task ThePriceDecidesTheDirectionAndEveryKindIsOneTapAway()
    {
        using var client = await SignInAsync(Visitor);
        var empty = await client.GetStringAsync(new Uri("/account/alerts/", UriKind.Relative));
        Assert.Contains($"href=\"{FormPath}?item=", empty, StringComparison.Ordinal);

        var form = await ReadFormAsync(client, $"{FormPath}?item={ItemPath}");
        Assert.NotEmpty(form.QuerySelectorAll("[data-alert-graph] [data-level]"));
        Assert.Equal(6, form.QuerySelectorAll("a[data-price]").Length);
        Assert.Empty(form.QuerySelectorAll(".alert-form details, .alert-form select"));
        var move = await ReadFormAsync(client, form.QuerySelectorAll(".choice-control a")[1].GetAttribute("href")!);
        Assert.Equal(8, move.QuerySelectorAll("input[type='radio']").Length);
        Assert.Equal(2, move.QuerySelectorAll("input[type='radio'][checked]").Length);

        using var above = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, ("item", ItemPath), ("when", "price"), ("value", "999"));
        Assert.Equal(AlertConditionType.PriceAbove, Assert.Single(await AlertsOfAsync(Visitor)).ConditionType);
    }

    [Fact]
    public async Task APriceThatIsAlreadyThereIsExplained()
    {
        using var client = CreateClient(factory);

        using var answer = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("99", ("email", Visitor)));

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Contains("already there", await answer.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.Empty(Messages());
    }

    [Fact]
    public async Task TheLimitHoldsForRequestsAtTheSameTime()
    {
        await using var limited = CreateFactory(maximumAlerts: 1);
        using var client = await SignInAsync(Visitor, limited);

        var answers = await Task.WhenAll(DifferentPrices.Select(value => PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields(value))));

        Assert.Single(answers, answer => answer.StatusCode == HttpStatusCode.SeeOther);
        Assert.Single(await AlertsOfAsync(Visitor));
    }

    [Fact]
    public async Task SigningOutEverywhereEndsTheSessionAndDownloadingGivesTheData()
    {
        using var client = await SignInAsync(Visitor);
        using var created = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("20"));

        using var download = await PostAsync(client, "/account/settings/", "/account/settings/", ("action", "download"));
        var data = await download.Content.ReadAsStringAsync();
        Assert.Equal("application/json", download.Content.Headers.ContentType!.MediaType);
        Assert.Contains(Visitor, data, StringComparison.Ordinal);
        Assert.Contains("Falls to $20.00", data, StringComparison.Ordinal);

        using var left = await PostAsync(client, "/account/settings/", "/account/settings/", ("action", "sign-out-everywhere"));
        Assert.Equal("/", Location(left));
        using var after = await client.GetAsync(new Uri("/account/settings/", UriKind.Relative));
        Assert.Equal(HttpStatusCode.SeeOther, after.StatusCode);
    }

    [Fact]
    public async Task DeletingTheAccountRemovesItAndEndsTheSession()
    {
        using var client = await SignInAsync(Visitor);
        using var created = await PostAsync(client, $"{FormPath}?item={ItemPath}", FormPath, AlertFields("20"));

        using var deleted = await PostAsync(client, "/account/delete/", "/account/delete/");

        Assert.Equal("/", Location(deleted));
        Assert.Equal(0, await CountAsync<ApplicationUser>(user => user.Email == Visitor));
        Assert.Equal(0, await CountAsync<MagicLinkToken>(token => token.Email == Visitor));
        using var after = await client.GetAsync(new Uri("/account/", UriKind.Relative));
        Assert.StartsWith("/account/sign-in/", Location(after), StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheWatchlistIsTheSameOnTwoDevicesAndRemovingWorksBothWays()
    {
        const string Version = "/cs2/items/ak-47-redline/stattrak-field-tested/";
        const string Case = "/cs2/cases/kilowatt-case/";
        const string WithoutPage = "/cs2/items/no-such-item/";
        var before = await CountWatchlistRowsAsync();
        using var phone = await SignInAsync(Visitor);
        using var computer = await SignInAsync(Visitor);

        // The default version under its own address is the same entry as the item.
        Assert.Equal([ItemPath, Case, WithoutPage], await SaveWatchlistAsync(phone, [ItemPath, "/cs2/items/ak-47-redline/field-tested/", Case, WithoutPage]));
        Assert.Equal([ItemPath, Case, Version], await SaveWatchlistAsync(computer, [Version]));

        // Removed on the computer: gone from the account, and from the phone the next time it asks.
        Assert.Equal([Case, Version], await SaveWatchlistAsync(computer, [Case, Version], ItemPath, Case, Version));
        Assert.Equal([Case, Version, WithoutPage], await SaveWatchlistAsync(phone, [ItemPath, Case, WithoutPage], ItemPath, Case, WithoutPage));

        using var other = await SignInAsync("other@example.test");
        Assert.Empty(await SaveWatchlistAsync(other, []));

        using var download = await PostAsync(phone, "/account/settings/", "/account/settings/", ("action", "download"));
        Assert.Contains(Case, await download.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        using var deleted = await PostAsync(phone, "/account/delete/", "/account/delete/");
        Assert.Equal((before.Watchlists + 1, before.Entries), await CountWatchlistRowsAsync());
    }

    [Fact]
    public async Task TwoBrowsersThatSaveAtTheSameTimeShareOneWatchlist()
    {
        var before = await CountWatchlistRowsAsync();
        using var client = await SignInAsync(Visitor);

        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => SaveWatchlistAsync(client, [ItemPath])));

        Assert.Equal((before.Watchlists + 1, before.Entries + 1), await CountWatchlistRowsAsync());
    }

    [Fact]
    public async Task TheWatchlistPageOffersTheAccountOnlyWhenThereAreAccounts()
    {
        var page = new Uri("/account/watchlist/", UriKind.Relative);
        await using var switchedOff = CreateFactory(accounts: false);
        using var withoutAccounts = CreateClient(switchedOff);
        using var signedOut = CreateClient(factory);
        using var signedIn = await SignInAsync(Visitor);

        Assert.DoesNotContain("/account/sign-in/", await withoutAccounts.GetStringAsync(page), StringComparison.Ordinal);
        Assert.Contains("/account/sign-in/?return=%2Faccount%2Fwatchlist%2F", await signedOut.GetStringAsync(page), StringComparison.Ordinal);
        Assert.Contains("data-watchlist-account", await signedIn.GetStringAsync(page), StringComparison.Ordinal);
        using var refused = await PostWatchlistAsync(signedOut, [ItemPath], []);
        Assert.Equal(HttpStatusCode.NotFound, refused.StatusCode);
    }

    private static async Task<string[]> SaveWatchlistAsync(HttpClient client, string[] paths, params string[] known)
    {
        using var answer = await PostWatchlistAsync(client, paths, known);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        using var list = JsonDocument.Parse(await answer.Content.ReadAsStringAsync());
        return list.RootElement.GetProperty("entries").EnumerateArray().Select(entry => entry.GetProperty("path").GetString()!).ToArray();
    }

    private static Task<HttpResponseMessage> PostWatchlistAsync(HttpClient client, string[] paths, string[] known) =>
        client.PostAsJsonAsync(
            new Uri("/account/watchlist/?handler=Account", UriKind.Relative),
            new { version = 1, entries = paths.Select(path => new { path, addedAt = "2026-12-20T10:00:00.000Z" }), known });

    private static (string Name, string Value)[] AlertFields(string value, params (string Name, string Value)[] more) =>
        [("item", ItemPath), ("when", "price-falls-to"), ("value", value), ("basis", "typical"), .. more];

    private static HttpClient CreateClient(HostingWebApplicationFactory host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

    private static string? Location(HttpResponseMessage answer) => answer.Headers.Location?.ToString();

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string formPage, string action, params (string Name, string Value)[] fields)
    {
        var form = await ReadFormAsync(client, formPage);
        var token = form.QuerySelector("input[name='__RequestVerificationToken']")!.GetAttribute("value")!;
        return await client.PostAsync(
            new Uri(action, UriKind.Relative),
            new FormUrlEncodedContent([new("__RequestVerificationToken", token), .. fields.Select(field => new KeyValuePair<string, string>(field.Name, field.Value))]));
    }

    /// <summary>Presses the button of the page of a sign-in link.</summary>
    private static async Task<HttpResponseMessage> PostHiddenAsync(HttpClient client, string link)
    {
        var form = await ReadFormAsync(client, link);
        var fields = form.QuerySelectorAll("form.account-form input[type='hidden']")
            .Select(input => new KeyValuePair<string, string>(input.GetAttribute("name")!, input.GetAttribute("value")!));
        return await client.PostAsync(new Uri("/account/sign-in/confirm/", UriKind.Relative), new FormUrlEncodedContent(fields.ToList()));
    }

    private static async Task<IDocument> ReadFormAsync(HttpClient client, string page)
    {
        var html = await client.GetStringAsync(new Uri(page, UriKind.Relative));
        return await BrowsingContext.New(Configuration.Default).OpenAsync(request => request.Content(html));
    }

    [GeneratedRegex(@"https://virtualeconomyindex\.com(/account/sign-in/confirm/\S+)")]
    private static partial Regex LinkPattern();

    private HostingWebApplicationFactory CreateFactory(bool accounts = true, int maximumAlerts = 50) =>
        new(fixture.ConnectionString, new Dictionary<string, string?>
        {
            ["Features:Accounts"] = accounts ? "true" : "false",
            ["Features:Alerts"] = accounts ? "true" : "false",
            ["Notifications:Channels:Email:Enabled"] = "true",
            ["Plans:Free:MaximumAlerts"] = maximumAlerts.ToString(CultureInfo.InvariantCulture),
        });

    private async Task<HttpClient> SignInAsync(string address, HostingWebApplicationFactory? host = null)
    {
        var client = CreateClient(host ?? factory);
        using var sent = await PostAsync(client, "/account/sign-in/", "/account/sign-in/", ("email", address));
        using var confirmed = await PostHiddenAsync(client, ReadLink(host));
        Assert.Equal(HttpStatusCode.SeeOther, confirmed.StatusCode);
        return client;
    }

    private IReadOnlyList<VirtualEconomyIndex.Notifications.Delivery.NotificationMessage> Messages(HostingWebApplicationFactory? host = null) =>
        (host ?? factory).Services.GetRequiredService<LogEmailTransport>().Messages;

    /// <summary>The link of the newest email. It leaves right after the response, so it can take a moment.</summary>
    private string ReadLink(HostingWebApplicationFactory? host = null)
    {
        Assert.True(SpinWait.SpinUntil(() => Messages(host).Count > readMessages, TimeSpan.FromSeconds(10)), "No email was sent.");
        readMessages = Messages(host).Count;
        return LinkPattern().Match(Messages(host)[^1].TextBody).Groups[1].Value;
    }

    private async Task<int> CountAsync<TEntity>(System.Linq.Expressions.Expression<Func<TEntity, bool>> condition)
        where TEntity : class
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>().Set<TEntity>().CountAsync(condition);
    }

    /// <summary>The sample data has a watchlist of its own.</summary>
    private async Task<(int Watchlists, int Entries)> CountWatchlistRowsAsync() =>
        (await CountAsync<Watchlist>(_ => true), await CountAsync<WatchlistItem>(_ => true));

    private async Task<List<Alert>> AlertsOfAsync(string address)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var user = await context.Set<ApplicationUser>().Where(candidate => candidate.Email == address).Select(candidate => candidate.Id).SingleAsync();
        return await context.Set<Alert>().AsNoTracking().Include(alert => alert.NotificationChannels).Where(alert => alert.UserIdentifier == user).ToListAsync();
    }
}
