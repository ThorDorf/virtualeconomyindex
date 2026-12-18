using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class Dat085AddGrowthAndDistribution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "hold_notified_at_utc",
                table: "distribution_posts",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "language_code",
                table: "distribution_posts",
                type: "varchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "en");

            migrationBuilder.CreateTable(
                name: "bot_channel_subscriptions",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    platform = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    server_identifier = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, collation: "utf8mb4_0900_bin"),
                    channel_identifier = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, collation: "utf8mb4_0900_bin"),
                    subscription_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    created_by_identifier = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    last_delivered_post_identifier = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_channel_subscriptions", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "bot_installations",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    platform = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    external_identifier = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, collation: "utf8mb4_0900_bin"),
                    installed_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    removed_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    last_active_at_utc = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_installations", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "bot_watches",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    platform = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    chat_identifier = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, collation: "utf8mb4_0900_bin"),
                    variant_identifier = table.Column<int>(type: "int", nullable: false),
                    condition_type = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    threshold_value = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    last_triggered_at_utc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bot_watches", x => x.identifier);
                    table.ForeignKey(
                        name: "fk_bot_watches_variant_identifier",
                        column: x => x.variant_identifier,
                        principalTable: "item_variants",
                        principalColumn: "identifier",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "distribution_settings",
                columns: table => new
                {
                    setting_name = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    value = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    updated_by = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_distribution_settings", x => x.setting_name);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "growth_indicator_snapshots",
                columns: table => new
                {
                    week_start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    indicator_key = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: false),
                    value = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: true),
                    target_value = table.Column<decimal>(type: "decimal(20,4)", precision: 20, scale: 4, nullable: true),
                    source_name = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    review_signal = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_growth_indicator_snapshots", x => new { x.week_start_date, x.indicator_key });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "newsletter_issues",
                columns: table => new
                {
                    identifier = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    created_at_utc = table.Column<DateTime>(type: "datetime", nullable: false),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: false),
                    edition = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    subject = table.Column<string>(type: "varchar(200)", maxLength: 200, nullable: false),
                    body_html = table.Column<string>(type: "mediumtext", nullable: false),
                    body_text = table.Column<string>(type: "mediumtext", nullable: false),
                    state = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false),
                    last_sent_subscription_identifier = table.Column<long>(type: "bigint", nullable: true),
                    sent_at_utc = table.Column<DateTime>(type: "datetime", nullable: true),
                    delivered_count = table.Column<int>(type: "int", nullable: true),
                    unique_click_count = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_newsletter_issues", x => x.identifier);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "visit_counters",
                columns: table => new
                {
                    visit_date = table.Column<DateOnly>(type: "date", nullable: false),
                    source_key = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false, collation: "utf8mb4_0900_bin"),
                    visit_count = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_visit_counters", x => new { x.visit_date, x.source_key });
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "uq_bot_channel_subscriptions_platform_channel_subscription_type",
                table: "bot_channel_subscriptions",
                columns: new[] { "platform", "channel_identifier", "subscription_type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "uq_bot_installations_platform_external_identifier",
                table: "bot_installations",
                columns: new[] { "platform", "external_identifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bot_watches_platform_chat_identifier",
                table: "bot_watches",
                columns: new[] { "platform", "chat_identifier" });

            migrationBuilder.CreateIndex(
                name: "ix_bot_watches_variant_identifier",
                table: "bot_watches",
                column: "variant_identifier");

            migrationBuilder.CreateIndex(
                name: "uq_newsletter_issues_issue_date_edition",
                table: "newsletter_issues",
                columns: new[] { "issue_date", "edition" },
                unique: true);

            // The provider leaves COLLATE out of CREATE TABLE, so the exact-match columns get their collation here
            // (the pattern of LaunchCatalogue and LaunchMarketData). Keys that use the columns are rebuilt by MySQL.
            migrationBuilder.Sql("ALTER TABLE `bot_installations` MODIFY `external_identifier` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `bot_channel_subscriptions` MODIFY `server_identifier` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL, MODIFY `channel_identifier` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `bot_watches` MODIFY `chat_identifier` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
            migrationBuilder.Sql("ALTER TABLE `visit_counters` MODIFY `source_key` varchar(32) CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_bin NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bot_channel_subscriptions");

            migrationBuilder.DropTable(
                name: "bot_installations");

            migrationBuilder.DropTable(
                name: "bot_watches");

            migrationBuilder.DropTable(
                name: "distribution_settings");

            migrationBuilder.DropTable(
                name: "growth_indicator_snapshots");

            migrationBuilder.DropTable(
                name: "newsletter_issues");

            migrationBuilder.DropTable(
                name: "visit_counters");

            migrationBuilder.DropColumn(
                name: "hold_notified_at_utc",
                table: "distribution_posts");

            migrationBuilder.DropColumn(
                name: "language_code",
                table: "distribution_posts");
        }
    }
}
