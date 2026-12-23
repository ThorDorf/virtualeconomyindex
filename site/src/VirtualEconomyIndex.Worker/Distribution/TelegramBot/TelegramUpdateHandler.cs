using System.Globalization;
using System.Net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Distribution.DiscordBot.PriceCommand;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>
/// Answers <c>/price item</c> in a chat, and gives a list of prices while a person types behind the name of the bot. It only
/// ever speaks when it is asked.
/// </summary>
public sealed partial class TelegramUpdateHandler(
    IPricedItemFinder finder,
    ItemPriceReader reader,
    IPriceTextFormatter prices,
    TelegramRequestLimiter limiter,
    IStringLocalizer<TelegramBotText> words,
    IOptions<TelegramBotOptions> options,
    IOptions<DistributionOptions> distribution,
    ILogger<TelegramUpdateHandler> logger)
{
    private const string LinkSource = "TelegramBot";
    private const string PriceCommand = "/price";
    private static readonly string[] HelpCommands = ["/start", "/help"];

    /// <summary>Null when there is nothing to say.</summary>
    public async Task<TelegramReply?> HandleAsync(TelegramUpdate update, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(update);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(options.Value.ReplyDeadlineMilliseconds);
        try
        {
            return update switch
            {
                { InlineQuery: { } query } when limiter.Allows(query.From.Identifier) => await SuggestAsync(query, deadline.Token).ConfigureAwait(false),
                { Message: { Text: { } text } message } when text.StartsWith('/') && limiter.Allows((message.From ?? message.Chat).Identifier) =>
                    await AnswerAsync(message, text, deadline.Token).ConfigureAwait(false),
                _ => null,
            };
        }
#pragma warning disable CA1031 // An error answer makes Telegram send the same update again and again.
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogFailed(logger, exception);
            return null;
        }
    }

    private async Task<TelegramReply?> AnswerAsync(TelegramMessage message, string text, CancellationToken cancellationToken)
    {
        var parts = text.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        // In a group a command can carry the name of the bot: "/price@name dragon bones".
        var command = parts[0].Split('@')[0];
        if (HelpCommands.Contains(command, StringComparer.OrdinalIgnoreCase) || (IsPrice(command) && parts.Length == 1))
        {
            return Reply(message, words["Help"].Value, null);
        }

        if (!IsPrice(command))
        {
            return null;
        }

        // A person can type an address, but only names are looked up here.
        var found = await finder.FindAsync(parts[1].TrimStart('/'), cancellationToken).ConfigureAwait(false);
        var item = found is null ? null : await reader.ReadAsync(found, cancellationToken).ConfigureAwait(false);
        return item is null ? Reply(message, words["NotFound"].Value, null)
            : item.Variant.ReferencePrice is null ? Reply(message, words["NoPrice", WebUtility.HtmlEncode(item.Name)].Value, null)
            : Reply(message, TextOf(item), LinkOf(item));
    }

    private async Task<TelegramReply> SuggestAsync(TelegramInlineQuery query, CancellationToken cancellationToken)
    {
        List<TelegramInlineResult> results = [];
        foreach (var suggestion in (await finder.SuggestAsync(query.Query ?? string.Empty, cancellationToken).ConfigureAwait(false)).Take(options.Value.MaximumSuggestions))
        {
            if (await finder.FindAsync(suggestion.PagePath, cancellationToken).ConfigureAwait(false) is { } found
                && await reader.ReadAsync(found, cancellationToken).ConfigureAwait(false) is { Variant.ReferencePrice: not null } item)
            {
                results.Add(new TelegramInlineResult(
                    results.Count.ToString(CultureInfo.InvariantCulture),
                    item.Name,
                    $"{PriceOf(item)} · {item.GameName}",
                    new TelegramMessageContent(TextOf(item), new TelegramLinkPreview(LinkOf(item), false))));
            }
        }

        return new TelegramInlineReply(query.Identifier, results, options.Value.SuggestionCacheSeconds);
    }

    private static bool IsPrice(string command) => command.Equals(PriceCommand, StringComparison.OrdinalIgnoreCase);

    private static TelegramMessageReply Reply(TelegramMessage message, string text, string? link) =>
        new(message.Chat.Identifier, text, new TelegramReplyParameters(message.Identifier), new TelegramLinkPreview(link, link is null));

    private string TextOf(ItemPrice item)
    {
        List<string> lines = [$"<a href=\"{WebUtility.HtmlEncode(LinkOf(item))}\">{WebUtility.HtmlEncode(item.Name)}</a>", $"<b>{WebUtility.HtmlEncode(PriceOf(item))}</b>"];
        if (item.Variant.ChangePercent24Hours is { } change)
        {
            lines.Add(words["Change24Hours", prices.FormatChangePercent(change)].Value);
        }

        return string.Join('\n', lines);
    }

    private string PriceOf(ItemPrice item) => prices.FormatPrice(item.Variant.ReferencePrice!.Amount, item.Variant.ReferencePrice.CurrencyCode);

    private string LinkOf(ItemPrice item) => DistributionLinkBuilder.Build(distribution.Value.SiteBaseUrl, item.PagePath, LinkSource, "Price");

    [LoggerMessage(EventId = 1, Level = LogLevel.Error, Message = "An update from Telegram could not be answered.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
