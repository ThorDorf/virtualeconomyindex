using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.AccountServices;
using VirtualEconomyIndex.Data.AccountServices.AccountDeletion;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Notifications.Delivery;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;
using VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;
using VirtualEconomyIndex.Worker.Scheduling;
using EvaluationJob = VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob.AlertEvaluationJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.Alerts;

/// <summary>From a price in the database to an email handed to the provider: one email per crossing, and none lost or sent twice.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AlertsToEmailIntegrationTests : IAsyncLifetime
{
    private const long UserIdentifier = 1;

    private readonly DatabaseFixture fixture;
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(DatabaseFixture.SampleNowUtc));
    private readonly RecordingSender sender = new();
    private ServiceProvider provider = null!;
    private int variantIdentifier;

    public AlertsToEmailIntegrationTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await fixture.ResetAsync();
        provider = CreateProvider(new Dictionary<string, string?>());
        await using var scope = provider.CreateAsyncScope();
        var context = Context(scope);
        await context.Set<AlertEvent>().ExecuteDeleteAsync();
        await context.Set<Alert>().ExecuteDeleteAsync();
        await context.Set<NotificationOutboxMessage>().ExecuteDeleteAsync();
        await context.Set<NotificationChannel>().Where(channel => channel.UserIdentifier == UserIdentifier && channel.ChannelType != NotificationChannelType.Email).ExecuteDeleteAsync();
        variantIdentifier = await context.Set<ItemVariant>().Where(variant => variant.MarketHashName == "AK-47 | Redline (Field-Tested)").Select(variant => variant.Identifier).SingleAsync();
    }

    public async Task DisposeAsync()
    {
        await provider.DisposeAsync();
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task AReachedPriceSendsOneEmailHoweverOftenTheJobsRun()
    {
        var alert = await AddAlertAsync(AlertConditionType.PriceBelow, 25m);
        await SetPriceAsync(30m);
        await RunAsync();
        Assert.Empty(sender.Messages);

        await SetPriceAsync(24m);
        await RunAsync();
        await RunAsync();
        await SetPriceAsync(30m);
        await RunAsync();
        await SetPriceAsync(24m);
        await RunAsync();

        var message = Assert.Single(sender.Messages);
        Assert.Equal("free@example.test", message.RecipientAddress);
        Assert.Contains("AK-47 | Redline (Field-Tested)", message.Subject, StringComparison.Ordinal);
        Assert.Contains("$25.00", message.Subject, StringComparison.Ordinal);
        Assert.Contains("$24.00", message.TextBody, StringComparison.Ordinal);
        var stored = await ReadAsync(alert);
        Assert.Equal(AlertState.Triggered, stored.State);
        Assert.Equal(1, stored.TriggerCount);
    }

    [Fact]
    public async Task ARepeatingAlertWaitsForItsCooldownAndForThePriceToMoveBack()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m, alert => alert.IsRepeating = true);
        await SetPriceAsync(24m);
        await RunAsync();
        Assert.Single(sender.Messages);

        clock.Advance(TimeSpan.FromDays(2));
        await RunAsync();
        await SetPriceAsync(25.4m);
        await RunAsync();
        await SetPriceAsync(24m);
        await RunAsync();
        Assert.Single(sender.Messages);

        await SetPriceAsync(26m);
        await RunAsync();
        await SetPriceAsync(24m);
        await RunAsync();
        Assert.Equal(2, sender.Messages.Count);
    }

    [Fact]
    public async Task AFallInPercentUsesItsOwnWindow()
    {
        await AddAlertAsync(AlertConditionType.ChangePercentBelow, 10m, alert => alert.WindowKey = AlertWindowKeys.Days7);
        await SetPriceAsync(24m, change24Hours: -20m, change7Days: -5m);
        await RunAsync();
        Assert.Empty(sender.Messages);

        await SetPriceAsync(24m, change24Hours: 0m, change7Days: -10.4m);
        await RunAsync();
        Assert.Single(sender.Messages);
    }

    [Fact]
    public async Task AnItemWithoutACurrentPriceNeverFires()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m);
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m, alert => alert.PriceBasis = AlertPriceBasis.LowestAsk);
        await SetPriceAsync(null);
        await ChangeAsync(context => context.Set<MarketplaceListingSummary>()
            .Where(summary => summary.VariantIdentifier == variantIdentifier)
            .ExecuteUpdateAsync(update => update.SetProperty(summary => summary.LowestPrice, 1m).SetProperty(summary => summary.LastSeenAtUtc, DatabaseFixture.SampleNowUtc.AddHours(-7))));

        await RunAsync();

        Assert.Empty(sender.Messages);
    }

    [Fact]
    public async Task ALowestListingOfAHiddenMarketplaceNeverFires()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m, alert => alert.PriceBasis = AlertPriceBasis.LowestAsk);
        await ChangeAsync(async context =>
        {
            await context.Set<MarketplaceListingSummary>().Where(summary => summary.VariantIdentifier == variantIdentifier)
                .ExecuteUpdateAsync(update => update.SetProperty(summary => summary.LowestPrice, 1m).SetProperty(summary => summary.LastSeenAtUtc, DatabaseFixture.SampleNowUtc));
            await context.Set<ReferencePrice>().Where(price => price.VariantIdentifier == variantIdentifier).ExecuteUpdateAsync(update => update.SetProperty(price => price.LowestPrice, 1m));
            await context.Set<Marketplace>().ExecuteUpdateAsync(update => update.SetProperty(marketplace => marketplace.IsDisplayed, false));
        });
        await RunAsync();
        Assert.Empty(sender.Messages);

        await ChangeAsync(context => context.Set<Marketplace>().ExecuteUpdateAsync(update => update.SetProperty(marketplace => marketplace.IsDisplayed, true)));
        await RunAsync();
        Assert.Single(sender.Messages);
    }

    [Fact]
    public async Task AListingFarOutOfLineNeverFires()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 20m, alert => alert.PriceBasis = AlertPriceBasis.LowestAsk);
        await ChangeAsync(async context =>
        {
            await context.Set<ReferencePrice>().Where(price => price.VariantIdentifier == variantIdentifier).ExecuteUpdateAsync(update => update.SetProperty(price => price.LowestPrice, 25m));
            await context.Set<MarketplaceListingSummary>().Where(summary => summary.VariantIdentifier == variantIdentifier)
                .ExecuteUpdateAsync(update => update.SetProperty(summary => summary.LowestPrice, 4m).SetProperty(summary => summary.LastSeenAtUtc, DatabaseFixture.SampleNowUtc));
        });

        await RunAsync();

        Assert.Empty(sender.Messages);
    }

    [Fact]
    public async Task NothingIsEvaluatedWhileAlertsAreSwitchedOff()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m);
        await SetPriceAsync(24m);
        await using var switchedOff = CreateProvider(new Dictionary<string, string?> { ["Features:Alerts"] = "false" });

        await RunAsync(switchedOff);

        Assert.Equal(0, await CountMessagesAsync());
    }

    [Fact]
    public async Task MessagesWaitWhileTheEmailChannelIsSwitchedOff()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m);
        await SetPriceAsync(24m);
        await using (var switchedOff = CreateProvider(new Dictionary<string, string?> { ["Notifications:Channels:Email:Enabled"] = "false" }))
        {
            await RunAsync(switchedOff);
        }

        Assert.Empty(sender.Messages);
        clock.Advance(TimeSpan.FromHours(1));
        await RunAsync();
        Assert.Single(sender.Messages);
    }

    [Fact]
    public async Task TwoCallersAtOnceSendEveryMessageOnce()
    {
        await using var unlimited = CreateProvider(new Dictionary<string, string?> { ["Notifications:Dispatch:MaximumAlertsPerUserPerDay"] = "100" });
        for (var number = 0; number < 40; number++)
        {
            await AddMessageAsync($"two-callers:{number}");
        }

        await Task.WhenAll(DispatchAsync(unlimited), DispatchAsync(unlimited), DispatchAsync(unlimited));

        Assert.Equal(40, sender.Messages.Count);
        Assert.Equal(40, sender.Messages.Select(message => message.DeduplicationKey).Distinct().Count());
    }

    [Fact]
    public async Task AFailedMessageIsTriedAgainLaterAndGivenUpAfterFiveAttempts()
    {
        sender.Status = NotificationSendStatus.TransientFailure;
        await AddMessageAsync("retry");
        await DispatchAsync();
        await DispatchAsync();
        Assert.Single(sender.Messages);

        for (var attempt = 0; attempt < 6; attempt++)
        {
            clock.Advance(TimeSpan.FromHours(3));
            await DispatchAsync();
        }

        Assert.Equal(5, sender.Messages.Count);
        Assert.Equal(NotificationOutboxStatus.Failed, (await ReadMessageAsync("retry")).Status);
    }

    [Fact]
    public async Task AUsedUpQuotaCostsNoAttempt()
    {
        sender.Status = NotificationSendStatus.ProviderUnavailable;
        await AddMessageAsync("quota");
        await DispatchAsync();
        var waiting = await ReadMessageAsync("quota");
        Assert.Equal(NotificationOutboxStatus.Pending, waiting.Status);
        Assert.Equal(0, waiting.AttemptCount);

        sender.Status = NotificationSendStatus.Sent;
        clock.Advance(TimeSpan.FromHours(1));
        await DispatchAsync();
        Assert.Equal(NotificationOutboxStatus.Sent, (await ReadMessageAsync("quota")).Status);
    }

    [Fact]
    public async Task ASignInLinkSurvivesAShortRefusalOfTheProvider()
    {
        sender.Status = NotificationSendStatus.ProviderUnavailable;
        await AddMessageAsync("link", NotificationTemplateNames.MagicLink, new MagicLinkPayload("/x", 15, clock.GetUtcNow().UtcDateTime.AddMinutes(15)));
        await DispatchAsync();

        sender.Status = NotificationSendStatus.Sent;
        clock.Advance(TimeSpan.FromMinutes(5));
        await DispatchAsync();

        Assert.Equal(NotificationOutboxStatus.Sent, (await ReadMessageAsync("link")).Status);
    }

    [Fact]
    public async Task AMessageLostInARecycleIsSentAgain()
    {
        await AddMessageAsync("lost");
        await ChangeAsync(context => context.Set<NotificationOutboxMessage>().ExecuteUpdateAsync(update => update.SetProperty(message => message.Status, NotificationOutboxStatus.Sending)));
        await DispatchAsync();
        Assert.Empty(sender.Messages);

        clock.Advance(TimeSpan.FromMinutes(11));
        await DispatchAsync();
        Assert.Single(sender.Messages);
    }

    [Fact]
    public async Task ASignInLinkGoesFirstAndItsTokenIsErased()
    {
        await AddMessageAsync("later");
        await AddMessageAsync("link", NotificationTemplateNames.MagicLink, new MagicLinkPayload("/account/sign-in/confirm/?token=secret", 15, clock.GetUtcNow().UtcDateTime.AddMinutes(15)));

        await DispatchAsync();

        Assert.Equal("link", sender.Messages[0].DeduplicationKey);
        Assert.DoesNotContain("secret", (await ReadMessageAsync("link")).PayloadJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnExpiredSignInLinkIsNotSent()
    {
        await AddMessageAsync("old-link", NotificationTemplateNames.MagicLink, new MagicLinkPayload("/x", 15, clock.GetUtcNow().UtcDateTime.AddMinutes(15)));
        clock.Advance(TimeSpan.FromMinutes(16));

        await DispatchAsync();

        Assert.Empty(sender.Messages);
        Assert.Equal(NotificationOutboxStatus.Cancelled, (await ReadMessageAsync("old-link")).Status);
    }

    [Fact]
    public async Task AlertsAboveTheDailyLimitGoOutTheNextDay()
    {
        await using var limited = CreateProvider(new Dictionary<string, string?> { ["Notifications:Dispatch:MaximumAlertsPerDay"] = "2" });
        for (var number = 0; number < 3; number++)
        {
            await AddMessageAsync($"limit:{number}");
        }

        await DispatchAsync(limited);
        Assert.Equal(2, sender.Messages.Count);

        clock.Advance(TimeSpan.FromHours(13));
        await DispatchAsync(limited);
        Assert.Equal(3, sender.Messages.Count);
    }

    [Fact]
    public async Task AnAddressThatRefusesThreeTimesIsStoppedAndItsAlertsSaySo()
    {
        sender.Status = NotificationSendStatus.PermanentFailure;
        for (var number = 0; number < 3; number++)
        {
            await AddMessageAsync($"refused:{number}");
        }

        await DispatchAsync();
        var alert = await AddAlertAsync(AlertConditionType.PriceBelow, 25m);
        await SetPriceAsync(24m);
        await RunAsync();

        Assert.Equal(3, sender.Messages.Count);
        Assert.Equal(AlertState.ChannelFailed, (await ReadAsync(alert)).State);
    }

    [Fact]
    public async Task DeletingAnAccountLeavesNoTraceOfTheAddressButTheLastEmail()
    {
        await AddAlertAsync(AlertConditionType.PriceBelow, 25m);
        await AddMessageAsync("before-deletion");
        await using var scope = provider.CreateAsyncScope();

        Assert.True(await scope.ServiceProvider.GetRequiredService<IAccountDeletionService>().DeleteAsync(UserIdentifier, AccountDeletionReason.UserRequest, CancellationToken.None));
        Assert.False(await scope.ServiceProvider.GetRequiredService<IAccountDeletionService>().DeleteAsync(UserIdentifier, AccountDeletionReason.UserRequest, CancellationToken.None));

        var context = Context(scope);
        Assert.False(await context.Set<ApplicationUser>().AnyAsync(user => user.Id == UserIdentifier));
        Assert.False(await context.Set<Alert>().AnyAsync());
        Assert.False(await context.Set<NotificationChannel>().AnyAsync(channel => channel.UserIdentifier == UserIdentifier));
        Assert.Equal(NotificationTemplateNames.AccountDeleted, (await context.Set<NotificationOutboxMessage>().AsNoTracking().SingleAsync()).TemplateName);
    }

    private static VirtualEconomyIndexDbContext Context(AsyncServiceScope scope) => scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();

    private ServiceProvider CreateProvider(Dictionary<string, string?> settings)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Configuration");
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(folder, "Worker.AlertEvaluationJob.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Worker.NotificationDispatchJob.json"), optional: false)
            .AddJsonFile(Path.Combine(folder, "Notifications.Delivery.json"), optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Features:Alerts"] = "true", ["Notifications:Channels:Email:Enabled"] = "true" })
            .AddInMemoryCollection(settings)
            .Build();
        return fixture.CreateServiceProvider(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IConfiguration>(configuration));
            services.Replace(ServiceDescriptor.Singleton<TimeProvider>(clock));
            services.AddAccountServices();
            services.AddNotifications(configuration);
            services.AddSingleton<INotificationSender>(sender);
            services.AddSingleton<IPriceTextFormatter, DollarFormatter>();
            services.AddAlertEvaluationJob(configuration);
            services.AddNotificationDispatchJob(configuration);
        });
    }

    private async Task<long> AddAlertAsync(AlertConditionType conditionType, decimal threshold, Action<Alert>? change = null)
    {
        await using var scope = provider.CreateAsyncScope();
        var context = Context(scope);
        var channel = await context.Set<NotificationChannel>().SingleAsync(candidate => candidate.UserIdentifier == UserIdentifier);
        var alert = new Alert
        {
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
            UserIdentifier = UserIdentifier,
            VariantIdentifier = variantIdentifier,
            ConditionType = conditionType,
            ThresholdValue = threshold,
            CooldownMinutes = 1440,
            IsEnabled = true,
            IsArmed = true,
            State = AlertState.Active,
            NotificationChannels = [new AlertNotificationChannel { NotificationChannelIdentifier = channel.Identifier }],
        };
        change?.Invoke(alert);
        context.Set<Alert>().Add(alert);
        await context.SaveChangesAsync();
        return alert.Identifier;
    }

    private async Task AddMessageAsync(string deduplicationKey, string templateName = NotificationTemplateNames.AlertTriggered, object? payload = null)
    {
        await using var scope = provider.CreateAsyncScope();
        var now = clock.GetUtcNow().UtcDateTime;
        scope.ServiceProvider.GetRequiredService<INotificationOutboxWriter>().Add(new NotificationOutboxRequest(
            UserIdentifier,
            NotificationChannelType.Email,
            "free@example.test",
            templateName,
            payload ?? new AlertTriggeredPayload("Item", "/cs2/items/item/", AlertConditionType.PriceBelow, AlertPriceBasis.ReferencePrice, "$1.00", null, "$0.90", now, null, null, null, null, now, false),
            deduplicationKey));
        await Context(scope).SaveChangesAsync();
    }

    private Task SetPriceAsync(decimal? price, decimal? change24Hours = null, decimal? change7Days = null) =>
        ChangeAsync(context => context.Set<ReferencePrice>()
            .Where(stored => stored.VariantIdentifier == variantIdentifier)
            .ExecuteUpdateAsync(update => update
                .SetProperty(stored => stored.Price, price)
                .SetProperty(stored => stored.ChangePercent24Hours, change24Hours)
                .SetProperty(stored => stored.ChangePercent7Days, change7Days)));

    private async Task ChangeAsync(Func<VirtualEconomyIndexDbContext, Task> change)
    {
        await using var scope = provider.CreateAsyncScope();
        await change(Context(scope));
    }

    private async Task RunAsync(ServiceProvider? services = null)
    {
        await using (var scope = (services ?? provider).CreateAsyncScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<EvaluationJob>().RunStepAsync(StepContext(), CancellationToken.None);
            Assert.True(result.IsComplete, result.Summary);
            Assert.Equal(0, result.FailedCount);
        }

        await DispatchAsync(services);
        clock.Advance(TimeSpan.FromMinutes(5));
    }

    private async Task DispatchAsync(ServiceProvider? services = null)
    {
        await using var scope = (services ?? provider).CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<INotificationDispatcher>().DispatchDueAsync(clock.GetUtcNow().UtcDateTime.AddSeconds(45), CancellationToken.None);
    }

    private JobStepContext StepContext()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return new JobStepContext(1, now, now.AddSeconds(45), now, null, null);
    }

    private async Task<Alert> ReadAsync(long identifier)
    {
        await using var scope = provider.CreateAsyncScope();
        return await Context(scope).Set<Alert>().AsNoTracking().SingleAsync(alert => alert.Identifier == identifier);
    }

    private async Task<NotificationOutboxMessage> ReadMessageAsync(string deduplicationKey)
    {
        await using var scope = provider.CreateAsyncScope();
        return await Context(scope).Set<NotificationOutboxMessage>().AsNoTracking().SingleAsync(message => message.DeduplicationKey == deduplicationKey);
    }

    private async Task<int> CountMessagesAsync()
    {
        await using var scope = provider.CreateAsyncScope();
        return await Context(scope).Set<NotificationOutboxMessage>().CountAsync();
    }

    private sealed class DollarFormatter : IPriceTextFormatter
    {
        public string FormatPrice(decimal amount, string currencyCode) => "$" + amount.ToString("0.00", CultureInfo.InvariantCulture);

        public string FormatChangePercent(decimal changePercent) => changePercent.ToString("0.0", CultureInfo.InvariantCulture) + "%";
    }

    private sealed class RecordingSender : INotificationSender
    {
        private readonly Lock gate = new();
        private readonly List<NotificationMessage> messages = [];

        public NotificationChannelType ChannelType => NotificationChannelType.Email;

        public NotificationSendStatus Status { get; set; } = NotificationSendStatus.Sent;

        public IReadOnlyList<NotificationMessage> Messages
        {
            get
            {
                lock (gate)
                {
                    return [.. messages];
                }
            }
        }

        public Task<NotificationSendResult> SendAsync(NotificationMessage message, CancellationToken cancellationToken)
        {
            lock (gate)
            {
                messages.Add(message);
            }

            return Task.FromResult(new NotificationSendResult(Status, Status == NotificationSendStatus.Sent ? null : "refused"));
        }
    }
}
