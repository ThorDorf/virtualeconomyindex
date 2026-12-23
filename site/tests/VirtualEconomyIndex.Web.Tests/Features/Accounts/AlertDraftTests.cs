using System.Globalization;
using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Web.Features.Accounts;
using VirtualEconomyIndex.Web.Features.Accounts.Alerts;
using VirtualEconomyIndex.Web.Features.Accounts.SignIn;

namespace VirtualEconomyIndex.Web.Tests.Features.Accounts;

public sealed class AlertDraftTests
{
    [Theory]
    [InlineData("25", "25")]
    [InlineData("25.5", "25.5")]
    [InlineData("25,50", "25.5")]
    [InlineData(" $1,250.75 ", "1250.75")]
    [InlineData("1.250,75", "1250.75")]
    [InlineData("0.0312", "0.0312")]
    public void APriceIsReadWithAPointOrAComma(string text, string expected)
    {
        Assert.True(Draft("price-falls-to", text).TryReadThreshold(out var threshold));
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), threshold);
    }

    [Theory]
    [InlineData("price-falls-to", "")]
    [InlineData("price-falls-to", "0")]
    [InlineData("price-falls-to", "-5")]
    [InlineData("price-falls-to", "abc")]
    [InlineData("price-falls-to", "1,250")]
    [InlineData("price-falls-to", "1.2.3")]
    [InlineData("price-falls-to", "12,34,56")]
    [InlineData("price-falls-to", "1e9")]
    [InlineData("falls-24-hours", "100")]
    [InlineData("unknown", "5")]
    public void AnythingUnclearIsRefused(string choice, string text) => Assert.False(Draft(choice, text).TryReadThreshold(out _));

    [Fact]
    public void ADraftSurvivesTheSignInLink()
    {
        var draft = new AlertDraft("/cs2/items/ak-47-redline/", "falls-7-days", "12.5", false, true);

        Assert.Equal(draft, AlertDraft.FromReturnPath(AccountPaths.ReturnPathOrDefault(draft.ToPath())));
        Assert.Null(AlertDraft.FromReturnPath(AccountPaths.Alerts));
    }

    [Theory]
    [InlineData("https://elsewhere.example/")]
    [InlineData("//elsewhere.example/")]
    [InlineData("/account//elsewhere.example/")]
    [InlineData("/account/\\elsewhere.example")]
    [InlineData("/account/../cs2/")]
    [InlineData("/account/sign-in/confirm/?token=x")]
    [InlineData("/cs2/")]
    [InlineData("/account/\r\nSet-Cookie: x")]
    [InlineData(null)]
    public void ALinkNeverLeadsOutOfTheAccountPages(string? path) => Assert.Equal(AccountPaths.Overview, AccountPaths.ReturnPathOrDefault(path));

    [Theory]
    [InlineData(" Visitor+Games@Example.COM ", "visitor+games@example.com")]
    [InlineData("victim@éxample.com", null)]
    [InlineData("a@b", null)]
    [InlineData("a b@example.com", null)]
    [InlineData("Name <a@example.com>", null)]
    [InlineData("a@example.com,b@example.com", null)]
    [InlineData("a@example.com\r\nBcc: b@example.com", null)]
    public void OnlyOnePlainAddressIsAccepted(string text, string? expected)
    {
        Assert.Equal(expected is not null, EmailAddressText.TryRead(text, out var address));
        if (expected is not null)
        {
            Assert.Equal(expected, address);
        }
    }

    [Theory]
    [InlineData("25", false, "price-falls-to")]
    [InlineData("35", false, "price-rises-to")]
    [InlineData("31", false, "price-falls-to")]
    [InlineData("31", true, "price-rises-to")]
    [InlineData("nonsense", false, "price-falls-to")]
    public void APriceFindsItsOwnDirection(string threshold, bool usesLowestAsk, string expected)
    {
        var item = new AlertItem { ReferencePrice = 32m, LowestAsk = 30m };

        Assert.Equal(expected, (Draft(AlertDraft.PriceValue, threshold) with { UsesLowestAsk = usesLowestAsk }).Towards(item).ChoiceKey);
        Assert.Equal("falls-7-days", Draft("falls-7-days", threshold).Towards(item).ChoiceKey);
    }

    [Fact]
    public void TheGraphHoldsThePriceOfTheAlert()
    {
        var graph = AlertGraph.Build([90m, 110m], 100m, 100m)!;

        Assert.Equal((75m, 125m, 50m), (graph.Low, graph.High, graph.TargetPosition));
        Assert.Equal("0,70 150,30 300,50", graph.Line);
        Assert.Equal(97m, AlertGraph.Build([90m, 110m], 100m, 1m)!.TargetPosition);
        Assert.Null(AlertGraph.Build([90m, 110m], 100m, null)!.TargetPosition);
        Assert.Null(AlertGraph.Build([], 100m, 100m));
    }

    private static AlertDraft Draft(string choice, string threshold) => new("/cs2/items/ak-47-redline/", choice, threshold);
}
