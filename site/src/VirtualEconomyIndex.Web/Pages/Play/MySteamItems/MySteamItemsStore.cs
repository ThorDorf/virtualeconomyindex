using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Keeps the results in memory for a while. Nothing about a visitor or a profile is written anywhere.</summary>
public sealed class MySteamItemsStore(IOptions<MySteamItemsOptions> options, TimeProvider timeProvider)
{
    /// <summary>Small letters only: the site writes every path in small letters, and the token stands in the path of the picture.</summary>
    private const string TokenAlphabet = "abcdefghijkmnopqrstuvwxyz23456789";
    private const int TokenLength = 26;

    private readonly Lock changes = new();
    private readonly Dictionary<string, MySteamItemsRead> reads = new(StringComparer.Ordinal);
    private long lastNumber;

    public MySteamItemsRead? Find(string? token)
    {
        lock (changes)
        {
            return token is not null && reads.TryGetValue(token, out var read) && read.ExpiresAt > timeProvider.GetUtcNow() ? read : null;
        }
    }

    /// <summary>The young result of the same profile, so that Steam is not asked twice; one that Steam refused is asked again.</summary>
    public MySteamItemsRead? Find(SteamProfileReference profile)
    {
        var now = timeProvider.GetUtcNow();
        lock (changes)
        {
            return reads.Values.FirstOrDefault(read => read.ExpiresAt > now
                && (read.Profile == profile || (profile.SteamIdentifier is not null && read.SteamIdentifier == profile.SteamIdentifier))
                && read is { State: MySteamItemsState.Reading or MySteamItemsState.Done, IsIncomplete: false });
        }
    }

    /// <summary>
    /// The visitors who are waiting and still there, in the order they are read. Who wants more games for a finished picture comes
    /// after everybody who has none yet.
    /// </summary>
    public IReadOnlyList<MySteamItemsRead> GetLine()
    {
        var now = timeProvider.GetUtcNow();
        var seenSince = now.AddSeconds(-options.Value.AwaySeconds);
        lock (changes)
        {
            return [.. reads.Values
                .Where(read => read.State == MySteamItemsState.Reading && read.ExpiresAt > now && read.LastSeenAt >= seenSince)
                .OrderBy(read => read.IsEveryGameWanted)
                .ThenBy(read => read.Number)];
        }
    }

    public MySteamItemsRead Add(SteamProfileReference profile)
    {
        var now = timeProvider.GetUtcNow();
        var read = new MySteamItemsRead(RandomNumberGenerator.GetString(TokenAlphabet, TokenLength), profile, Interlocked.Increment(ref lastNumber), now)
        {
            ExpiresAt = now.AddMinutes(options.Value.KeepMinutes),
        };
        lock (changes)
        {
            foreach (var old in reads.Values.Where(old => old.ExpiresAt <= now).ToList())
            {
                reads.Remove(old.Token);
            }

            if (reads.Count >= options.Value.MaximumKeptResults)
            {
                reads.Remove(reads.Values.MinBy(old => (old.State == MySteamItemsState.Reading, old.ExpiresAt))!.Token);
            }

            reads.Add(read.Token, read);
        }

        return read;
    }
}
