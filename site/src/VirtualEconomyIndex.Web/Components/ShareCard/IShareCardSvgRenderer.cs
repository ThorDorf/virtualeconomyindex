namespace VirtualEconomyIndex.Web.Components.ShareCard;

/// <summary>Draws a share card as one SVG document that refers to nothing outside itself.</summary>
public interface IShareCardSvgRenderer
{
    string Render(ShareCardModel model);
}
