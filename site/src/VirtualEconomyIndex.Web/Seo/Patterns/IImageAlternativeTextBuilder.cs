namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>One method per row of playbook section 3.5.</summary>
public interface IImageAlternativeTextBuilder
{
    string ForItem(string itemName, string gameName, string? variantName = null);

    string ForCase(string caseName, string gameName);

    string ForSparkline(string subject, decimal changePercent);

    string ForChart(string subject, DateOnly startDate, DateOnly endDate);

    string ForMarketplaceLogo(string marketplaceName);

    /// <summary>A decorative icon has an empty alternative text.</summary>
    string ForDecorativeIcon();
}
