using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Worker.Jobs.Notifications.NotificationDispatchJob;

namespace VirtualEconomyIndex.Web.Features.Accounts.SignIn;

/// <summary>The database holds only the SHA-256 hash of a token; the token itself exists in the email.</summary>
internal sealed partial class MagicLinkService(
    VirtualEconomyIndexDbContext context,
    UserManager<ApplicationUser> userManager,
    INotificationOutboxWriter outboxWriter,
    IRateLimitGate rateLimitGate,
    IServiceScopeFactory scopeFactory,
    IOptions<AccountsOptions> options,
    TimeProvider timeProvider,
    ILogger<MagicLinkService> logger) : IMagicLinkService
{
    private const int TokenBytes = 32;
    private const int MaximumTokenLength = 100;

    public async Task<bool> RequestAsync(string address, string returnPath, MagicLinkAlert? alert, HttpContext httpContext)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(address);
        ArgumentException.ThrowIfNullOrWhiteSpace(returnPath);
        ArgumentNullException.ThrowIfNull(httpContext);

        var cancellationToken = httpContext.RequestAborted;
        var visitor = RateLimitPartitionKeys.ForNetwork(httpContext);
        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.SignIn, visitor, cancellationToken)
            || !await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.MagicLinkNetwork, visitor, cancellationToken)
            || !await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.MagicLink, Hash(address), cancellationToken))
        {
            LogLimited(logger);
            return false;
        }

        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenBytes));
        var tokenHash = Hash(token);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiryMinutes = options.Value.SignInLinkExpiryMinutes;
        var expiresAtUtc = now.AddMinutes(expiryMinutes);
        context.Set<MagicLinkToken>().Add(new MagicLinkToken
        {
            CreatedAtUtc = now,
            Email = address,
            TokenHash = tokenHash,
            ExpiresAtUtc = expiresAtUtc,
        });
        var confirmPath = QueryHelpers.AddQueryString(AccountPaths.SignInConfirm, new Dictionary<string, string?>
        {
            ["token"] = token,
            [AccountPaths.ReturnParameter] = returnPath,
        });
        var deduplicationKey = "magic-link:" + tokenHash;
        outboxWriter.Add(new NotificationOutboxRequest(
            null,
            NotificationChannelType.Email,
            address,
            NotificationTemplateNames.MagicLink,
            new MagicLinkPayload(confirmPath, expiryMinutes, expiresAtUtc, alert),
            deduplicationKey));
        await context.SaveChangesAsync(cancellationToken);

        // After the response, so that the answer takes equally long whatever the email provider does. The scheduled job sends it
        // when this fails.
        httpContext.Response.OnCompleted(async () =>
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<INotificationDispatcher>().DispatchOneAsync(deduplicationKey, CancellationToken.None);
            }
#pragma warning disable CA1031 // Nothing may escape after the response; the job sends the message at its next call.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                LogNotSentAtOnce(logger, exception.GetType().Name);
            }
        });
        return true;
    }

    public async Task<string?> FindAddressAsync(string? token, CancellationToken cancellationToken)
    {
        if (token is not { Length: > 0 and <= MaximumTokenLength })
        {
            return null;
        }

        var (tokenHash, now) = (Hash(token), timeProvider.GetUtcNow().UtcDateTime);
        return await context.Set<MagicLinkToken>().AsNoTracking()
            .Where(stored => stored.TokenHash == tokenHash && stored.ConsumedAtUtc == null && stored.ExpiresAtUtc > now)
            .Select(stored => stored.Email)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<string?> FindAddressOfSpentAsync(string? token, CancellationToken cancellationToken)
    {
        if (token is not { Length: > 0 and <= MaximumTokenLength })
        {
            return null;
        }

        var (tokenHash, now) = (Hash(token), timeProvider.GetUtcNow().UtcDateTime);
        return await context.Set<MagicLinkToken>().AsNoTracking()
            .Where(stored => stored.TokenHash == tokenHash && (stored.ConsumedAtUtc != null || stored.ExpiresAtUtc <= now))
            .Select(stored => stored.Email)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<ApplicationUser?> ConsumeAsync(string? token, CancellationToken cancellationToken)
    {
        if (await FindAddressAsync(token, cancellationToken) is not { } address)
        {
            return null;
        }

        var (tokenHash, now) = (Hash(token!), timeProvider.GetUtcNow().UtcDateTime);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var consumed = await context.Set<MagicLinkToken>()
            .Where(stored => stored.TokenHash == tokenHash && stored.ConsumedAtUtc == null && stored.ExpiresAtUtc > now)
            .ExecuteUpdateAsync(update => update.SetProperty(stored => stored.ConsumedAtUtc, now), cancellationToken);
        if (consumed != 1)
        {
            return null;
        }

        var user = await userManager.FindByEmailAsync(address);
        if (user is not null && !string.Equals(user.Email, address, StringComparison.OrdinalIgnoreCase))
        {
            // The database compares more loosely than addresses do. Never open the account of another address.
            return null;
        }

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = address,
                Email = address,
                EmailConfirmed = true,
                PreferredCurrencyCode = CurrencyCode.UnitedStatesDollar.Value,
                LastSignedInAtUtc = now,
                CreatedAtUtc = now,
            };
            Ensure(await userManager.CreateAsync(user));
        }
        else
        {
            user.EmailConfirmed = true;
            user.LastSignedInAtUtc = now;
            user.InactivityWarningSentAtUtc = null;
            Ensure(await userManager.UpdateAsync(user));
        }

        if (!await context.Set<NotificationChannel>().AnyAsync(channel => channel.UserIdentifier == user.Id && channel.ChannelType == NotificationChannelType.Email, cancellationToken))
        {
            context.Set<NotificationChannel>().Add(new NotificationChannel
            {
                CreatedAtUtc = now,
                UserIdentifier = user.Id,
                ChannelType = NotificationChannelType.Email,
                Address = address,
                IsVerified = true,
                IsEnabled = true,
                VerifiedAtUtc = now,
            });
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return user;
    }

    private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException("The account could not be saved: " + string.Join(", ", result.Errors.Select(error => error.Code)));
        }
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "A sign-in link was not sent: asked too often.")]
    private static partial void LogLimited(ILogger logger);

    [LoggerMessage(EventId = 2, Level = LogLevel.Warning, Message = "A sign-in link was not sent at once ({Reason}); the job sends it.")]
    private static partial void LogNotSentAtOnce(ILogger logger, string reason);
}
