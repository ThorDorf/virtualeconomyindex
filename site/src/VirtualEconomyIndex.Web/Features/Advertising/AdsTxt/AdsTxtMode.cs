namespace VirtualEconomyIndex.Web.Features.Advertising.AdsTxt;

public enum AdsTxtMode
{
    /// <summary>The record of our Google AdSense account, or without one that nobody may sell our advertising space.</summary>
    Placeholder,

    /// <summary>The lines from configuration.</summary>
    Inline,

    /// <summary>Sends the reader to the file the network keeps for us.</summary>
    Redirect,
}
