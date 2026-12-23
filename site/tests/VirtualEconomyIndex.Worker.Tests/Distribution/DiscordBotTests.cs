using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSec.Cryptography;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Distribution.DiscordBot;
using VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class DiscordBotTests : IDisposable
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1798032000);
    private static readonly PriceReadModel Price = new(12.5m, "USD", null, null, Now.UtcDateTime);

    private readonly ServiceProvider localisation = new ServiceCollection().AddLogging().AddLocalization(options => options.ResourcesPath = "Resources").BuildServiceProvider();
    private readonly DiscordBotOptions options = new() { Enabled = true, PublicKey = "00", CommandsPerServerPerMinute = 2, ReplyDeadlineMilliseconds = 100 };
    private readonly RecordingLog installations = new();
    private readonly FakeCommand command = new();
    private DiscordCommandLimiter? limiter;

    public void Dispose()
    {
        limiter?.Dispose();
        localisation.Dispose();
    }

    [Fact]
    public void OnlyARecentRequestSignedByDiscordIsValid()
    {
        using var key = Key.Create(SignatureAlgorithm.Ed25519);
        var publicKey = Convert.ToHexStringLower(key.PublicKey.Export(KeyBlobFormat.RawPublicKey));
        var timestamp = "1798032000";
        var body = Encoding.UTF8.GetBytes("""{"type":1}""");
        var signature = Convert.ToHexStringLower(SignatureAlgorithm.Ed25519.Sign(key, [.. Encoding.ASCII.GetBytes(timestamp), .. body]));
        bool IsValid(string candidate, byte[] content, DateTimeOffset now) => DiscordRequestSignature.IsValid(publicKey, candidate, timestamp, content, now, TimeSpan.FromMinutes(5));

        Assert.True(IsValid(signature, body, Now));
        Assert.False(IsValid(signature, Encoding.UTF8.GetBytes("""{"type":2}"""), Now));
        Assert.False(IsValid(signature, body, Now.AddMinutes(6)));
        Assert.False(IsValid("zz", body, Now));
        Assert.False(IsValid(string.Empty, body, Now));
    }

    [Theory]
    [InlineData("""{"type":2,"guild_id":"7","member":{"user":{"id":"9"}},"authorizing_integration_owners":{"0":"7"},"data":{"name":"price","options":[{"name":"item","value":"whip"}]}}""", "7", "7")]
    [InlineData("""{"type":2,"guild_id":"7","member":{"user":{"id":"9"}},"authorizing_integration_owners":{"1":"9"},"data":{"name":"price","options":[{"name":"item","value":"whip"}]}}""", "7", null)]
    [InlineData("""{"type":2,"user":{"id":"9"},"data":{"name":"price","options":[{"name":"item","value":"whip"}]}}""", "9", null)]
    public void ACommandIsCountedByServerOrMember(string body, string limitKey, string? installedServer) =>
        Assert.Equal(new DiscordInteraction(DiscordInteraction.Command, "price", "whip", limitKey, installedServer), DiscordInteraction.Read(Encoding.UTF8.GetBytes(body)));

    [Fact]
    public async Task APingIsAnsweredWithAPong() =>
        Assert.Equal("""{"type":1}""", JsonSerializer.Serialize(await HandleAsync(DiscordInteraction.Ping), DiscordMessages.Json));

    [Fact]
    public async Task ACommandOverTheLimitOfItsServerIsNotRun()
    {
        await HandleAsync(DiscordInteraction.Command);
        await HandleAsync(DiscordInteraction.Command);
        var answer = await HandleAsync(DiscordInteraction.Command);

        Assert.Equal(2, command.Runs);
        Assert.Equal(["7", "7"], installations.Servers);
        Assert.Equal("Too many commands, try again in a minute.", answer.Data!.Content);
        Assert.Equal(64, answer.Data.Flags);
    }

    [Fact]
    public async Task ASlowOrFailingCommandStillGetsAnAnswer()
    {
        command.Work = token => Task.Delay(Timeout.Infinite, token);
        Assert.Equal("Something went wrong. Please try again.", (await HandleAsync(DiscordInteraction.Command)).Data!.Content);
        command.Work = _ => throw new InvalidOperationException("broken");
        Assert.Empty((await HandleAsync(DiscordInteraction.Suggestions)).Data!.Choices!);
    }

    [Fact]
    public async Task ThePriceComesWithItsChangesTheCheapestShopsAndOneLink()
    {
        var answer = await PriceCommand(new FoundItem("cs2", "redline", "/cs2/items/redline/"), Row("Skinport", 11m), Row("CSFloat", 12m)).AnswerAsync("/cs2/items/redline/", CancellationToken.None);

        var embed = Assert.Single(answer.Data!.Embeds!);
        Assert.Equal("Redline", embed.Title);
        Assert.Equal("https://virtualeconomyindex.com/cs2/items/redline/?utm_source=discord-bot&utm_medium=auto-post&utm_campaign=price", embed.Url);
        Assert.Equal("**$12.5**\n+4% in 24 hours · -2% in 7 days", embed.Description);
        Assert.Equal("Skinport: $11\nCSFloat: $12", Assert.Single(embed.Fields!).Value);
        Assert.Equal("https://virtualeconomyindex.com/images/share-cards/cs2/items/redline.png", embed.Image!.Url);
        Assert.Contains("\"allowed_mentions\":{\"parse\":[]}", JsonSerializer.Serialize(answer, DiscordMessages.Json), StringComparison.Ordinal);
    }

    [Fact]
    public async Task OneMarketplaceIsNoList() =>
        Assert.Null(Assert.Single((await PriceCommand(new FoundItem("cs2", "redline", "/cs2/items/redline/"), Row("Skinport", 11m)).AnswerAsync("redline", CancellationToken.None)).Data!.Embeds!).Fields);

    [Fact]
    public async Task AnUnknownItemIsSaidToTheMemberOnly()
    {
        var answer = await PriceCommand(null).AnswerAsync("nothing", CancellationToken.None);
        Assert.StartsWith("No item found.", answer.Data!.Content, StringComparison.Ordinal);
        Assert.Equal(64, answer.Data.Flags);
    }

    [Fact]
    public async Task ASuggestionNamesTheGameAndSendsBackThePage() =>
        Assert.Equal(new DiscordChoice("Redline · Counter-Strike 2", "/cs2/items/redline/"), Assert.Single(await PriceCommand(null).SuggestAsync("red", CancellationToken.None)));

    [Fact]
    public async Task TheCommandsAreRegisteredWithTheTokenOfTheBot()
    {
        using var handler = new RecordingHandler();
        handler.Answer("[]");
        options.ApplicationIdentifier = "42";
        options.BotToken = "token";

        // The recording client has no base address, so the job gets one that has it.
        await new DiscordCommandRegistrationJob([PriceCommand(null)], new ClientWithAddress(handler), Options.Create(options))
            .RunStepAsync(null!, CancellationToken.None);

        var (request, body) = Assert.Single(handler.Requests);
        Assert.Equal("https://discord.com/api/v10/applications/42/commands", request.RequestUri!.ToString());
        Assert.Equal("Bot token", request.Headers.Authorization!.ToString());
        Assert.Contains("\"name\":\"item\"", body, StringComparison.Ordinal);
        Assert.Contains("\"autocomplete\":true", body, StringComparison.Ordinal);
        Assert.Contains("\"integration_types\":[0,1]", body, StringComparison.Ordinal);
    }

    private IStringLocalizer<DiscordBotText> Words => localisation.GetRequiredService<IStringLocalizer<DiscordBotText>>();

    private Task<DiscordAnswer> HandleAsync(int type)
    {
        limiter ??= new DiscordCommandLimiter(Options.Create(options));
        return new DiscordInteractionHandler([command], limiter, installations, Words, Options.Create(options), NullLogger<DiscordInteractionHandler>.Instance)
            .HandleAsync(new DiscordInteraction(type, "price", "whip", "7", "7"), CancellationToken.None);
    }

    private PriceSlashCommand PriceCommand(FoundItem? found, params MarketplaceComparisonRowReadModel[] rows) => new(
        new FakeFinder(found),
        new ItemPriceReader(new FakeItems()),
        new FakeMarketplaces(rows),
        new FakePrices(),
        Words,
        Options.Create(options),
        Options.Create(new DistributionOptions()),
        new ConfigurationBuilder().AddInMemoryCollection([new("Features:ShareCards", "true")]).Build());

    private static MarketplaceComparisonRowReadModel Row(string name, decimal price) => new(
        1, name, name, name, default, Price with { Amount = price }, 0, Price with { Amount = price }, 1, null, null, true, null, PriceFreshness.Current);

    private sealed class ClientWithAddress(RecordingHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false) { BaseAddress = new Uri("https://discord.com/api/v10/") };
    }

    private sealed class RecordingLog : IDiscordInstallationLog
    {
        public List<string> Servers { get; } = [];

        public Task RecordAsync(string serverIdentifier, CancellationToken cancellationToken)
        {
            Servers.Add(serverIdentifier);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeCommand : IDiscordSlashCommand
    {
        public int Runs { get; private set; }

        public Func<CancellationToken, Task> Work { get; set; } = _ => Task.CompletedTask;

        public DiscordCommandDefinition Definition => new("price", "Price", [0], [0], []);

        public async Task<IReadOnlyList<DiscordChoice>> SuggestAsync(string text, CancellationToken cancellationToken)
        {
            await Work(cancellationToken);
            return [new DiscordChoice(text, text)];
        }

        public async Task<DiscordAnswer> AnswerAsync(string text, CancellationToken cancellationToken)
        {
            Runs++;
            await Work(cancellationToken);
            return DiscordMessages.Private(text);
        }
    }

    internal sealed class FakeFinder(FoundItem? found) : IPricedItemFinder
    {
        public Task<IReadOnlyList<ItemSuggestion>> SuggestAsync(string text, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ItemSuggestion>>([new ItemSuggestion("Redline", "Counter-Strike 2", "/cs2/items/redline/")]);

        public Task<FoundItem?> FindAsync(string textOrPagePath, CancellationToken cancellationToken) => Task.FromResult(found);
    }

    internal sealed class FakeItems : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) => Task.FromResult<ItemPageReadModel?>(new(
            new ItemPageGameReadModel(1, gameSlug, "Counter-Strike 2", "CS2"),
            new ItemPageItemReadModel(1, "Redline", itemSlug, null, null, null, null, default, "skin", default, null, null, null),
            IndexState.Indexable,
            [],
            5,
            [new ItemPageVariantReadModel(5, "default", "Default", null, Price, null, 2, null, 4m, -2m, null, null, 1, 1m)],
            [],
            [],
            [],
            []));
    }

    private sealed class FakeMarketplaces(MarketplaceComparisonRowReadModel[] rows) : IMarketplaceComparisonQuery
    {
        public Task<MarketplaceComparisonReadModel?> GetAsync(int variantIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult<MarketplaceComparisonReadModel?>(new(variantIdentifier, rows));
    }

    internal sealed class FakePrices : IPriceTextFormatter
    {
        public string FormatPrice(decimal amount, string currencyCode) => FormattableString.Invariant($"${amount:0.##}");

        public string FormatChangePercent(decimal changePercent) => FormattableString.Invariant($"{changePercent:+0.#;-0.#}%");
    }
}
