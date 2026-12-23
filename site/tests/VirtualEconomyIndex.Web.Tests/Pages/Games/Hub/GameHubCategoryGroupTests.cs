using VirtualEconomyIndex.Web.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

public sealed class GameHubCategoryGroupTests
{
    [Fact]
    public void CategoriesAreGroupedByFirstLetterWithDigitsTogether()
    {
        string[] names = ["Metal Raiders", "2010 Collectors Tins", "alliance Insight", "Age of Overlord", "5D's"];

        var groups = GameHubCategoryGroup.From(names.Select(name => new GameHubCategoryCard(name, "/" + name + "/", null)));

        Assert.Equal(["0-9", "A", "M"], groups.Select(group => group.Letter));
        Assert.Equal(["Age of Overlord", "alliance Insight"], groups[1].Categories.Select(category => category.Name));
    }
}
