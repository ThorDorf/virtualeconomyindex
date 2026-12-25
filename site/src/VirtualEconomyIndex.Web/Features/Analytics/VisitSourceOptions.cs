namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>One named source of visits.</summary>
public sealed class VisitSourceOptions
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Host names of the pages visitors come from; <c>*</c> stands for any text.</summary>
    public List<string> Hosts { get; set; } = [];

    /// <summary>Values of <c>utm_source</c> on our own links, for apps that name no page.</summary>
    public List<string> Campaigns { get; set; } = [];

    /// <summary>What the browser inside the app writes in its user agent, for apps that often name no page before.</summary>
    public List<string> AppTokens { get; set; } = [];
}
