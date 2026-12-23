namespace VirtualEconomyIndex.Web.Features.Advertising.Options;

/// <summary>The advertising networks the site may work with (decision MON-4). With <see cref="None"/> an enabled slot shows a house promotion.</summary>
public enum AdvertisingNetworkName
{
    None,
    AdSense,
    NitroPay,
    Playwire,
    Venatus,
}
