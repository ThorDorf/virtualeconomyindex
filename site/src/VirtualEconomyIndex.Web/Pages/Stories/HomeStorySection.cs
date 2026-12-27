using VirtualEconomyIndex.Web.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Stories;

/// <summary>The newest story right below the opening of the home page, for viewers whose app does not say where they come from.</summary>
public sealed class HomeStorySection(StoryReader reader) : IPageSection<HomePageContext>
{
    public int Order => HomeModel.FirstSectionOrder;

    public string PartialPath => "~/Pages/Stories/_HomeStory.cshtml";

    public async ValueTask<object?> BuildModelAsync(HomePageContext context, CancellationToken cancellationToken) =>
        await reader.ReadAsync(cancellationToken) is [var newest, ..] ? newest : null;
}
