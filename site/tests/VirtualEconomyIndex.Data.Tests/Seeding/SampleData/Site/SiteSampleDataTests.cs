using static VirtualEconomyIndex.Data.Tests.Seeding.PricesSampleDatabaseQueries;

namespace VirtualEconomyIndex.Data.Tests.Seeding;

[Trait("Category", "Integration")]
public sealed class SiteSampleDataTests : IClassFixture<SeededSampleDatabase>
{
    private readonly SeededSampleDatabase database;

    public SiteSampleDataTests(SeededSampleDatabase database)
    {
        this.database = database;
    }

    private Task<long> CountAsync(string sql) => ScalarAsync<long>(database.Container.ConnectionString, sql);

    [Fact]
    public async Task The_seeder_finished_and_cohort_1_is_open()
    {
        Assert.True(database.WasSeeded);
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM release_cohorts WHERE cohort_number = 1 AND status = 'Open' AND opened_at_utc IS NOT NULL"));
        Assert.Equal(27, await CountAsync("SELECT page_count FROM release_cohorts WHERE cohort_number = 1"));
    }

    [Fact]
    public async Task Exactly_27_programmatic_pages_are_indexable_in_cohort_1_with_the_stable_sitemap_file()
    {
        Assert.Equal(27, await CountAsync(
            "SELECT COUNT(*) FROM page_index_states p JOIN release_cohorts c ON c.identifier = p.cohort_identifier "
            + "WHERE c.cohort_number = 1 AND p.state = 'Indexable' AND p.sitemap_file_name = 'items-cohort-1-1.xml'"));
        Assert.Equal(27, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' AND cohort_identifier IS NOT NULL"));

        foreach (var path in new[] { "/cs2/items/ak-47-redline/", "/cs2/cases/kilowatt-case/", "/cs2/collections/the-kilowatt-collection/" })
        {
            Assert.Equal(1, await CountAsync($"SELECT COUNT(*) FROM page_index_states WHERE url_path = '{path}' AND state = 'Indexable' AND cohort_identifier IS NOT NULL"));
        }
    }

    [Fact]
    public async Task Every_item_container_collection_list_marketplace_and_index_has_a_page_state_in_the_right_state()
    {
        // 37 items (the three case items are the container pages), 3 containers, 2 collections, 2 lists, 4 marketplaces, 2 indexes.
        Assert.Equal(37, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Item'"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Container'"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Collection'"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'ItemList'"));
        Assert.Equal(4, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Marketplace'"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Index'"));

        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM page_index_states WHERE url_path = '/cs2/items/sticker-crown-foil/' AND state = 'NoIndex' AND data_quality_reason IS NOT NULL AND passes_data_quality = 0"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path = '/cs2/items/charm-lil-ava/' AND state = 'Hidden'"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Hidden'"));
        Assert.Equal(3, await CountAsync(
            "SELECT COUNT(*) FROM page_index_states p JOIN items i ON i.identifier = p.entity_identifier AND p.page_type = 'Item' "
            + "WHERE p.state = 'Hidden' AND i.slug IN ('charm-lil-ava', 'charm-lil-cap-gun', 'operation-phoenix-case-key')"));
        Assert.Equal(0, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path NOT LIKE '/%/' OR url_path <> LOWER(url_path)"));
    }

    [Fact]
    public async Task Content_pages_the_redirect_and_the_update_have_their_rows()
    {
        Assert.Equal(6, await CountAsync("SELECT COUNT(*) FROM content_pages"));
        foreach (var path in new[]
        {
            "/learn/how-cs2-skin-prices-work/",
            "/learn/what-is-float-value/",
            "/glossary/float-value/",
            "/methodology/cs2-100/",
            "/cs2/updates/kilowatt-case-release/",
            "/marketplaces/skinport/",
        })
        {
            Assert.Equal(1, await CountAsync($"SELECT COUNT(*) FROM content_pages WHERE url_path = '{path}'"));
        }

        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM content_pages c JOIN indexes m ON m.identifier = c.related_entity_identifier "
            + "WHERE c.url_path = '/methodology/cs2-100/' AND c.related_entity_type = 'Index' AND m.slug = 'cs2-100'"));
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM content_pages c JOIN marketplaces m ON m.identifier = c.related_entity_identifier "
            + "WHERE c.url_path = '/marketplaces/skinport/' AND c.related_entity_type = 'Marketplace' AND m.slug = 'skinport'"));
        Assert.Equal(4, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Content' AND state = 'Indexable' AND cohort_identifier IS NULL"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE page_type = 'Update' AND url_path = '/cs2/updates/kilowatt-case-release/' AND state = 'Indexable'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE url_path = '/marketplaces/skinport/'"));

        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM url_redirects WHERE from_path = '/cs2/items/ak-47-red-line/' AND to_path = '/cs2/items/ak-47-redline/' AND status_code = 301"));
    }

    [Fact]
    public async Task Search_documents_cover_every_page_kind()
    {
        Assert.Equal(54, await CountAsync("SELECT COUNT(*) FROM search_documents"));
        Assert.Equal(37, await CountAsync("SELECT COUNT(*) FROM search_documents WHERE document_type = 'Item'"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM search_documents WHERE document_type = 'Container'"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM search_documents WHERE document_type = 'Collection'"));
        Assert.Equal(4, await CountAsync("SELECT COUNT(*) FROM search_documents WHERE document_type = 'Marketplace'"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM search_documents WHERE document_type = 'Index'"));
        Assert.Equal(6, await CountAsync("SELECT COUNT(*) FROM search_documents WHERE document_type = 'Content'"));
    }

    [Fact]
    public async Task The_game_update_has_its_page_and_three_released_entities()
    {
        Assert.Equal(1, await CountAsync(
            "SELECT COUNT(*) FROM game_updates u JOIN content_pages c ON c.identifier = u.content_page_identifier "
            + "WHERE u.slug = 'kilowatt-case-release' AND u.update_type = 'ContainerRelease' AND u.source_name = 'CatalogueImport' "
            + "AND u.status = 'Published' AND u.index_value_before = 1010.00 AND c.url_path = '/cs2/updates/kilowatt-case-release/' "
            + "AND u.published_at_utc = '2026-12-22 12:00:00'"));
        Assert.Equal(3, await CountAsync("SELECT COUNT(*) FROM game_update_entities"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM game_update_entities WHERE first_observed_price IS NOT NULL AND entity_type = 'Item'"));
    }

    [Fact]
    public async Task The_link_graph_has_the_stated_links_and_measures()
    {
        Assert.Equal(30, await CountAsync("SELECT COUNT(*) FROM internal_links"));
        foreach (var status in new[] { "Hidden", "Redirect", "NotFound" })
        {
            Assert.Equal(1, await CountAsync($"SELECT COUNT(*) FROM internal_links WHERE target_status = '{status}'"));
        }

        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM link_graph_reports WHERE report_date = '2026-12-31' AND passes_check = 1"));
        Assert.Equal(32, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' AND inbound_link_count = 2"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' AND click_depth = 5"));
        Assert.Equal(30, await CountAsync("SELECT COUNT(*) FROM page_index_states WHERE state = 'Indexable' AND inbound_link_count = 8 AND click_depth = 2"));
    }

    [Fact]
    public async Task Crawler_statistics_checks_posts_runs_and_connector_health_are_present()
    {
        Assert.Equal(28, await CountAsync("SELECT COUNT(*) FROM crawler_hits_daily WHERE page_type = 'Item' AND crawler_name IN ('Googlebot', 'Bingbot') AND status_code IN (200, 404)"));
        Assert.Equal(7, await CountAsync("SELECT COUNT(DISTINCT hit_date) FROM crawler_hits_daily"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM indexation_checks i JOIN release_cohorts c ON c.identifier = i.cohort_identifier WHERE c.cohort_number = 1 AND i.source_name = 'UrlInspection' AND i.decision = 'Hold'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM distribution_posts WHERE state = 'Sent'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM distribution_posts WHERE state = 'Held' AND approval_state = 'Pending'"));
        Assert.Equal(1, await CountAsync("SELECT COUNT(*) FROM distribution_posts WHERE state = 'Failed'"));
        Assert.Equal(2, await CountAsync("SELECT COUNT(*) FROM job_runs"));
        Assert.Equal(4, await CountAsync("SELECT COUNT(*) FROM connector_health h JOIN marketplaces m ON m.connector_name = h.connector_name"));
    }
}
