using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemLists.Classes;

/// <summary>The filters of the sticker and agent lists with the published configuration (task WEB-025).</summary>
public sealed class ClassListFilterTests : IDisposable
{
    private static readonly string[] ClassParameters = ["tournament", "team", "finish", "faction"];

    private readonly HostingWebApplicationFactory factory = new();
    private readonly IServiceScope scope;
    private readonly List<IItemListFilterDefinition> definitions;

    public ClassListFilterTests()
    {
        scope = factory.Services.CreateScope();
        definitions = scope.ServiceProvider.GetServices<IItemListFilterDefinition>().ToList();
    }

    public void Dispose()
    {
        scope.Dispose();
        factory.Dispose();
    }

    [Theory]
    [InlineData("stickers", "tournament,team,finish")]
    [InlineData("agents", "faction")]
    [InlineData("charms", "")]
    [InlineData("rifles", "")]
    [InlineData("rifles/ak-47", "")]
    public void Each_class_filter_stands_on_its_own_list_only(string categoryPath, string expected)
    {
        var request = Parse(string.Empty, categoryPath)!;

        Assert.Equal(expected, string.Join(',', request.Filters.Select(filter => filter.ParameterName).Intersect(ClassParameters)));
    }

    [Fact]
    public void The_values_reach_the_filter_of_the_query_as_the_names_have_them()
    {
        var stickers = Parse("?tournament=cologne-2014&team=natus-vincere&finish=foil", "stickers")!;
        var agents = Parse("?faction=fbi", "agents")!;

        Assert.Equal(new ItemListFilter(null, null, null, "Natus Vincere", "Foil", "Cologne 2014"), stickers.Filter);
        Assert.Equal(new ItemListFilter(null, null, null, NameEnding: "FBI"), agents.Filter);
        Assert.Contains("team=natus-vincere", stickers.BuildUrl("/cs2/stickers/", ItemListSortChoice.Default), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("?tournament=no-such-tournament")]
    [InlineData("?team=Natus Vincere")]
    [InlineData("?finish=foil&finish=holo")]
    public void A_value_outside_the_list_is_refused(string queryString) => Assert.Null(Parse(queryString, "stickers"));

    [Fact]
    public void Every_filter_has_a_label_and_values_with_an_address_and_a_name_of_their_own()
    {
        var filters = definitions.Where(definition => ClassParameters.Contains(definition.ParameterName)).ToList();

        Assert.Equal(ClassParameters.Length, filters.Count);
        Assert.All(filters, filter =>
        {
            Assert.False(filter.Label.StartsWith("Label.", StringComparison.Ordinal), filter.Label);
            var choices = filter.ChoicesFor([]);
            Assert.NotEmpty(choices);
            Assert.Distinct(choices.Select(choice => choice.Value));
            Assert.Distinct(choices.Select(choice => choice.Label));
        });
    }

    private ItemListRequest? Parse(string queryString, string categoryPath) => ItemListRequest.Parse(
        new QueryCollection(QueryHelpers.ParseQuery(queryString).ToDictionary(pair => pair.Key, pair => new StringValues(pair.Value.ToArray()))),
        categoryPath,
        definitions);
}
