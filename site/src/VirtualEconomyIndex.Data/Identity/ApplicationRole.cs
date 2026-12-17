using Microsoft.AspNetCore.Identity;

namespace VirtualEconomyIndex.Data.Identity;

/// <summary>The ASP.NET Core Identity role of table <c>roles</c> (data model section 2.5), with <see cref="long"/> keys.</summary>
public sealed class ApplicationRole : IdentityRole<long>
{
}
