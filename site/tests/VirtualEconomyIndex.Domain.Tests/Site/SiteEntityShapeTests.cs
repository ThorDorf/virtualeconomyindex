using System.Reflection;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Domain.Tests.Site;

/// <summary>
/// Reflection checks of docs/tasks/DAT-data-platform.md DAT-004 step 5, applied to the site entities,
/// plus the key rules of DAT-007 step 2 and the enumeration values of data model section 2.4 and 2.6.
/// </summary>
public sealed class SiteEntityShapeTests
{
    private static readonly Type[] Entities =
    [
        typeof(SlugRecord), typeof(UrlRedirect), typeof(ReleaseCohort), typeof(PageIndexState),
        typeof(SearchDocument), typeof(ContentPage), typeof(GameUpdate), typeof(GameUpdateEntity),
        typeof(InternalLink), typeof(LinkGraphReport), typeof(CrawlerHitsDaily), typeof(IndexationCheck),
        typeof(JobRun), typeof(ConnectorHealth), typeof(CacheInvalidationEvent),
    ];

    private static readonly Type[] EntitiesWithoutIdentifier =
    [
        typeof(GameUpdateEntity), typeof(InternalLink), typeof(LinkGraphReport),
        typeof(CrawlerHitsDaily), typeof(ConnectorHealth),
    ];

    private static void AssertEnumerationNames<TEnum>(string commaSeparatedNames) where TEnum : struct, Enum =>
        Assert.Equal(commaSeparatedNames, string.Join(",", Enum.GetNames<TEnum>()));

    [Fact]
    public void Every_entity_has_only_auto_properties_and_a_public_parameterless_constructor()
    {
        foreach (var entity in Entities)
        {
            Assert.True(entity.GetConstructor(Type.EmptyTypes) is { IsPublic: true }, $"{entity.Name} needs a public parameterless constructor.");

            var behaviour = entity
                .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .Select(method => method.Name)
                .ToList();
            Assert.True(behaviour.Count == 0, $"{entity.Name} has methods: {string.Join(", ", behaviour)}.");

            foreach (var property in entity.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                Assert.True(property.GetMethod is { IsPublic: true } && property.SetMethod is { IsPublic: true },
                    $"{entity.Name}.{property.Name} must be read-write and public.");
            }
        }
    }

    [Fact]
    public void No_property_name_contains_Id_as_a_word_part()
    {
        var pattern = new Regex("Id([A-Z]|$)");
        foreach (var entity in Entities)
        {
            foreach (var property in entity.GetProperties())
            {
                Assert.False(pattern.IsMatch(property.Name), $"{entity.Name}.{property.Name} uses Id instead of Identifier.");
            }
        }
    }

    [Fact]
    public void Entities_with_a_surrogate_key_have_Identifier_and_CreatedAtUtc()
    {
        foreach (var entity in Entities.Except(EntitiesWithoutIdentifier))
        {
            Assert.NotNull(entity.GetProperty("Identifier"));
            Assert.Equal(typeof(DateTime), entity.GetProperty("CreatedAtUtc")?.PropertyType);
        }
    }

    [Fact]
    public void Entities_with_their_own_primary_key_have_neither_Identifier_nor_CreatedAtUtc()
    {
        foreach (var entity in EntitiesWithoutIdentifier)
        {
            Assert.Null(entity.GetProperty("Identifier"));
            Assert.Null(entity.GetProperty("CreatedAtUtc"));
        }
    }

    [Fact]
    public void Identifier_types_follow_the_data_model_integer_widths()
    {
        Assert.Equal(typeof(short), typeof(ReleaseCohort).GetProperty("Identifier")?.PropertyType);
        Assert.Equal(typeof(int), typeof(PageIndexState).GetProperty("Identifier")?.PropertyType);
        Assert.Equal(typeof(long), typeof(JobRun).GetProperty("Identifier")?.PropertyType);
    }

    [Fact]
    public void Enumeration_columns_are_typed_and_hold_exactly_the_data_model_values()
    {
        AssertEnumerationNames<IndexState>("Hidden,NoIndex,Indexable");
        AssertEnumerationNames<PageType>("Item,Variant,Container,Collection,ItemList,Marketplace,MarketplaceComparison,Index,Movers,Statistics,Update,Content,Tool,Static");
        AssertEnumerationNames<PruneReason>("FailedDataQuality,NotIndexedWithoutImpressions,IndexedWithoutClicks");
        AssertEnumerationNames<ReleaseCohortStatus>("Planned,Open,Closed");
        AssertEnumerationNames<SearchDocumentType>("Item,Container,Collection,Marketplace,Index,Content,Game,ItemList");
        AssertEnumerationNames<ContentType>("Article,GlossaryTerm,Methodology,MarketplaceProfile,Statistics,Update,Legal,Author,Page");
        AssertEnumerationNames<GameUpdateType>("GameUpdate,ContainerRelease,CollectionRelease,Tournament,Sale,Other");
        AssertEnumerationNames<GameUpdateSourceName>("SteamNewsFeed,CatalogueImport,Manual");
        AssertEnumerationNames<GameUpdateStatus>("Detected,Drafted,Published,Ignored");
        AssertEnumerationNames<GameUpdateEntityType>("Item,Container,Collection");
        AssertEnumerationNames<InternalLinkTargetStatus>("Available,Hidden,Redirect,NotFound");
        AssertEnumerationNames<IndexationCheckSourceName>("UrlInspection,ManualEntry");
        AssertEnumerationNames<IndexationCheckDecision>("OpenNextCohort,Hold,Stall");
        AssertEnumerationNames<JobRunStatus>("Running,Succeeded,Failed,Skipped");
        AssertEnumerationNames<CircuitState>("Closed,Open,HalfOpen");
    }

    [Fact]
    public void Navigation_properties_are_the_three_named_in_the_task()
    {
        Assert.Equal(typeof(ReleaseCohort), typeof(PageIndexState).GetProperty("Cohort")?.PropertyType);
        Assert.Equal(typeof(List<GameUpdateEntity>), typeof(GameUpdate).GetProperty("Entities")?.PropertyType);
        Assert.Equal(typeof(ContentPage), typeof(GameUpdate).GetProperty("ContentPage")?.PropertyType);
    }
}
