using System.Globalization;

namespace VirtualEconomyIndex.Web.Hosting;

/// <summary>
/// The one culture of the site, for requests and for everything outside them. Without it, start-up and background work use the
/// server's own culture, and a decimal such as "0.0001" cannot be read on a host with a decimal comma.
/// </summary>
internal static class HostCulture
{
    /// <summary>Sets the culture of the current thread and of every thread started later.</summary>
    public static void Use()
    {
        var culture = CultureInfo.GetCultureInfo(WebHostServiceCollectionExtensions.CultureName);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }
}
