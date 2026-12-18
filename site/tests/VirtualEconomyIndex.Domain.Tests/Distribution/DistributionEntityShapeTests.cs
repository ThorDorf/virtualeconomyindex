using System.Reflection;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Domain.Tests.Distribution;

/// <summary>
/// Reflection checks of docs/tasks/DAT-data-platform.md DAT-004 step 5, applied to the distribution entities,
/// and the enumeration values of data model section 2.6 and 2.8.
/// </summary>
public sealed class DistributionEntityShapeTests
{
    private static readonly Type[] Entities =
    [
        typeof(DistributionPost),
        typeof(OperationalFlag),
        typeof(DistributionSetting),
        typeof(BotInstallation),
        typeof(BotChannelSubscription),
        typeof(BotWatch),
        typeof(NewsletterIssue),
        typeof(VisitCounter),
        typeof(GrowthIndicatorSnapshot),
    ];

    private static void AssertEnumerationNames<TEnum>(string commaSeparatedNames) where TEnum : struct, Enum =>
        Assert.Equal(commaSeparatedNames, string.Join(",", Enum.GetNames<TEnum>()));

    [Fact]
    public void Every_entity_has_only_auto_properties_and_a_public_parameterless_constructor()
    {
        foreach (var entity in Entities)
        {
            Assert.True(entity.GetConstructor(Type.EmptyTypes) is { IsPublic: true }, $"{entity.Name} needs a public parameterless constructor.");

            var behaviour = entity
                .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name)
                .ToList();
            Assert.True(behaviour.Count == 0, $"{entity.Name} has methods: {string.Join(", ", behaviour)}.");

            foreach (var property in entity.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                Assert.True(property.GetMethod is { IsPublic: true } && property.SetMethod is { IsPublic: true },
                    $"{entity.Name}.{property.Name} must be read-write and public.");
            }
        }
    }

    [Fact]
    public void No_property_name_contains_Id_as_a_word_part()
    {
        var pattern = new Regex("Id([A-Z]|$)");
        foreach (var entity in Entities)
        {
            foreach (var property in entity.GetProperties())
            {
                Assert.False(pattern.IsMatch(property.Name), $"{entity.Name}.{property.Name} uses Id instead of Identifier.");
            }
        }
    }

    [Fact]
    public void Operational_flag_has_its_own_key_and_no_identifier()
    {
        Assert.Null(typeof(OperationalFlag).GetProperty("Identifier"));
        Assert.Null(typeof(OperationalFlag).GetProperty("CreatedAtUtc"));
        Assert.Equal(typeof(string), typeof(OperationalFlag).GetProperty("FlagName")?.PropertyType);
    }

    [Fact]
    public void Tables_with_their_own_key_have_no_identifier_and_no_creation_time()
    {
        foreach (var entity in new[] { typeof(DistributionSetting), typeof(VisitCounter), typeof(GrowthIndicatorSnapshot) })
        {
            Assert.Null(entity.GetProperty("Identifier"));
            Assert.Null(entity.GetProperty("CreatedAtUtc"));
        }

        Assert.Equal(typeof(string), typeof(DistributionSetting).GetProperty("SettingName")?.PropertyType);
        Assert.Equal(typeof(DateOnly), typeof(VisitCounter).GetProperty("VisitDate")?.PropertyType);
        Assert.Equal(typeof(string), typeof(VisitCounter).GetProperty("SourceKey")?.PropertyType);
        Assert.Equal(typeof(long), typeof(VisitCounter).GetProperty("VisitCount")?.PropertyType);
        Assert.Equal(typeof(string), typeof(GrowthIndicatorSnapshot).GetProperty("IndicatorKey")?.PropertyType);
        Assert.Equal(typeof(decimal?), typeof(GrowthIndicatorSnapshot).GetProperty("Value")?.PropertyType);
        Assert.Equal(typeof(decimal?), typeof(GrowthIndicatorSnapshot).GetProperty("TargetValue")?.PropertyType);
    }

    [Fact]
    public void Visit_counter_has_exactly_the_three_columns_of_the_data_model()
    {
        var names = typeof(VisitCounter).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal);
        Assert.Equal(["SourceKey", "VisitCount", "VisitDate"], names);
    }

    [Fact]
    public void Tables_with_an_identifier_have_it_and_the_creation_time()
    {
        foreach (var entity in new[] { typeof(BotInstallation), typeof(BotChannelSubscription), typeof(BotWatch), typeof(NewsletterIssue) })
        {
            Assert.Equal(typeof(long), entity.GetProperty("Identifier")?.PropertyType);
            Assert.Equal(typeof(DateTime), entity.GetProperty("CreatedAtUtc")?.PropertyType);
        }

        Assert.Equal(typeof(string), typeof(NewsletterIssue).GetProperty("Edition")?.PropertyType);
        Assert.Equal(typeof(int), typeof(BotWatch).GetProperty("VariantIdentifier")?.PropertyType);
        Assert.Equal(typeof(long?), typeof(BotChannelSubscription).GetProperty("LastDeliveredPostIdentifier")?.PropertyType);
        Assert.Equal(typeof(long?), typeof(NewsletterIssue).GetProperty("LastSentSubscriptionIdentifier")?.PropertyType);
    }

    [Fact]
    public void Distribution_post_has_identifier_and_the_columns_added_by_section_2_8()
    {
        Assert.Equal(typeof(long), typeof(DistributionPost).GetProperty("Identifier")?.PropertyType);
        Assert.Equal(typeof(DateTime), typeof(DistributionPost).GetProperty("CreatedAtUtc")?.PropertyType);
        Assert.Equal(typeof(string), typeof(DistributionPost).GetProperty("LanguageCode")?.PropertyType);
        Assert.Equal(typeof(DateTime?), typeof(DistributionPost).GetProperty("HoldNotifiedAtUtc")?.PropertyType);
    }

    [Fact]
    public void Enumeration_values_match_the_data_model()
    {
        AssertEnumerationNames<DistributionPostState>("Draft,Held,Sent,Failed,Cancelled");
        AssertEnumerationNames<DistributionApprovalState>("NotRequired,Pending,Approved,Rejected");
        AssertEnumerationNames<BotPlatform>("Discord,Telegram");
        AssertEnumerationNames<BotSubscriptionType>("DailyIndexClose,TopMovers,NewReleasePage");
        AssertEnumerationNames<BotWatchConditionType>("PriceAbove,PriceBelow");
        AssertEnumerationNames<NewsletterIssueState>("Draft,Approved,Sent,Cancelled");
        AssertEnumerationNames<GrowthIndicatorSourceName>("Calculated,Manual");
        AssertEnumerationNames<GrowthReviewSignal>("None,Stop,DoubleDown");
    }

    [Fact]
    public void Distribution_paused_flag_name_is_the_data_model_key()
    {
        Assert.Equal("DistributionPaused", OperationalFlagNames.DistributionPaused);
    }

    [Fact]
    public void Distribution_setting_names_are_the_data_model_names()
    {
        Assert.Equal("EventMode", DistributionSettingNames.EventMode);
        Assert.Equal("EventModeStartedAtUtc", DistributionSettingNames.EventModeStartedAtUtc);
        Assert.Equal("ControlBotUpdateOffset", DistributionSettingNames.ControlBotUpdateOffset);
        Assert.Equal("TelegramBotUpdateOffset", DistributionSettingNames.TelegramBotUpdateOffset);
        Assert.Equal("AllTimeHighOrLowLastHour", DistributionSettingNames.AllTimeHighOrLowLastHour);
    }
}
