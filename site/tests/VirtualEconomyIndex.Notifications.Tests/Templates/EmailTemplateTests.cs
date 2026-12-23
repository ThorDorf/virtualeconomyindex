using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Notifications.Delivery;

namespace VirtualEconomyIndex.Notifications.Tests.Templates;

public sealed class EmailTemplateTests : IDisposable
{
    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    private static readonly DateTime Noon = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private readonly ServiceProvider provider;

    public EmailTemplateTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Notifications:SiteBaseUrl"] = "https://virtualeconomyindex.com" })
            .Build();
        provider = new ServiceCollection().AddLogging().AddNotifications(configuration).BuildServiceProvider();
    }

    public void Dispose() => provider.Dispose();

    [Fact]
    public void ASignInEmailHoldsTheLinkInTextAndInHtml()
    {
        var message = Render(NotificationTemplateNames.MagicLink, new MagicLinkPayload("/account/sign-in/confirm/?token=abc&return=%2Faccount%2F", 15, Noon));

        Assert.Contains("https://virtualeconomyindex.com/account/sign-in/confirm/?token=abc&return=%2Faccount%2F", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("href=\"https://virtualeconomyindex.com/account/sign-in/confirm/?token=abc&amp;return=%2Faccount%2F\"", message.HtmlBody, StringComparison.Ordinal);
        Assert.Contains("15 minutes", message.TextBody, StringComparison.Ordinal);
        AssertNoMissingText(message);
    }

    [Fact]
    public void ASignInEmailThatAlsoSavesAnAlertNamesIt()
    {
        var message = Render(NotificationTemplateNames.MagicLink, new MagicLinkPayload("/x", 15, Noon, "AK-47 | Redline: Falls to $25.00"));

        Assert.Contains("AK-47 | Redline: Falls to $25.00", message.TextBody, StringComparison.Ordinal);
        AssertNoMissingText(message);
    }

    [Theory]
    [InlineData(AlertConditionType.PriceBelow, null)]
    [InlineData(AlertConditionType.PriceAbove, null)]
    [InlineData(AlertConditionType.ChangePercentBelow, AlertWindowKeys.Hours24)]
    [InlineData(AlertConditionType.ChangePercentAbove, AlertWindowKeys.Days7)]
    public void AnAlertEmailStatesEveryPriceWithItsTime(AlertConditionType conditionType, string? windowKey)
    {
        var message = Render(NotificationTemplateNames.AlertTriggered, Alert(conditionType, windowKey, "AK-47 | Redline"));

        Assert.Contains("AK-47 | Redline", message.Subject, StringComparison.Ordinal);
        Assert.Contains("$24.90", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("Skinport", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("22 Dec 2026, 12:00 UTC", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("https://virtualeconomyindex.com/cs2/items/ak-47-redline/?utm_source=alert", message.TextBody, StringComparison.Ordinal);
        Assert.Contains("https://virtualeconomyindex.com/account/alerts/", message.TextBody, StringComparison.Ordinal);
        AssertNoMissingText(message);
    }

    [Fact]
    public void AnItemNameCannotAddMarkup()
    {
        var message = Render(NotificationTemplateNames.AlertTriggered, Alert(AlertConditionType.PriceBelow, null, "<script>alert(1)</script>"));

        Assert.DoesNotContain("<script", message.HtmlBody, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TheEmailAfterDeletionRenders() => AssertNoMissingText(Render(NotificationTemplateNames.AccountDeleted, new { }));

    private static AlertTriggeredPayload Alert(AlertConditionType conditionType, string? windowKey, string itemName) => new(
        itemName, "/cs2/items/ak-47-redline/", conditionType, AlertPriceBasis.ReferencePrice, "$25.00", windowKey, "$25.10", Noon, "+3.0%", "$24.90", "Skinport", Noon, Noon.AddDays(-3), false);

    /// <summary>A text without a resource prints its key, such as <c>Heading.PriceBelow</c>.</summary>
    private static void AssertNoMissingText(NotificationMessage message)
    {
        Assert.NotEmpty(message.Subject);
        foreach (var text in new[] { message.Subject, message.TextBody })
        {
            Assert.DoesNotMatch("(?m)^(Heading|Subject|Action|Footer|Expiry|Window|ViewItem|ManageAlerts|ReferencePrice|LowestAsk|SiteName|Body|Paragraph)[A-Za-z0-9.-]*:?( http.*)?$", text);
            Assert.DoesNotContain("{0}", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Window.", text, StringComparison.Ordinal);
        }
    }

    private NotificationMessage Render(string templateName, object payload)
    {
        var template = provider.GetRequiredService<NotificationTemplateRegistry>().Find(templateName, NotificationChannelType.Email);
        Assert.NotNull(template);
        return template.Render("visitor@example.test", JsonSerializer.SerializeToElement(payload, PayloadOptions));
    }
}
