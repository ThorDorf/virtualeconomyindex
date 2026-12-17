using Microsoft.AspNetCore.Identity;

namespace VirtualEconomyIndex.Data.Identity;

/// <summary>
/// An external sign-in of a user, table <c>user_external_logins</c> (data model section 2.5): <c>Steam</c> or
/// <c>Google</c>.
/// </summary>
public sealed class ApplicationUserLogin : IdentityUserLogin<long>
{
    /// <summary>Steam only; refreshed at sign-in, not archived.</summary>
    public string? ProviderAvatarUrl { get; set; }
}
