using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// Keeps the site away from the Windows registry. On the host <c>Microsoft.Win32.Registry</c> could not be loaded, and the
/// framework reads the registry in two places the site does not need: the machine-wide data protection policy, read while
/// the host starts, and the system proxy settings, read by the first outgoing HTTP request.
/// </summary>
internal static class WindowsRegistryAvoidance
{
    /// <summary>The internal framework service that reads the data protection policy; registered on Windows only.</summary>
    internal const string RegistryPolicyResolverTypeName = "Microsoft.AspNetCore.DataProtection.IRegistryPolicyResolver";

    /// <summary>
    /// Removes the registry policy reader, so data protection uses its defaults and the configured key folder. Call it
    /// after <c>AddDataProtection</c>.
    /// </summary>
    internal static IServiceCollection RemoveDataProtectionRegistryPolicy(this IServiceCollection services)
    {
        var resolverType = typeof(IDataProtectionBuilder).Assembly.GetType(RegistryPolicyResolverTypeName);
        return resolverType is null ? services : services.RemoveAll(resolverType);
    }

    /// <summary>
    /// Makes every HTTP client without a proxy of its own connect directly, instead of looking up the Windows proxy
    /// settings. Other systems keep their proxy environment variables, which development machines may need.
    /// </summary>
    internal static void UseDirectConnectionsOnWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            HttpClient.DefaultProxy = new WebProxy();
        }
    }
}
