using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Seo;

namespace VirtualEconomyIndex.Web.Tests.Seo.Routing;

public sealed class GameSlugRouteConstraintTests
{
    [Theory]
    [InlineData("cs2", true)]
    [InlineData("CS2", false)]
    [InlineData("marketplaces", false)]
    [InlineData("items", false)]
    public void Only_the_slug_of_a_released_game_matches_in_lower_case(string slug, bool expected)
    {
        var query = new FakeGameListQuery();
        query.Slugs.Add("cs2");
        var constraint = new GameSlugRouteConstraint(GameSlugCacheFactory.Create(query, new FakeTimeProvider()));

        var values = new RouteValueDictionary { ["gameSlug"] = slug };
        var matched = constraint.Match(null, null, "gameSlug", values, RouteDirection.IncomingRequest);

        Assert.Equal(expected, matched);
    }

    [Fact]
    public void A_route_value_that_is_missing_does_not_match()
    {
        var query = new FakeGameListQuery();
        query.Slugs.Add("cs2");
        var constraint = new GameSlugRouteConstraint(GameSlugCacheFactory.Create(query, new FakeTimeProvider()));

        var matched = constraint.Match(null, null, "gameSlug", new RouteValueDictionary(), RouteDirection.IncomingRequest);

        Assert.False(matched);
    }
}
