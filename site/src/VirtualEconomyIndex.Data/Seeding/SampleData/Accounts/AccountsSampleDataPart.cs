using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Inserts the two sample users and everything that belongs to them (data model section 5): channels, watchlist, alerts,
/// portfolio with its shared value card, imports, newsletter rows, an API key, export counter and affiliate clicks.
/// Passwords and sign-in do not exist (TECH-11). All rows are written in one transaction.
/// </summary>
internal sealed class AccountsSampleDataPart : ISampleDataPart
{
    public const int PartOrder = 400;

    public const string FreeUserEmail = "free@example.test";

    public const string PlusUserEmail = "plus@example.test";

    public const long FreeUserIdentifier = 1;

    public const long PlusUserIdentifier = 2;

    public const string ShareToken = "SampleShareToken000001";

    public const string ResultToken = "SampleResultToken00001";

    public const string ShareCardSnapshotJson =
        """{"totalValue":123.45,"itemCount":5,"mostValuableItemName":"AK-47 | Redline","mostValuableItemValue":31.65,"change30DaysPercent":-4.09,"snapshotDate":"2027-01-01","steamName":null}""";

    public const int PortfolioHoldingCount = 5;

    public const int PortfolioValuationDayCount = 30;

    public const int AffiliateClickCount = 5;

    public const int ExportCountOfPlusUser = 3;

    public const string SampleSteamIdentifier = "76561198000000001";

    public const string ConsentTextVersion = "2026-12";

    public const string ApiTierName = "Free";

    private const decimal PortfolioTotalValue = 123.45m;

    private const decimal PortfolioStartValue = 128.70m;

    private const decimal PortfolioTotalCost = 110.00m;

    private const string DisplayCurrencyCode = "USD";

    private const decimal PricedItemValue = 31.65m;

    private const decimal CaseValue = 0.90m;

    private const string RedlineName = "AK-47 | Redline (Field-Tested)";

    private const string KilowattCaseName = "Kilowatt Case";

    private const string UnmatchedName = "Sticker | Sample Unmatched (Holo)";

    private static readonly string[] HoldingNames =
    [
        RedlineName,
        KilowattCaseName,
        "Operation Phoenix Weapon Case",
        "Recoil Case",
        "Special Agent Ava | FBI",
    ];

    private static readonly decimal[] HoldingQuantities = [1m, 30m, 20m, 50m, 5m];

    private static readonly decimal[] HoldingPurchasePrices = [30.00m, 0.80m, 1.60m, 0.50m, 1.00m];

    public int Order => PartOrder;

    public async Task SeedAsync(SampleDataContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var database = context.Context;
        var now = context.NowUtc;
        var today = DateOnly.FromDateTime(now);

        var game = await database.Set<Game>().AsNoTracking().SingleAsync(candidate => candidate.Slug == SampleCatalogue.GameSlug, cancellationToken);
        var itemIdentifier = await database.Set<Item>().AsNoTracking().Where(candidate => candidate.Slug == PricesSamplePins.PinnedItemSlug)
            .Select(candidate => candidate.Identifier).SingleAsync(cancellationToken);
        var indexIdentifier = await database.Set<MarketIndex>().AsNoTracking().OrderBy(candidate => candidate.Identifier)
            .Select(candidate => candidate.Identifier).FirstAsync(cancellationToken);
        var marketplaces = await database.Set<Marketplace>().AsNoTracking().OrderBy(marketplace => marketplace.Identifier).ToListAsync(cancellationToken);
        var variants = await database.Set<ItemVariant>().AsNoTracking()
            .Where(variant => variant.MarketHashName == RedlineName
                || HoldingNames.Contains(variant.MarketHashName))
            .ToDictionaryAsync(variant => variant.MarketHashName!, variant => variant.Identifier, StringComparer.Ordinal, cancellationToken);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        AddUsers(database, now);
        await database.SaveChangesAsync(cancellationToken);

        AddChannelsAndWatchlist(database, now, itemIdentifier, indexIdentifier, variants[RedlineName]);
        await database.SaveChangesAsync(cancellationToken);

        AddAlerts(database, now, variants[RedlineName]);
        await database.SaveChangesAsync(cancellationToken);

        AddAlertEvent(database, now);
        await database.SaveChangesAsync(cancellationToken);

        AddPortfolio(database, now, today, variants);
        AddInventoryImport(database, now, game, variants);
        AddNewsletterSubscriptions(database, now);
        AddApiAndUsage(database, now, today, marketplaces, variants[RedlineName]);
        await database.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static void AddUsers(VirtualEconomyIndexDbContext database, DateTime now)
    {
        database.Set<ApplicationUser>().AddRange(
            CreateUser(FreeUserIdentifier, FreeUserEmail, "Free Sample", now.AddDays(-60), null, null, null),
            CreateUser(PlusUserIdentifier, PlusUserEmail, "Plus Sample", now.AddDays(-45), "Europe/Copenhagen", new TimeOnly(22, 0), new TimeOnly(7, 0)));
        database.Set<Entitlement>().Add(new Entitlement
        {
            UserIdentifier = PlusUserIdentifier,
            PlanName = PlanName.Plus,
            SourceName = EntitlementSourceName.Manual,
            UpdatedAtUtc = now.AddDays(-45),
        });
    }

    private static ApplicationUser CreateUser(
        long identifier,
        string email,
        string displayName,
        DateTime createdAtUtc,
        string? timeZoneName,
        TimeOnly? quietHoursStart,
        TimeOnly? quietHoursEnd) =>
        new()
        {
            Id = identifier,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Hash("security-stamp:" + email)[..32],
            ConcurrencyStamp = Hash("concurrency-stamp:" + email)[..32],
            LockoutEnabled = true,
            DisplayName = displayName,
            PreferredCurrencyCode = DisplayCurrencyCode,
            CreatedAtUtc = createdAtUtc,
            LastSignedInAtUtc = createdAtUtc.AddDays(30),
            TimeZoneName = timeZoneName,
            QuietHoursStartLocal = quietHoursStart,
            QuietHoursEndLocal = quietHoursEnd,
        };

    private static void AddChannelsAndWatchlist(
        VirtualEconomyIndexDbContext database,
        DateTime now,
        int itemIdentifier,
        int indexIdentifier,
        int variantIdentifier)
    {
        database.Set<NotificationChannel>().AddRange(
            CreateChannel(1, FreeUserIdentifier, NotificationChannelType.Email, FreeUserEmail, now),
            CreateChannel(2, PlusUserIdentifier, NotificationChannelType.Email, PlusUserEmail, now),
            CreateChannel(3, PlusUserIdentifier, NotificationChannelType.Telegram, "100200300", now));

        database.Set<Watchlist>().Add(new Watchlist
        {
            Identifier = 1,
            CreatedAtUtc = now.AddDays(-50),
            UserIdentifier = FreeUserIdentifier,
            Name = "My watchlist",
            IsDefault = true,
            Items =
            [
                new WatchlistItem { Identifier = 1, CreatedAtUtc = now.AddDays(-50), ItemIdentifier = itemIdentifier, AddedAtUtc = now.AddDays(-50) },
                new WatchlistItem { Identifier = 2, CreatedAtUtc = now.AddDays(-49), VariantIdentifier = variantIdentifier, AddedAtUtc = now.AddDays(-49), ValueWhenAdded = 30.00m },
                new WatchlistItem { Identifier = 3, CreatedAtUtc = now.AddDays(-48), IndexIdentifier = (short)indexIdentifier, AddedAtUtc = now.AddDays(-48), ValueWhenAdded = 1000.00m },
            ],
        });
    }

    private static NotificationChannel CreateChannel(long identifier, long userIdentifier, NotificationChannelType type, string address, DateTime now) =>
        new()
        {
            Identifier = identifier,
            CreatedAtUtc = now.AddDays(-45),
            UserIdentifier = userIdentifier,
            ChannelType = type,
            Address = address,
            IsVerified = true,
            IsEnabled = true,
            VerifiedAtUtc = now.AddDays(-45),
        };

    private static void AddAlerts(VirtualEconomyIndexDbContext database, DateTime now, int variantIdentifier)
    {
        var triggeredAtUtc = TriggeredAtUtc(now);
        database.Set<Alert>().AddRange(
            new Alert
            {
                Identifier = 1,
                CreatedAtUtc = now.AddDays(-40),
                UserIdentifier = FreeUserIdentifier,
                VariantIdentifier = variantIdentifier,
                PriceBasis = AlertPriceBasis.ReferencePrice,
                ConditionType = AlertConditionType.PriceBelow,
                ThresholdValue = 30.00m,
                IsRepeating = false,
                CooldownMinutes = AlertCooldownMinutes,
                IsEnabled = true,
                State = AlertState.Active,
                IsArmed = true,
                NotificationChannels = [new AlertNotificationChannel { NotificationChannelIdentifier = 1 }],
            },
            new Alert
            {
                Identifier = 2,
                CreatedAtUtc = now.AddDays(-30),
                UserIdentifier = PlusUserIdentifier,
                VariantIdentifier = variantIdentifier,
                PriceBasis = AlertPriceBasis.LowestAsk,
                ConditionType = AlertConditionType.PriceAbove,
                ThresholdValue = 35.00m,
                IsRepeating = true,
                CooldownMinutes = AlertCooldownMinutes,
                IsEnabled = true,
                State = AlertState.Active,
                IsArmed = false,
                CooldownEndsAtUtc = triggeredAtUtc.AddMinutes(AlertCooldownMinutes),
                LastTriggeredAtUtc = triggeredAtUtc,
                LastObservedValue = TriggerObservedValue,
                TriggerCount = 1,
                NotificationChannels =
                [
                    new AlertNotificationChannel { NotificationChannelIdentifier = 2 },
                    new AlertNotificationChannel { NotificationChannelIdentifier = 3 },
                ],
            });
    }

    /// <summary>Default of <c>Alerts:DefaultCooldownMinutes</c> (data model section 2.5).</summary>
    private const int AlertCooldownMinutes = 1440;

    private const decimal TriggerObservedValue = 35.40m;

    private static DateTime TriggeredAtUtc(DateTime now) => now.Date.AddDays(-1).AddHours(8).AddMinutes(30);

    /// <summary>One event of the repeating alert and its two outbox rows, keyed <c>alert:&lt;alert&gt;:&lt;bucket&gt;:&lt;channel&gt;</c>.</summary>
    private static void AddAlertEvent(VirtualEconomyIndexDbContext database, DateTime now)
    {
        var triggeredAtUtc = TriggeredAtUtc(now);
        var bucket = triggeredAtUtc.Date;
        var bucketText = bucket.ToString("yyyy-MM-dd'T'HH:mm", CultureInfo.InvariantCulture);
        var channels = new[]
        {
            (Identifier: 1L, Type: NotificationChannelType.Email, Address: PlusUserEmail, ChannelIdentifier: 2L),
            (Identifier: 2L, Type: NotificationChannelType.Telegram, Address: "100200300", ChannelIdentifier: 3L),
        };
        foreach (var channel in channels)
        {
            database.Set<NotificationOutboxMessage>().Add(new NotificationOutboxMessage
            {
                Identifier = channel.Identifier,
                CreatedAtUtc = triggeredAtUtc,
                UserIdentifier = PlusUserIdentifier,
                ChannelType = channel.Type,
                RecipientAddress = channel.Address,
                TemplateName = "AlertTriggered",
                PayloadJson = JsonSerializer.Serialize(new { alertIdentifier = 2, observedValue = TriggerObservedValue }),
                DeduplicationKey = FormattableString.Invariant($"alert:2:{bucketText}:{channel.ChannelIdentifier}"),
                Status = NotificationOutboxStatus.Sent,
                AttemptCount = 1,
                NextAttemptAtUtc = triggeredAtUtc,
                SentAtUtc = triggeredAtUtc.AddMinutes(1),
            });
        }

        database.Set<AlertEvent>().Add(new AlertEvent
        {
            Identifier = 1,
            CreatedAtUtc = triggeredAtUtc,
            AlertIdentifier = 2,
            TriggerBucketUtc = bucket,
            ObservedValue = TriggerObservedValue,
            NotificationOutboxIdentifier = 1,
        });
    }

    private static void AddPortfolio(
        VirtualEconomyIndexDbContext database,
        DateTime now,
        DateOnly today,
        Dictionary<string, int> variants)
    {
        const long portfolioIdentifier = 1;
        var holdings = HoldingNames
            .Select((name, position) => new PortfolioHolding
            {
                Identifier = position + 1,
                CreatedAtUtc = now.AddDays(-40),
                PortfolioIdentifier = portfolioIdentifier,
                VariantIdentifier = variants[name],
                Quantity = HoldingQuantities[position],
                PurchasePrice = HoldingPurchasePrices[position],
                PurchasedOn = today.AddDays(-40),
                SourceName = HoldingSourceName.Manual,
            })
            .ToList();

        database.Set<Portfolio>().Add(new Portfolio
        {
            Identifier = portfolioIdentifier,
            CreatedAtUtc = now.AddDays(-40),
            UserIdentifier = FreeUserIdentifier,
            Name = "Sample portfolio",
            DisplayCurrencyCode = DisplayCurrencyCode,
            IsShareEnabled = true,
            ShareToken = ShareToken,
            ShareCardSnapshotJson = ShareCardSnapshotJson,
            ShareCardCreatedAtUtc = now.AddDays(-1),
            Holdings = holdings,
        });

        for (var dayNumber = 0; dayNumber < PortfolioValuationDayCount; dayNumber++)
        {
            var fraction = (decimal)dayNumber / (PortfolioValuationDayCount - 1);
            database.Set<PortfolioValuationDaily>().Add(new PortfolioValuationDaily
            {
                PortfolioIdentifier = portfolioIdentifier,
                ValuationDate = today.AddDays(dayNumber - (PortfolioValuationDayCount - 1)),
                TotalValue = Math.Round(PortfolioStartValue + ((PortfolioTotalValue - PortfolioStartValue) * fraction), 4, MidpointRounding.AwayFromZero),
                TotalCost = PortfolioTotalCost,
                HoldingCount = PortfolioHoldingCount,
                PricedHoldingCount = PortfolioHoldingCount,
            });
        }
    }

    /// <summary>The finished anonymous import: two entries for the case, one for the pinned variant and one name that matched nothing.</summary>
    private static void AddInventoryImport(
        VirtualEconomyIndexDbContext database,
        DateTime now,
        Game game,
        Dictionary<string, int> variants)
    {
        var entries = new object[]
        {
            new { variantIdentifier = (int?)variants[KilowattCaseName], marketHashName = KilowattCaseName, quantity = 1, referencePrice = (decimal?)CaseValue },
            new { variantIdentifier = (int?)variants[KilowattCaseName], marketHashName = KilowattCaseName, quantity = 1, referencePrice = (decimal?)CaseValue },
            new { variantIdentifier = (int?)variants[RedlineName], marketHashName = RedlineName, quantity = 1, referencePrice = (decimal?)PricedItemValue },
            new { variantIdentifier = (int?)null, marketHashName = UnmatchedName, quantity = 1, referencePrice = (decimal?)null },
        };
        database.Set<InventoryImport>().Add(new InventoryImport
        {
            Identifier = 1,
            CreatedAtUtc = now,
            SteamIdentifier = SampleSteamIdentifier,
            GameIdentifier = game.Identifier,
            ResultToken = ResultToken,
            Status = InventoryImportStatus.Done,
            RequestedAtUtc = now,
            CompletedAtUtc = now,
            ItemCount = entries.Length,
            PricedItemCount = entries.Length - 1,
            UnpricedItemCount = 1,
            TotalValue = (2 * CaseValue) + PricedItemValue,
            ResultJson = JsonSerializer.Serialize(entries),
            ExpiresAtUtc = now.AddHours(24),
        });
    }

    private static void AddNewsletterSubscriptions(VirtualEconomyIndexDbContext database, DateTime now)
    {
        database.Set<NewsletterSubscription>().AddRange(
            new NewsletterSubscription
            {
                Identifier = 1,
                CreatedAtUtc = now.AddDays(-30),
                Email = PlusUserEmail,
                NormalizedEmail = PlusUserEmail.ToUpperInvariant(),
                UserIdentifier = PlusUserIdentifier,
                ListName = NewsletterListName.Weekly,
                Status = NewsletterSubscriptionStatus.Confirmed,
                SourceName = NewsletterSourceName.Settings,
                ConsentTextVersion = ConsentTextVersion,
                ConfirmationSentAtUtc = now.AddDays(-30),
                ConfirmedAtUtc = now.AddDays(-30).AddMinutes(5),
                UnsubscribeTokenHash = Hash("unsubscribe:" + PlusUserEmail),
            },
            new NewsletterSubscription
            {
                Identifier = 2,
                CreatedAtUtc = now.AddHours(-1),
                Email = "visitor@example.test",
                NormalizedEmail = "VISITOR@EXAMPLE.TEST",
                ListName = NewsletterListName.Weekly,
                Status = NewsletterSubscriptionStatus.PendingConfirmation,
                SourceName = NewsletterSourceName.Footer,
                ConsentTextVersion = ConsentTextVersion,
                ConfirmationTokenHash = Hash("confirmation:visitor@example.test"),
                ConfirmationSentAtUtc = now.AddHours(-1),
                UnsubscribeTokenHash = Hash("unsubscribe:visitor@example.test"),
            });
    }

    private static void AddApiAndUsage(
        VirtualEconomyIndexDbContext database,
        DateTime now,
        DateOnly today,
        List<Marketplace> marketplaces,
        int variantIdentifier)
    {
        database.Set<ApiKey>().Add(new ApiKey
        {
            Identifier = 1,
            CreatedAtUtc = now.AddDays(-20),
            UserIdentifier = PlusUserIdentifier,
            Name = "Sample key",
            KeyPrefix = "vei_sample_k",
            KeyHash = Hash("sample-api-key"),
            TierName = ApiTierName,
        });
        database.Set<ExportUsageCounter>().Add(new ExportUsageCounter
        {
            UserIdentifier = PlusUserIdentifier,
            UsageDate = today,
            CsvExportCount = ExportCountOfPlusUser,
        });

        var deviceClasses = new[] { DeviceClass.Desktop, DeviceClass.Mobile, DeviceClass.Desktop, DeviceClass.Tablet, DeviceClass.Unknown };
        for (var position = 0; position < AffiliateClickCount; position++)
        {
            database.Set<AffiliateClick>().Add(new AffiliateClick
            {
                Identifier = position + 1,
                CreatedAtUtc = now.AddHours(-position - 1),
                ClickedAtUtc = now.AddHours(-position - 1),
                MarketplaceIdentifier = marketplaces[position % marketplaces.Count].Identifier,
                VariantIdentifier = variantIdentifier,
                PageType = "Item",
                Placement = "PriceTable",
                IsAffiliateLink = position % 2 == 0,
                AddressHash = Hash(FormattableString.Invariant($"sample-address:{position}")),
                DeviceClass = deviceClasses[position],
            });
        }
    }

    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
