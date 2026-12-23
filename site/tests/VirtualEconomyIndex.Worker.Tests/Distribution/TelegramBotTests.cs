using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Worker.Distribution.Channels.Telegram;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;
using VirtualEconomyIndex.Worker.Distribution.TelegramBot;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class TelegramBotTests : IDisposable
{
    private const string Link = "https://virtualeconomyindex.com/cs2/items/redline/?utm_source=telegram-bot&utm_medium=auto-post&utm_campaign=price";
    private static readonly FoundItem Redline = new("cs2", "redline", "/cs2/items/redline/");

    private readonly ServiceProvider localisation = new ServiceCollection().AddLogging().AddLocalization(options => options.ResourcesPath = "Resources").BuildServiceProvider();
    private readonly IOptions<TelegramBotOptions> options = Options.Create(new TelegramBotOptions { Enabled = true, RequestsPerPersonPerMinute = 2 });
    private readonly TelegramRequestLimiter limiter;

    public TelegramBotTests() => limiter = new TelegramRequestLimiter(options);

    public void Dispose()
    {
        limiter.Dispose();
        localisation.Dispose();
    }

    [Theory]
    [InlineData("/price redline")]
    [InlineData("/price@SomeBot  redline")]
    public async Task APriceIsAnsweredToTheQuestionWithALink(string text)
    {
        var reply = Assert.IsType<TelegramMessageReply>(await AskAsync(text, Redline));

        Assert.Equal(-7, reply.ChatId);
        Assert.Equal(3, reply.ReplyParameters.MessageId);
        Assert.Equal($"<a href=\"{Link.Replace("&", "&amp;", StringComparison.Ordinal)}\">Redline</a>\n<b>$12.5</b>\n+4% in 24 hours", reply.Text);
        Assert.Equal(Link, reply.LinkPreviewOptions.Url);
    }

    [Theory]
    [InlineData("/start", "Type /price")]
    [InlineData("/price", "Type /price")]
    [InlineData("/price nothing", "No item found.")]
    public async Task WithoutAnItemItSaysWhatToDo(string text, string expected) =>
        Assert.StartsWith(expected, Assert.IsType<TelegramMessageReply>(await AskAsync(text, null)).Text, StringComparison.Ordinal);

    [Theory]
    [InlineData("what does redline cost")]
    [InlineData("/ban redline")]
    [InlineData("/")]
    [InlineData(null)]
    public async Task ItIsSilentUnlessItIsAsked(string? text) => Assert.Null(await AskAsync(text, Redline));

    [Fact]
    public async Task APersonOverTheLimitGetsNoAnswer()
    {
        await AskAsync("/price redline", Redline);
        await AskAsync("/price redline", Redline);
        Assert.Null(await AskAsync("/price redline", Redline));
    }

    [Fact]
    public async Task TypingBehindTheNameOfTheBotGivesAListOfPrices()
    {
        var update = JsonSerializer.Deserialize<TelegramUpdate>("""{"update_id":1,"inline_query":{"id":"q","from":{"id":9},"query":"red","offset":""}}""")!;

        var reply = await Handler(Redline).HandleAsync(update, CancellationToken.None);

        var json = JsonSerializer.Serialize<object>(reply!, TelegramReply.Json);
        Assert.Contains("\"method\":\"answerInlineQuery\"", json, StringComparison.Ordinal);
        Assert.Contains("\"inline_query_id\":\"q\"", json, StringComparison.Ordinal);
        Assert.Contains("\"type\":\"article\"", json, StringComparison.Ordinal);
        Assert.Contains("\"parse_mode\":\"HTML\"", json, StringComparison.Ordinal);
        Assert.Equal("$12.5 · Counter-Strike 2", Assert.Single(Assert.IsType<TelegramInlineReply>(reply).Results).Description);
    }

    [Fact]
    public void OnlyTheSecretOfTheTokenIsValid()
    {
        Assert.True(TelegramSecret.IsValid("1:a", TelegramSecret.Of("1:a")));
        Assert.False(TelegramSecret.IsValid("1:a", TelegramSecret.Of("1:b")));
        Assert.False(TelegramSecret.IsValid("1:a", string.Empty));
    }

    [Fact]
    public async Task TheAddressIsRegisteredWithItsSecret()
    {
        using var handler = new RecordingHandler();
        handler.Answer("{}");
        handler.Answer("{}");
        var channel = Options.Create(new TelegramChannelOptions { BotToken = "1:a" });

        await new TelegramRegistrationJob(new Clients(handler), Words, options, channel, Options.Create(new DistributionOptions())).RunStepAsync(null!, CancellationToken.None);

        var (request, body) = handler.Requests[0];
        Assert.Equal("https://api.telegram.org/bot1:a/setWebhook", request.RequestUri!.ToString());
        Assert.Contains("https://virtualeconomyindex.com/webhooks/telegram/updates/", body, StringComparison.Ordinal);
        Assert.Contains(TelegramSecret.Of("1:a"), body, StringComparison.Ordinal);
        Assert.EndsWith("/setMyCommands", handler.Requests[1].Request.RequestUri!.ToString(), StringComparison.Ordinal);
    }

    private IStringLocalizer<TelegramBotText> Words => localisation.GetRequiredService<IStringLocalizer<TelegramBotText>>();

    private Task<TelegramReply?> AskAsync(string? text, FoundItem? found) =>
        Handler(found).HandleAsync(new TelegramUpdate(new TelegramMessage(3, new TelegramParty(-7), new TelegramParty(9), text), null), CancellationToken.None);

    private TelegramUpdateHandler Handler(FoundItem? found) => new(
        new DiscordBotTests.FakeFinder(found),
        new ItemPriceReader(new DiscordBotTests.FakeItems()),
        new DiscordBotTests.FakePrices(),
        limiter,
        Words,
        options,
        Options.Create(new DistributionOptions()),
        NullLogger<TelegramUpdateHandler>.Instance);

    private sealed class Clients(RecordingHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }
}
