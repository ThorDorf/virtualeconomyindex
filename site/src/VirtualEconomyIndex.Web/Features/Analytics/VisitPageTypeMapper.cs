namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Reads the kind of a page from its path, by the URL scheme of decisions section 5.</summary>
public static class VisitPageTypeMapper
{
    public static VisitPageType Map(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments switch
        {
            [] => VisitPageType.Home,
            ["play", ..] => VisitPageType.Game,
            ["learn" or "glossary" or "methodology", ..] => VisitPageType.Article,
            [_, "items", _, ..] => VisitPageType.Item,
            [_, "cases", _, ..] => VisitPageType.Case,
            [_, "tools", ..] => VisitPageType.Tool,
            _ => VisitPageType.Other,
        };
    }
}
