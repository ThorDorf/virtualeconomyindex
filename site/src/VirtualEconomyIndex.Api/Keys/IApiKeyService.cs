namespace VirtualEconomyIndex.Api.Keys;

/// <summary>The key of an account. An account has one: a new key replaces the old one.</summary>
public interface IApiKeyService
{
    Task<ApiKeyOverview?> FindAsync(long userIdentifier, CancellationToken cancellationToken);

    /// <summary>Makes a key, which replaces the one before, and returns its text. Only its hash is stored.</summary>
    Task<string> CreateAsync(long userIdentifier, string name, CancellationToken cancellationToken);

    Task RevokeAsync(long userIdentifier, CancellationToken cancellationToken);
}

/// <summary>What the account page shows of a key. <paramref name="NewKey"/> is its whole text, for a few minutes after it was made.</summary>
public sealed record ApiKeyOverview(string Name, string VisibleText, DateTime CreatedAtUtc, long UsedToday, string? NewKey);
