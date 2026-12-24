using System.Net;

namespace VirtualEconomyIndex.Worker.Distribution.Dispatch;

/// <param name="PlatformPostIdentifier">The identifier the platform gave the post; null when it was not sent.</param>
/// <param name="Error">Why it was not sent; never a login.</param>
/// <param name="CanRetry">True only when the platform certainly did not publish the post.</param>
public sealed record ChannelSendResult(string? PlatformPostIdentifier, string? Error, bool CanRetry)
{
    public bool Succeeded => Error is null;

    public static ChannelSendResult Sent(string? identifier) => new(identifier, null, false);

    public static ChannelSendResult NotConfirmed(string error) => new(null, error, false);

    /// <summary>Nothing was sent, so it is safe to try again.</summary>
    public static ChannelSendResult NotYet(string error) => new(null, error, true);

    /// <summary>Too many requests is a clear refusal and is tried again; a server error may have published the post, so it is not.</summary>
    public static ChannelSendResult Refused(string platform, HttpStatusCode statusCode) =>
        new(null, $"{platform} answered {(int)statusCode}", statusCode == HttpStatusCode.TooManyRequests);
}
