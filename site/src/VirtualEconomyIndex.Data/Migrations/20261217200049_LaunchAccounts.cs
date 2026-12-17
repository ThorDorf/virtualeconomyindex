using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class LaunchAccounts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "account_deletions",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    deleted_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    reason = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_account_deletions", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "affiliate_clicks",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    clicked_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: false),
                    variant_identifier = table.Column<int>(type: "int", nullable: true),
                    page_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    placement = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    is_affiliate_link = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    address_hash = table.Column<string>(type: "char(64)", nullable: false, collation: "utf8mb4_0900_bin"),
                    country_code = table.Column<string>(type: "char(2)", nullable: true),
                    device_class = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_affiliate_clicks", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_affiliate_clicks_marketplace_identifier",
                        column: x => x.marketplace_identifier,
                        principalTable: "marketplaces",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_affiliate_clicks_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "billing_webhook_events",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    provider_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    provider_event_identifier = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    event_type = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    payload = table.Column<string>(type: "json", nullable: false),
                    processed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    processing_error = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_billing_webhook_events", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    name = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_roles", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    display_name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    preferred_currency_code = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    last_signed_in_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    marketing_consent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    time_zone_name = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    quiet_hours_start_local = table.Column<TimeSpan>(type: "time", nullable: true),
                    quiet_hours_end_local = table.Column<TimeSpan>(type: "time", nullable: true),
                    inactivity_warning_sent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_name = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    password_hash = table.Column<string>(type: "longtext", nullable: true),
                    security_stamp = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true),
                    phone_number = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    lockout_end_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    access_failed_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "role_claims",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    role_identifier = table.Column<long>(type: "bigint", nullable: false),
                    claim_type = table.Column<string>(type: "longtext", nullable: true),
                    claim_value = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_role_claims", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_role_claims_role_identifier",
                        column: x => x.role_identifier,
                        principalTable: "roles",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "alerts",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    variant_identifier = table.Column<int>(type: "int", nullable: true),
                    index_identifier = table.Column<short>(type: "smallint", nullable: true),
                    price_basis = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false, defaultValue: "ReferencePrice"),
                    marketplace_identifier = table.Column<short>(type: "smallint", nullable: true),
                    condition_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    threshold_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    window_key = table.Column<string>(type: "varchar(8)", maxLength: 8, nullable: true),
                    is_repeating = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    cooldown_minutes = table.Column<int>(type: "int", nullable: false, defaultValue: 1440),
                    is_enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    state = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    pause_reason = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true),
                    is_armed = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    cooldown_ends_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_triggered_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_observed_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    trigger_count = table.Column<int>(type: "int", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alerts", x => x.identifier);
                    table.CheckConstraint("ck_alerts_exactly_one_target", "(variant_identifier IS NULL) <> (index_identifier IS NULL)");
                    table.ForeignKey(
                        name: "fk_alerts_index_identifier",
                        column: x => x.index_identifier,
                        principalTable: "indexes",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_alerts_marketplace_identifier",
                        column: x => x.marketplace_identifier,
                        principalTable: "marketplaces",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_alerts_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_alerts_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "api_keys",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    key_prefix = table.Column<string>(type: "char(12)", nullable: false),
                    key_hash = table.Column<string>(type: "char(64)", nullable: false, collation: "utf8mb4_0900_bin"),
                    tier_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    last_used_on = table.Column<DateOnly>(type: "date", nullable: true),
                    revoked_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_api_keys", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_api_keys_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "export_usage_counters",
                columns: table => new
                {
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    usage_date = table.Column<DateOnly>(type: "date", nullable: false),
                    csv_export_count = table.Column<int>(type: "int", nullable: false),
                    bulk_export_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_export_usage_counters", x => new { x.user_identifier, x.usage_date });
                    table.ForeignKey(
                        name: "fk_export_usage_counters_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "magic_link_tokens",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: true),
                    token_hash = table.Column<string>(type: "char(64)", nullable: false, collation: "utf8mb4_0900_bin"),
                    expires_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    consumed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_magic_link_tokens", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_magic_link_tokens_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "notification_channels",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    channel_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    address = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    is_verified = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    is_enabled = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    verified_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    verification_token_hash = table.Column<string>(type: "char(64)", nullable: true, collation: "utf8mb4_0900_bin"),
                    verification_expires_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    consecutive_failure_count = table.Column<sbyte>(type: "tinyint", nullable: false),
                    disabled_reason = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_channels", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_notification_channels_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "notification_outbox",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: true),
                    channel_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    recipient_address = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: false),
                    template_name = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    payload = table.Column<string>(type: "json", nullable: false),
                    deduplication_key = table.Column<string>(type: "varchar(190)", maxLength: 190, nullable: false, collation: "utf8mb4_0900_bin"),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    attempt_count = table.Column<sbyte>(type: "tinyint", nullable: false),
                    next_attempt_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    sent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_error = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_outbox", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_notification_outbox_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "notification_throttle_counters",
                columns: table => new
                {
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    channel_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    usage_date = table.Column<DateOnly>(type: "date", nullable: false),
                    sent_count = table.Column<int>(type: "int", nullable: false),
                    suppressed_count = table.Column<int>(type: "int", nullable: false),
                    summary_sent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_throttle_counters", x => new { x.user_identifier, x.channel_type, x.usage_date });
                    table.ForeignKey(
                        name: "fk_notification_throttle_counters_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "subscriptions",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: true),
                    provider_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    provider_customer_identifier = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    provider_subscription_identifier = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    plan_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    billing_period = table.Column<string>(type: "varchar(16)", maxLength: 16, nullable: false),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    currency_code = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    current_period_ends_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    cancels_at_period_end = table.Column<bool>(type: "tinyint(1)", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subscriptions", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_subscriptions_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_claims",
                columns: table => new
                {
                    identifier = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    claim_type = table.Column<string>(type: "longtext", nullable: true),
                    claim_value = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_claims", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_user_claims_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_external_logins",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    provider_key = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    provider_avatar_url = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true),
                    provider_display_name = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: true),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_external_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_user_external_logins_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_roles",
                columns: table => new
                {
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    role_identifier = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_roles", x => new { x.user_identifier, x.role_identifier });
                    table.ForeignKey(
                        name: "fk_user_roles_role_identifier",
                        column: x => x.role_identifier,
                        principalTable: "roles",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "user_tokens",
                columns: table => new
                {
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    login_provider = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    name = table.Column<string>(type: "varchar(128)", maxLength: 128, nullable: false),
                    value = table.Column<string>(type: "longtext", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_tokens", x => new { x.user_identifier, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_user_tokens_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "watchlists",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    is_default = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_watchlists", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_watchlists_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "api_usage_counters",
                columns: table => new
                {
                    api_key_identifier = table.Column<long>(type: "bigint", nullable: false),
                    usage_date = table.Column<DateOnly>(type: "date", nullable: false),
                    request_count = table.Column<long>(type: "bigint", nullable: false),
                    rejected_count = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_api_usage_counters", x => new { x.api_key_identifier, x.usage_date });
                    table.ForeignKey(
                        name: "fk_api_usage_counters_api_key_identifier",
                        column: x => x.api_key_identifier,
                        principalTable: "api_keys",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "alert_notification_channels",
                columns: table => new
                {
                    alert_identifier = table.Column<long>(type: "bigint", nullable: false),
                    notification_channel_identifier = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_notification_channels", x => new { x.alert_identifier, x.notification_channel_identifier });
                    table.ForeignKey(
                        name: "fk_alert_notification_channels_alert_identifier",
                        column: x => x.alert_identifier,
                        principalTable: "alerts",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_alert_notification_channels_notification_channel_identifier",
                        column: x => x.notification_channel_identifier,
                        principalTable: "notification_channels",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "newsletter_subscriptions",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    normalized_email = table.Column<string>(type: "varchar(256)", maxLength: 256, nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: true),
                    list_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    notification_channel_identifier = table.Column<long>(type: "bigint", nullable: true),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    consent_text_version = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    confirmation_token_hash = table.Column<string>(type: "char(64)", nullable: true, collation: "utf8mb4_0900_bin"),
                    confirmation_sent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    confirmed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    unsubscribed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    unsubscribe_token_hash = table.Column<string>(type: "char(64)", nullable: false, collation: "utf8mb4_0900_bin"),
                    last_clicked_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    re_engagement_email_count = table.Column<sbyte>(type: "tinyint", nullable: false, defaultValue: (sbyte)0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_newsletter_subscriptions", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_newsletter_subscriptions_notification_channel_identifier",
                        column: x => x.notification_channel_identifier,
                        principalTable: "notification_channels",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_newsletter_subscriptions_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "alert_events",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    alert_identifier = table.Column<long>(type: "bigint", nullable: false),
                    trigger_bucket_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    observed_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    notification_outbox_identifier = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_events", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_alert_events_alert_identifier",
                        column: x => x.alert_identifier,
                        principalTable: "alerts",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_alert_events_notification_outbox_identifier",
                        column: x => x.notification_outbox_identifier,
                        principalTable: "notification_outbox",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "entitlements",
                columns: table => new
                {
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    plan_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    source_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    subscription_identifier = table.Column<long>(type: "bigint", nullable: true),
                    valid_until_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    updated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_entitlements", x => x.user_identifier);
                    table.ForeignKey(
                        name: "fk_entitlements_subscription_identifier",
                        column: x => x.subscription_identifier,
                        principalTable: "subscriptions",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_entitlements_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "watchlist_items",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    watchlist_identifier = table.Column<long>(type: "bigint", nullable: false),
                    item_identifier = table.Column<int>(type: "int", nullable: true),
                    variant_identifier = table.Column<int>(type: "int", nullable: true),
                    index_identifier = table.Column<short>(type: "smallint", nullable: true),
                    added_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    value_when_added = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    note = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_watchlist_items", x => x.identifier);
                    table.CheckConstraint("ck_watchlist_items_exactly_one_target", "((item_identifier IS NOT NULL) + (variant_identifier IS NOT NULL) + (index_identifier IS NOT NULL)) = 1");
                    table.ForeignKey(
                        name: "fk_watchlist_items_index_identifier",
                        column: x => x.index_identifier,
                        principalTable: "indexes",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_watchlist_items_item_identifier",
                        column: x => x.item_identifier,
                        principalTable: "items",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_watchlist_items_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_watchlist_items_watchlist_identifier",
                        column: x => x.watchlist_identifier,
                        principalTable: "watchlists",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "inventory_imports",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    steam_identifier = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false),
                    game_identifier = table.Column<short>(type: "smallint", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: true),
                    portfolio_identifier = table.Column<long>(type: "bigint", nullable: true),
                    result_token = table.Column<string>(type: "char(22)", nullable: false, collation: "utf8mb4_0900_bin"),
                    status = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    requested_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    completed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    item_count = table.Column<int>(type: "int", nullable: true),
                    priced_item_count = table.Column<int>(type: "int", nullable: true),
                    unpriced_item_count = table.Column<int>(type: "int", nullable: true),
                    total_value = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: true),
                    result = table.Column<string>(type: "json", nullable: true),
                    requester_address_hash = table.Column<string>(type: "char(64)", nullable: true, collation: "utf8mb4_0900_bin"),
                    expires_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_imports", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_inventory_imports_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_inventory_imports_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "portfolios",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    user_identifier = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false),
                    display_currency_code = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false),
                    steam_identifier = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: true),
                    game_identifier = table.Column<short>(type: "smallint", nullable: true),
                    last_inventory_import_identifier = table.Column<long>(type: "bigint", nullable: true),
                    last_import_requested_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    is_share_enabled = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    share_token = table.Column<string>(type: "char(22)", nullable: true, collation: "utf8mb4_0900_bin"),
                    is_steam_name_shown = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    share_card_snapshot = table.Column<string>(type: "json", nullable: true),
                    share_card_created_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_portfolios", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_portfolios_game_identifier",
                        column: x => x.game_identifier,
                        principalTable: "games",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_portfolios_last_inventory_import_identifier",
                        column: x => x.last_inventory_import_identifier,
                        principalTable: "inventory_imports",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "fk_portfolios_user_identifier",
                        column: x => x.user_identifier,
                        principalTable: "users",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "portfolio_holdings",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    portfolio_identifier = table.Column<long>(type: "bigint", nullable: false),
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    purchase_price = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    purchased_on = table.Column<DateOnly>(type: "date", nullable: true),
                    source_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    note = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_portfolio_holdings", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_portfolio_holdings_portfolio_identifier",
                        column: x => x.portfolio_identifier,
                        principalTable: "portfolios",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_portfolio_holdings_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "portfolio_valuation_daily",
                columns: table => new
                {
                    portfolio_identifier = table.Column<long>(type: "bigint", nullable: false),
                    valuation_date = table.Column<DateOnly>(type: "date", nullable: false),
                    total_value = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: false),
                    total_cost = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: true),
                    holding_count = table.Column<int>(type: "int", nullable: false),
                    priced_holding_count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_portfolio_valuation_daily", x => new { x.portfolio_identifier, x.valuation_date });
                    table.ForeignKey(
                        name: "fk_portfolio_valuation_daily_portfolio_identifier",
                        column: x => x.portfolio_identifier,
                        principalTable: "portfolios",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_account_deletions_deleted_at_utc",
                table: "account_deletions",
                column: "deleted_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_account_deletions_user_identifier",
                table: "account_deletions",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_affiliate_clicks_clicked_at_utc_country_code_device_class",
                table: "affiliate_clicks",
                columns: new[] { "clicked_at_utc", "country_code", "device_class" });

            migrationBuilder.CreateIndex(
                name: "ix_affiliate_clicks_marketplace_identifier_clicked_at_utc",
                table: "affiliate_clicks",
                columns: new[] { "marketplace_identifier", "clicked_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_affiliate_clicks_variant_identifier",
                table: "affiliate_clicks",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_alert_events_notification_outbox_identifier",
                table: "alert_events",
                column: "notification_outbox_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_alert_events_alert_identifier_trigger_bucket_utc",
                table: "alert_events",
                columns: new[] { "alert_identifier", "trigger_bucket_utc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_alert_notification_channels_notification_channel_identifier",
                table: "alert_notification_channels",
                column: "notification_channel_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_alerts_index_identifier",
                table: "alerts",
                column: "index_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_alerts_is_enabled_variant_identifier",
                table: "alerts",
                columns: new[] { "is_enabled", "variant_identifier" });

            migrationBuilder.CreateIndex(
                name: "ix_alerts_marketplace_identifier",
                table: "alerts",
                column: "marketplace_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_alerts_user_identifier",
                table: "alerts",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_alerts_variant_identifier",
                table: "alerts",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_api_keys_user_identifier",
                table: "api_keys",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_api_keys_key_hash",
                table: "api_keys",
                column: "key_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_billing_webhook_events_provider_event",
                table: "billing_webhook_events",
                columns: new[] { "provider_name", "provider_event_identifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_entitlements_subscription_identifier",
                table: "entitlements",
                column: "subscription_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_imports_expires_at_utc",
                table: "inventory_imports",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_imports_game_identifier",
                table: "inventory_imports",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_imports_portfolio_identifier",
                table: "inventory_imports",
                column: "portfolio_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_inventory_imports_status_requested_at_utc",
                table: "inventory_imports",
                columns: new[] { "status", "requested_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_imports_steam_game_requested",
                table: "inventory_imports",
                columns: new[] { "steam_identifier", "game_identifier", "requested_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_inventory_imports_user_identifier",
                table: "inventory_imports",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_inventory_imports_result_token",
                table: "inventory_imports",
                column: "result_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_magic_link_tokens_expires_at_utc",
                table: "magic_link_tokens",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "ix_magic_link_tokens_user_identifier",
                table: "magic_link_tokens",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_magic_link_tokens_token_hash",
                table: "magic_link_tokens",
                column: "token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_newsletter_subscriptions_list_name_status",
                table: "newsletter_subscriptions",
                columns: new[] { "list_name", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_newsletter_subscriptions_notification_channel_identifier",
                table: "newsletter_subscriptions",
                column: "notification_channel_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_newsletter_subscriptions_user_identifier",
                table: "newsletter_subscriptions",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_newsletter_subscriptions_confirmation_token_hash",
                table: "newsletter_subscriptions",
                column: "confirmation_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_newsletter_subscriptions_normalized_email_list_name",
                table: "newsletter_subscriptions",
                columns: new[] { "normalized_email", "list_name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_newsletter_subscriptions_unsubscribe_token_hash",
                table: "newsletter_subscriptions",
                column: "unsubscribe_token_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_notification_channels_user_identifier",
                table: "notification_channels",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_status_next_attempt_at_utc",
                table: "notification_outbox",
                columns: new[] { "status", "next_attempt_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_notification_outbox_user_identifier",
                table: "notification_outbox",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_notification_outbox_deduplication_key",
                table: "notification_outbox",
                column: "deduplication_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_holdings_portfolio_identifier",
                table: "portfolio_holdings",
                column: "portfolio_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_portfolio_holdings_variant_identifier",
                table: "portfolio_holdings",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_game_identifier",
                table: "portfolios",
                column: "game_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_last_inventory_import_identifier",
                table: "portfolios",
                column: "last_inventory_import_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_steam_identifier",
                table: "portfolios",
                column: "steam_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_portfolios_user_identifier",
                table: "portfolios",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_portfolios_share_token",
                table: "portfolios",
                column: "share_token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_role_claims_role_identifier",
                table: "role_claims",
                column: "role_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_roles_normalized_name",
                table: "roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_subscriptions_user_identifier",
                table: "subscriptions",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_subscriptions_provider_name_provider_subscription_identifier",
                table: "subscriptions",
                columns: new[] { "provider_name", "provider_subscription_identifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_claims_user_identifier",
                table: "user_claims",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_user_external_logins_user_identifier",
                table: "user_external_logins",
                column: "user_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_identifier",
                table: "user_roles",
                column: "role_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_users_normalized_email",
                table: "users",
                column: "normalized_email");

            migrationBuilder.CreateIndex(
                name: "uq_users_normalized_user_name",
                table: "users",
                column: "normalized_user_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_items_index_identifier",
                table: "watchlist_items",
                column: "index_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_items_item_identifier",
                table: "watchlist_items",
                column: "item_identifier");

            migrationBuilder.CreateIndex(
                name: "ix_watchlist_items_variant_identifier",
                table: "watchlist_items",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_watchlist_items_watchlist_identifier_index_identifier",
                table: "watchlist_items",
                columns: new[] { "watchlist_identifier", "index_identifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_watchlist_items_watchlist_identifier_item_identifier",
                table: "watchlist_items",
                columns: new[] { "watchlist_identifier", "item_identifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_watchlist_items_watchlist_identifier_variant_identifier",
                table: "watchlist_items",
                columns: new[] { "watchlist_identifier", "variant_identifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_watchlists_user_identifier",
                table: "watchlists",
                column: "user_identifier");

            migrationBuilder.AddForeignKey(
                name: "fk_inventory_imports_portfolio_identifier",
                table: "inventory_imports",
                column: "portfolio_identifier",
                principalTable: "portfolios",
                principalColumn: "identifier",
                onDelete: ReferentialAction.Cascade);

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match columns get their collation here
            // (data model section 6; the same pattern as LaunchCatalogue, LaunchMarketData and LaunchSiteOperations).
            migrationBuilder.Sql("ALTER TABLE `affiliate_clicks` MODIFY `address_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `api_keys` MODIFY `key_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `magic_link_tokens` MODIFY `token_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `notification_channels` MODIFY `verification_token_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL;");
            migrationBuilder.Sql("ALTER TABLE `notification_outbox` MODIFY `deduplication_key` varchar(190) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `newsletter_subscriptions` MODIFY `confirmation_token_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL, MODIFY `unsubscribe_token_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `inventory_imports` MODIFY `result_token` char(22) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `requester_address_hash` char(64) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL;");
            migrationBuilder.Sql("ALTER TABLE `portfolios` MODIFY `share_token` char(22) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_inventory_imports_user_identifier",
                table: "inventory_imports");

            migrationBuilder.DropForeignKey(
                name: "fk_portfolios_user_identifier",
                table: "portfolios");

            migrationBuilder.DropForeignKey(
                name: "fk_inventory_imports_portfolio_identifier",
                table: "inventory_imports");

            migrationBuilder.DropTable(
                name: "account_deletions");

            migrationBuilder.DropTable(
                name: "affiliate_clicks");

            migrationBuilder.DropTable(
                name: "alert_events");

            migrationBuilder.DropTable(
                name: "alert_notification_channels");

            migrationBuilder.DropTable(
                name: "api_usage_counters");

            migrationBuilder.DropTable(
                name: "billing_webhook_events");

            migrationBuilder.DropTable(
                name: "entitlements");

            migrationBuilder.DropTable(
                name: "export_usage_counters");

            migrationBuilder.DropTable(
                name: "magic_link_tokens");

            migrationBuilder.DropTable(
                name: "newsletter_subscriptions");

            migrationBuilder.DropTable(
                name: "notification_throttle_counters");

            migrationBuilder.DropTable(
                name: "portfolio_holdings");

            migrationBuilder.DropTable(
                name: "portfolio_valuation_daily");

            migrationBuilder.DropTable(
                name: "role_claims");

            migrationBuilder.DropTable(
                name: "user_claims");

            migrationBuilder.DropTable(
                name: "user_external_logins");

            migrationBuilder.DropTable(
                name: "user_roles");

            migrationBuilder.DropTable(
                name: "user_tokens");

            migrationBuilder.DropTable(
                name: "watchlist_items");

            migrationBuilder.DropTable(
                name: "notification_outbox");

            migrationBuilder.DropTable(
                name: "alerts");

            migrationBuilder.DropTable(
                name: "api_keys");

            migrationBuilder.DropTable(
                name: "subscriptions");

            migrationBuilder.DropTable(
                name: "notification_channels");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "watchlists");

            migrationBuilder.DropTable(
                name: "users");

            migrationBuilder.DropTable(
                name: "portfolios");

            migrationBuilder.DropTable(
                name: "inventory_imports");
        }
    }
}
