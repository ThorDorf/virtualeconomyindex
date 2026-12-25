using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>A story with the item it is about.</summary>
public sealed record PricedStory(string Slug, Story Story, WatchedItemReadModel Item)
{
    public string Path => StoryPaths.Of(Slug);
}
