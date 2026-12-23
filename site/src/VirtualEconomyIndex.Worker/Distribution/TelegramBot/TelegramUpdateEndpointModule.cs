using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Worker.Distribution.Channels.Telegram;

namespace VirtualEconomyIndex.Worker.Distribution.TelegramBot;

/// <summary>Maps <c>POST /webhooks/telegram/updates/</c>, which Telegram calls for every question to the bot.</summary>
public sealed class TelegramUpdateEndpointModule : IEndpointModule
{
    public const string Path = "/webhooks/telegram/updates/";

    private const long MaximumBodyBytes = 262144;

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints
            .MapPost(Path, HandleAsync)
            .AllowAnonymous()
            .CacheOutput(policy => policy.NoCache())
            .WithDisplayName("Telegram updates");
    }

    private static async Task<IResult> HandleAsync(HttpContext context, IOptions<TelegramBotOptions> options, IOptions<TelegramChannelOptions> channel)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        var token = channel.Value.BotToken;
        if (!options.Value.Enabled || token.Length == 0)
        {
            return Results.NotFound();
        }

        if (!TelegramSecret.IsValid(token, context.Request.Headers[TelegramSecret.HeaderName].ToString()))
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } limit)
        {
            limit.MaxRequestBodySize = MaximumBodyBytes;
        }

        TelegramUpdate? update;
        try
        {
            update = await JsonSerializer.DeserializeAsync<TelegramUpdate>(context.Request.Body, cancellationToken: context.RequestAborted).ConfigureAwait(false);
        }
        catch (JsonException)
        {
            return Results.BadRequest();
        }

        var reply = update is null
            ? null
            : await context.RequestServices.GetRequiredService<TelegramUpdateHandler>().HandleAsync(update, context.RequestAborted).ConfigureAwait(false);
        return reply is null ? Results.Ok() : Results.Json<object>(reply, TelegramReply.Json);
    }
}
