using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Domain.Tests.Accounts;

/// <summary>
/// Shape checks of the account and money entities (DAT-008): counts, the key convention,
/// the enumeration values and the plain-entity rules of DAT-004 step 5.
/// </summary>
public sealed class AccountEntityShapeTests
{
    private static readonly string[] EntityNames =
    [
        "MagicLinkToken",
        "NotificationChannel",
        "Watchlist",
        "WatchlistItem",
        "Alert",
        "AlertNotificationChannel",
        "NotificationThrottleCounter",
        "AlertEvent",
        "NotificationOutboxMessage",
        "Portfolio",
        "InventoryImport",
        "NewsletterSubscription",
        "PortfolioHolding",
        "PortfolioValuationDaily",
        "Subscription",
        "Entitlement",
        "ExportUsageCounter",
        "BillingWebhookEvent",
        "ApiKey",
        "ApiUsageCounter",
        "AffiliateClick",
        "AccountDeletion"
    ];

    private static readonly string[] EntitiesWithIdentifier =
    [
        "MagicLinkToken",
        "NotificationChannel",
        "Watchlist",
        "WatchlistItem",
        "Alert",
        "AlertEvent",
        "NotificationOutboxMessage",
        "Portfolio",
        "InventoryImport",
        "NewsletterSubscription",
        "PortfolioHolding",
        "Subscription",
        "BillingWebhookEvent",
        "ApiKey",
        "AffiliateClick",
        "AccountDeletion"
    ];

    private static readonly string[] EntitiesWithCompositeKey =
    [
        "AlertNotificationChannel",
        "NotificationThrottleCounter",
        "PortfolioValuationDaily",
        "Entitlement",
        "ExportUsageCounter",
        "ApiUsageCounter"
    ];

    private static readonly (string Name, Type Type, string[] Values)[] Enumerations =
    [
        ("NotificationChannelType", typeof(NotificationChannelType), new[] { "Email", "Telegram", "Discord", "WebPush", "Webhook" }),
        ("NotificationChannelDisabledReason", typeof(NotificationChannelDisabledReason), new[] { "User", "DeliveryFailures", "PlanLimit" }),
        ("AlertPriceBasis", typeof(AlertPriceBasis), new[] { "ReferencePrice", "LowestAsk" }),
        ("AlertConditionType", typeof(AlertConditionType), new[] { "PriceAbove", "PriceBelow", "ChangePercentAbove", "ChangePercentBelow", "AllTimeHigh", "AllTimeLow", "BackInStock" }),
        ("AlertState", typeof(AlertState), new[] { "Active", "Triggered", "CoolingDown", "Paused", "ChannelFailed" }),
        ("AlertPauseReason", typeof(AlertPauseReason), new[] { "User", "PlanLimit" }),
        ("NotificationOutboxStatus", typeof(NotificationOutboxStatus), new[] { "Pending", "Sending", "Sent", "Failed", "Cancelled" }),
        ("HoldingSourceName", typeof(HoldingSourceName), new[] { "Manual", "InventoryImport" }),
        ("InventoryImportStatus", typeof(InventoryImportStatus), new[] { "Queued", "Fetching", "Done", "PrivateInventory", "NotFound", "SourceUnavailable", "Failed" }),
        ("NewsletterListName", typeof(NewsletterListName), new[] { "Weekly", "DailyDigest" }),
        ("NewsletterSubscriptionStatus", typeof(NewsletterSubscriptionStatus), new[] { "PendingConfirmation", "Confirmed", "Unsubscribed", "Bounced" }),
        ("NewsletterSourceName", typeof(NewsletterSourceName), new[] { "AlertForm", "InventoryResult", "Onboarding", "Settings", "Footer" }),
        ("BillingPeriod", typeof(BillingPeriod), new[] { "Monthly", "Yearly" }),
        ("SubscriptionStatus", typeof(SubscriptionStatus), new[] { "Trialing", "Active", "PastDue", "Paused", "Cancelled", "Expired" }),
        ("PlanName", typeof(PlanName), new[] { "Free", "Plus", "Pro", "Metered49", "Metered199", "Metered499" }),
        ("EntitlementSourceName", typeof(EntitlementSourceName), new[] { "Subscription", "Manual", "Promotion" }),
        ("AccountDeletionReason", typeof(AccountDeletionReason), new[] { "UserRequest", "Inactivity", "OwnerAction" }),
        ("DeviceClass", typeof(DeviceClass), new[] { "Desktop", "Mobile", "Tablet", "Unknown" })
    ];

    private static Type[] AccountTypes() =>
        typeof(Alert).Assembly.GetTypes()
            .Where(type => type.Namespace == "VirtualEconomyIndex.Domain.Accounts")
            .ToArray();

    [Fact]
    public void There_are_22_entity_classes_and_18_enumerations()
    {
        var types = AccountTypes();
        Assert.Equal(22, EntityNames.Length);

        // A static class is abstract: the rules of an alert are not an entity.
        Assert.Equal(22, types.Count(type => type is { IsClass: true, IsAbstract: false }));
        Assert.Equal(18, types.Count(type => type.IsEnum));
        Assert.Equal(18, Enumerations.Length);
    }

    [Fact]
    public void Every_expected_entity_is_a_public_sealed_class()
    {
        foreach (var name in EntityNames)
        {
            var type = AccountTypes().SingleOrDefault(candidate => candidate.Name == name);
            Assert.True(type is not null && type.IsClass && type.IsSealed && type.IsPublic, name);
        }
    }

    [Fact]
    public void Entities_with_identifier_have_identifier_and_created_at_utc_and_others_have_neither()
    {
        foreach (var name in EntitiesWithIdentifier)
        {
            var type = AccountTypes().Single(candidate => candidate.Name == name);
            Assert.Equal(typeof(long), type.GetProperty("Identifier")?.PropertyType);
            Assert.Equal(typeof(DateTime), type.GetProperty("CreatedAtUtc")?.PropertyType);
        }

        foreach (var name in EntitiesWithCompositeKey)
        {
            var type = AccountTypes().Single(candidate => candidate.Name == name);
            Assert.Null(type.GetProperty("Identifier"));
            Assert.Null(type.GetProperty("CreatedAtUtc"));
        }
    }

    [Fact]
    public void Every_entity_is_a_plain_class_with_auto_properties_and_a_parameterless_constructor()
    {
        foreach (var name in EntityNames)
        {
            var type = AccountTypes().Single(candidate => candidate.Name == name);
            Assert.NotNull(type.GetConstructor(Type.EmptyTypes));
            foreach (var property in type.GetProperties())
            {
                Assert.True(property.CanRead && property.CanWrite, $"{name}.{property.Name}");
                Assert.NotNull(type.GetField($"<{property.Name}>k__BackingField",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic));
            }
        }
    }

    [Fact]
    public void No_property_name_contains_an_Id_word()
    {
        var pattern = new System.Text.RegularExpressions.Regex("Id(?=[A-Z]|$)");
        foreach (var type in AccountTypes())
        {
            foreach (var property in type.GetProperties())
            {
                Assert.False(pattern.IsMatch(property.Name), $"{type.Name}.{property.Name}");
            }
        }
    }

    [Fact]
    public void Alert_has_no_property_starting_with_NotificationChannelIdentifier()
    {
        var alert = AccountTypes().Single(candidate => candidate.Name == "Alert");
        Assert.DoesNotContain(
            alert.GetProperties(),
            property => property.Name.StartsWith("NotificationChannelIdentifier", StringComparison.Ordinal));
    }

    [Fact]
    public void Enumerations_have_exactly_the_documented_values()
    {
        foreach (var (name, type, values) in Enumerations)
        {
            Assert.Equal(name, type.Name);
            Assert.True(type.IsEnum, name);
            Assert.Equal(values, Enum.GetNames(type));
        }
    }

    [Fact]
    public void Enumeration_properties_have_the_enumeration_type()
    {
        var expectations = new (string Owner, string Property, Type Type)[]
        {
            ("Alert", "PriceBasis", typeof(AlertPriceBasis)),
            ("Alert", "ConditionType", typeof(AlertConditionType)),
            ("Alert", "State", typeof(AlertState)),
            ("Alert", "PauseReason", typeof(AlertPauseReason?)),
            ("NotificationChannel", "ChannelType", typeof(NotificationChannelType)),
            ("NotificationChannel", "DisabledReason", typeof(NotificationChannelDisabledReason?)),
            ("NotificationOutboxMessage", "Status", typeof(NotificationOutboxStatus)),
            ("PortfolioHolding", "SourceName", typeof(HoldingSourceName)),
            ("InventoryImport", "Status", typeof(InventoryImportStatus)),
            ("NewsletterSubscription", "ListName", typeof(NewsletterListName)),
            ("NewsletterSubscription", "Status", typeof(NewsletterSubscriptionStatus)),
            ("NewsletterSubscription", "SourceName", typeof(NewsletterSourceName)),
            ("Subscription", "BillingPeriod", typeof(BillingPeriod)),
            ("Subscription", "Status", typeof(SubscriptionStatus)),
            ("Subscription", "PlanName", typeof(PlanName)),
            ("Entitlement", "PlanName", typeof(PlanName)),
            ("Entitlement", "SourceName", typeof(EntitlementSourceName)),
            ("AccountDeletion", "Reason", typeof(AccountDeletionReason)),
            ("AffiliateClick", "DeviceClass", typeof(DeviceClass)),
        };

        foreach (var (owner, property, expectedType) in expectations)
        {
            var type = AccountTypes().Single(candidate => candidate.Name == owner);
            Assert.Equal(expectedType, type.GetProperty(property)?.PropertyType);
        }
    }
}
