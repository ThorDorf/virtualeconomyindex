using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Worker.Distribution.DiscordBot;

/// <summary>
/// Maps <c>POST /webhooks/discord/interactions/</c>, the Interactions Endpoint URL of the Discord application. Discord calls
/// it for every command, so the bot needs no connection of its own. A request without a valid signature is answered 401.
/// </summary>
public sealed class DiscordInteractionEndpointModule : IEndpointModule
{
    public const string Path = "/webhooks/discord/interactions/";

    private const int MaximumBodyBytes = 65536;

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        endpoints
            .MapPost(Path, HandleAsync)
            .AllowAnonymous()
            .CacheOutput(policy => policy.NoCache())
            .WithDisplayName("Discord interactions");
    }

    private static async Task<IResult> HandleAsync(HttpContext context, IOptions<DiscordBotOptions> options, TimeProvider timeProvider)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        var settings = options.Value;
        if (!settings.IsConfigured)
        {
            return Results.NotFound();
        }

        if (await ReadBodyAsync(context.Request, context.RequestAborted).ConfigureAwait(false) is not { } body)
        {
            return Results.StatusCode(StatusCodes.Status413PayloadTooLarge);
        }

        var headers = context.Request.Headers;
        var isFromDiscord = DiscordRequestSignature.IsValid(
            settings.PublicKey,
            headers[DiscordRequestSignature.SignatureHeader].ToString(),
            headers[DiscordRequestSignature.TimestampHeader].ToString(),
            body,
            timeProvider.GetUtcNow(),
            TimeSpan.FromSeconds(settings.MaximumRequestAgeSeconds));
        if (!isFromDiscord)
        {
            return Results.StatusCode(StatusCodes.Status401Unauthorized);
        }

        DiscordInteraction interaction;
        try
        {
            interaction = DiscordInteraction.Read(body);
        }
        catch (Exception exception) when (exception is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return Results.BadRequest();
        }

        var handler = context.RequestServices.GetRequiredService<DiscordInteractionHandler>();
        return Results.Json(await handler.HandleAsync(interaction, context.RequestAborted).ConfigureAwait(false), DiscordMessages.Json);
    }

    /// <summary>Null when the body is larger than any command.</summary>
    private static async Task<byte[]?> ReadBodyAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        var buffer = new byte[MaximumBodyBytes + 1];
        var length = await request.Body.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, cancellationToken).ConfigureAwait(false);
        return length > MaximumBodyBytes ? null : buffer[..length];
    }
}
