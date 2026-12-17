using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class LaunchSiteOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "application_log",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    logged_at_utc = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    level = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    category = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    message = table.Column<string>(type: "text", nullable: false),
                    exception_text = table.Column<string>(type: "text", nullable: true),
                    trace_identifier = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    job_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    connector_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    job_run_identifier = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_application_log", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cache_invalidation_events",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    tag = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    purges_edge = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    edge_purged_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cache_invalidation_events", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "connector_health",
                columns: table => new
                {
                    connector_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    last_attempt_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_success_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_status_code = table.Column<short>(type: "smallint", nullable: true),
                    consecutive_failure_count = table.Column<int>(type: "int", nullable: false),
                    last_error = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    last_fetched_count = table.Column<int>(type: "int", nullable: false),
                    last_matched_count = table.Column<int>(type: "int", nullable: false),
                    last_unmatched_count = table.Column<int>(type: "int", nullable: false),
                    last_changed_count = table.Column<int>(type: "int", nullable: false),
                    last_rejected_count = table.Column<int>(type: "int", nullable: false),
                    circuit_state = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    resume_cursor = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_connector_health", x => x.connector_name);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "content_pages",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    content_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    url_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    title = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "varchar(320)", maxLength: 320, nullable: false),
                    author_slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true),
                    game_identifier = table.Column<short>(type: "smallint", nullable: true),
                    related_entity_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true),
                    related_entity_identifier = table.Column<int>(type: "int", nullable: true),
                    published_on = table.Column<DateOnly>(type: "date", nullable: true),
                    updated_on = table.Column<DateOnly>(type: "date", nullable: false),
                    is_draft = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    content_hash = table.Column<string>(type: "char(64)", nullable: false, collation: "utf8mb4_0900_bin")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_content_pages", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_content_pages_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "crawler_hits_daily",
                columns: table => new
                {
                    hit_date = table.Column<DateOnly>(type: "date", nullable: false),
                    crawler_name = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: false),
                    page_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    status_code = table.Column<short>(type: "smallint", nullable: false),
                    request_count = table.Column<int>(type: "int", nullable: false),
                    median_response_milliseconds = table.Column<int>(type: "int", nullable: false),
                    percentile_95_response_milliseconds = table.Column<int>(type: "int", nullable: false),
                    response_bytes = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_crawler_hits_daily", x => new { x.hit_date, x.crawler_name, x.page_type, x.status_code });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "distribution_posts",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    post_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    channel_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    text = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    image_file_name = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    alternative_text = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    target_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    related_entity_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true),
                    related_entity_identifier = table.Column<int>(type: "int", nullable: true),
                    scheduled_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    state = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    approval_state = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    hold_reason = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    approved_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    external_post_identifier = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    attempt_count = table.Column<sbyte>(type: "tinyint", nullable: false),
                    sent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_error = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    deduplication_key = table.Column<string>(type: "varchar(190)", maxLength: 190, nullable: false, collation: "utf8mb4_0900_bin")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_distribution_posts", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "job_runs",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    job_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    started_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    finished_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    processed_count = table.Column<int>(type: "int", nullable: false),
                    failed_count = table.Column<int>(type: "int", nullable: false),
                    summary = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    error_text = table.Column<string>(type: "text", nullable: true),
                    host_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_runs", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "job_state",
                columns: table => new
                {
                    job_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    saved_state = table.Column<string>(type: "text", nullable: true),
                    has_pending_work = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    current_run_started_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_completed_run_started_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_completed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_step_started_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_step_finished_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    remaining_count = table.Column<int>(type: "int", nullable: true),
                    consecutive_failure_count = table.Column<int>(type: "int", nullable: false),
                    last_summary = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_job_state", x => x.job_name);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "link_graph_reports",
                columns: table => new
                {
                    report_date = table.Column<DateOnly>(type: "date", nullable: false),
                    crawled_page_count = table.Column<int>(type: "int", nullable: false),
                    indexable_page_count = table.Column<int>(type: "int", nullable: false),
                    pages_below_minimum_inbound_links_count = table.Column<int>(type: "int", nullable: false),
                    pages_beyond_maximum_click_depth_count = table.Column<int>(type: "int", nullable: false),
                    links_to_hidden_pages_count = table.Column<int>(type: "int", nullable: false),
                    links_to_redirects_count = table.Column<int>(type: "int", nullable: false),
                    links_to_missing_pages_count = table.Column<int>(type: "int", nullable: false),
                    unlinked_sitemap_url_count = table.Column<int>(type: "int", nullable: false),
                    passes_check = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    calculated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_link_graph_reports", x => x.report_date);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "operational_flags",
                columns: table => new
                {
                    flag_name = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    is_set = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    updated_by = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operational_flags", x => x.flag_name);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "release_cohorts",
                columns: table => new
                {
                    identifier = table.Column<short>(type: "smallint", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    cohort_number = table.Column<short>(type: "smallint", nullable: false),
                    size_limit = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    opened_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    page_count = table.Column<int>(type: "int", nullable: false),
                    indexed_page_count = table.Column<int>(type: "int", nullable: false),
                    indexed_share = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    share_checked_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_release_cohorts", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "search_documents",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    document_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    entity_identifier = table.Column<int>(type: "int", nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: true),
                    title = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    search_text = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    url_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    image_file_name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true),
                    popularity_score = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_search_documents", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_search_documents_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "game_updates",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    update_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source_key = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false, collation: "utf8mb4_0900_bin"),
                    source_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    title = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    slug = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false, collation: "utf8mb4_0900_bin"),
                    published_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    ends_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    detected_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    event_mode_started_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    event_mode_ended_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    content_page_identifier = table.Column<int>(type: "int", nullable: true),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    index_value_before = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_updates", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_game_updates_content_page_identifier",
                        column: x => x.content_page_identifier,
                        principalTable: "content_pages",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_game_updates_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "indexation_checks",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    cohort_identifier = table.Column<short>(type: "smallint", nullable: false),
                    check_date = table.Column<DateOnly>(type: "date", nullable: false),
                    source_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    submitted_page_count = table.Column<int>(type: "int", nullable: false),
                    indexed_page_count = table.Column<int>(type: "int", nullable: false),
                    crawled_not_indexed_page_count = table.Column<int>(type: "int", nullable: false),
                    discovered_not_indexed_page_count = table.Column<int>(type: "int", nullable: false),
                    indexed_share = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    crawled_not_indexed_share = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: false),
                    spot_check_page_count = table.Column<int>(type: "int", nullable: true),
                    spot_check_indexed_page_count = table.Column<int>(type: "int", nullable: true),
                    cohort_age_days = table.Column<int>(type: "int", nullable: false),
                    crawler_error_share = table.Column<decimal>(type: "decimal(5,4)", precision: 5, scale: 4, nullable: true),
                    median_crawler_response_milliseconds = table.Column<int>(type: "int", nullable: true),
                    passes_link_graph_check = table.Column<bool>(type: "tinyint(1)", nullable: true),
                    passes_core_web_vitals = table.Column<bool>(type: "tinyint(1)", nullable: true),
                    passes_search_engine_update_check = table.Column<bool>(type: "tinyint(1)", nullable: true),
                    passes_all_checks = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    decision = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    note = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_indexation_checks", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_indexation_checks_cohort_identifier",
                        column: x => x.cohort_identifier,
                        principalTable: "release_cohorts",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "game_update_entities",
                columns: table => new
                {
                    game_update_identifier = table.Column<int>(type: "int", nullable: false),
                    entity_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    entity_identifier = table.Column<int>(type: "int", nullable: false),
                    first_observed_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    first_observed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_update_entities", x => new { x.game_update_identifier, x.entity_type, x.entity_identifier });
                    table.ForeignKey(
                        name: "fk_game_update_entities_game_update_identifier",
                        column: x => x.game_update_identifier,
                        principalTable: "game_updates",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "page_index_states",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    page_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: true),
                    entity_identifier = table.Column<int>(type: "int", nullable: true),
                    url_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    state = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    passes_data_quality = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    data_quality_reason = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true),
                    release_priority = table.Column<int>(type: "int", nullable: false),
                    demand_score = table.Column<decimal>(type: "decimal(7,6)", precision: 7, scale: 6, nullable: true),
                    demand_score_calculated_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    game_update_identifier = table.Column<int>(type: "int", nullable: true),
                    cohort_identifier = table.Column<short>(type: "smallint", nullable: true),
                    released_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    sitemap_file_name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true),
                    content_changed_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    index_now_submitted_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    search_engine_coverage_state = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    search_engine_is_indexed = table.Column<bool>(type: "tinyint(1)", nullable: true),
                    search_engine_checked_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    search_engine_first_indexed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    search_impressions_last_90_days = table.Column<int>(type: "int", nullable: true),
                    search_impressions_last_180_days = table.Column<int>(type: "int", nullable: true),
                    search_clicks_last_180_days = table.Column<int>(type: "int", nullable: true),
                    search_performance_imported_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    inbound_link_count = table.Column<int>(type: "int", nullable: true),
                    click_depth = table.Column<sbyte>(type: "tinyint", nullable: true),
                    links_checked_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_crawled_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    data_quality_failed_since_date = table.Column<DateOnly>(type: "date", nullable: true),
                    pruned_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    prune_reason = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_page_index_states", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_page_index_states_cohort_identifier",
                        column: x => x.cohort_identifier,
                        principalTable: "release_cohorts",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_page_index_states_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_page_index_states_game_update_identifier",
                        column: x => x.game_update_identifier,
                        principalTable: "game_updates",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "internal_links",
                columns: table => new
                {
                    source_page_identifier = table.Column<int>(type: "int", nullable: false),
                    target_url_path = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: false, collation: "utf8mb4_0900_bin"),
                    target_page_identifier = table.Column<int>(type: "int", nullable: true),
                    target_status = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    link_count = table.Column<short>(type: "smallint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_internal_links", x => new { x.source_page_identifier, x.target_url_path });
                    table.ForeignKey(
                        name: "fk_internal_links_source_page_identifier",
                        column: x => x.source_page_identifier,
                        principalTable: "page_index_states",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_internal_links_target_page_identifier",
                        column: x => x.target_page_identifier,
                        principalTable: "page_index_states",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "operational_flags",
                columns: new[] { "flag_name", "is_set", "updated_at_utc", "updated_by" },
                values: new object[] { "DistributionPaused", false, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), "Migration" });

            migrationBuilder.InsertData(
                table: "release_cohorts",
                columns: new[] { "identifier", "cohort_number", "created_at_utc", "indexed_page_count", "indexed_share", "opened_at_utc", "page_count", "share_checked_at_utc", "size_limit", "status" },
                values: new object[,]
                {
                    { (short)1, (short)1, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 300, "Planned" },
                    { (short)2, (short)2, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 1500, "Planned" },
                    { (short)3, (short)3, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 5000, "Planned" },
                    { (short)4, (short)4, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 10000, "Planned" },
                    { (short)5, (short)5, new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Utc), 0, 0m, null, 0, null, 20000, "Planned" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_application_log_logged_at_utc",
                table: "application_log",
                column: "logged_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_content_pages_game_identifier",
                table: "content_pages",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_content_pages_source_path",
                table: "content_pages",
                column: "source_path",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_content_pages_url_path",
                table: "content_pages",
                column: "url_path",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_distribution_posts_channel_name_sent_at_utc",
                table: "distribution_posts",
                columns: new[] { "channel_name", "sent_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_distribution_posts_state_scheduled_at_utc",
                table: "distribution_posts",
                columns: new[] { "state", "scheduled_at_utc" });

            migrationBuilder.CreateIndex(
                name: "uq_distribution_posts_deduplication_key",
                table: "distribution_posts",
                column: "deduplication_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_game_update_entities_entity_type_entity_identifier",
                table: "game_update_entities",
                columns: new[] { "entity_type", "entity_identifier" });

            migrationBuilder.CreateIndex(
                name: "ix_game_updates_content_page_identifier",
                table: "game_updates",
                column: "content_page_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_game_updates_game_identifier_published_at_utc",
                table: "game_updates",
                columns: new[] { "game_identifier", "published_at_utc" });

            migrationBuilder.CreateIndex(
                name: "uq_game_updates_game_identifier_slug",
                table: "game_updates",
                columns: new[] { "game_identifier", "slug" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_game_updates_game_identifier_source_name_source_key",
                table: "game_updates",
                columns: new[] { "game_identifier", "source_name", "source_key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_indexation_checks_cohort_identifier_check_date",
                table: "indexation_checks",
                columns: new[] { "cohort_identifier", "check_date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_internal_links_target_page_identifier",
                table: "internal_links",
                column: "target_page_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_job_runs_job_name_started_at_utc",
                table: "job_runs",
                columns: new[] { "job_name", "started_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_page_index_states_cohort_identifier_search_engine_is_indexed",
                table: "page_index_states",
                columns: new[] { "cohort_identifier", "search_engine_is_indexed" });

            migrationBuilder.CreateIndex(
                name: "ix_page_index_states_game_identifier",
                table: "page_index_states",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_page_index_states_game_update_identifier",
                table: "page_index_states",
                column: "game_update_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_page_index_states_page_type_entity_identifier",
                table: "page_index_states",
                columns: new[] { "page_type", "entity_identifier" });

            migrationBuilder.CreateIndex(
                name: "ix_page_index_states_state_sitemap_file_name",
                table: "page_index_states",
                columns: new[] { "state", "sitemap_file_name" });

            migrationBuilder.CreateIndex(
                name: "uq_page_index_states_url_path",
                table: "page_index_states",
                column: "url_path",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_release_cohorts_cohort_number",
                table: "release_cohorts",
                column: "cohort_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_search_documents_game_identifier",
                table: "search_documents",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_search_documents_title",
                table: "search_documents",
                column: "title");

            migrationBuilder.CreateIndex(
                name: "uq_search_documents_document_type_entity_identifier",
                table: "search_documents",
                columns: new[] { "document_type", "entity_identifier" },
                unique: true);

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match columns get their collation here
            // (data model section 6; the same pattern as LaunchCatalogue and LaunchMarketData).
            migrationBuilder.Sql("ALTER TABLE `page_index_states` MODIFY `url_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `search_documents` MODIFY `url_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `content_pages` MODIFY `source_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `url_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `content_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `game_updates` MODIFY `source_key` varchar(100) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `slug` varchar(80) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `internal_links` MODIFY `target_url_path` varchar(255) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `distribution_posts` MODIFY `deduplication_key` varchar(190) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");

            // The ngram parser makes the title and search text searchable by fragment (TECH-10).
            migrationBuilder.Sql("ALTER TABLE search_documents ADD FULLTEXT INDEX ft_search_documents_title_search_text (title, search_text) WITH PARSER ngram;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE search_documents DROP INDEX ft_search_documents_title_search_text;");

            migrationBuilder.DropTable(
                name: "application_log");

            migrationBuilder.DropTable(
                name: "cache_invalidation_events");

            migrationBuilder.DropTable(
                name: "connector_health");

            migrationBuilder.DropTable(
                name: "crawler_hits_daily");

            migrationBuilder.DropTable(
                name: "distribution_posts");

            migrationBuilder.DropTable(
                name: "game_update_entities");

            migrationBuilder.DropTable(
                name: "indexation_checks");

            migrationBuilder.DropTable(
                name: "internal_links");

            migrationBuilder.DropTable(
                name: "job_runs");

            migrationBuilder.DropTable(
                name: "job_state");

            migrationBuilder.DropTable(
                name: "link_graph_reports");

            migrationBuilder.DropTable(
                name: "operational_flags");

            migrationBuilder.DropTable(
                name: "search_documents");

            migrationBuilder.DropTable(
                name: "page_index_states");

            migrationBuilder.DropTable(
                name: "release_cohorts");

            migrationBuilder.DropTable(
                name: "game_updates");

            migrationBuilder.DropTable(
                name: "content_pages");
        }
    }
}
