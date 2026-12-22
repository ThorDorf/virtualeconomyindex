namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The kinds of page the visit estimate tells apart. A name is part of a source key of <c>visit_counters</c>, so it never changes.</summary>
public enum VisitPageType
{
    Home,
    Item,
    Case,
    Tool,
    Game,
    Article,
    Other,
}
