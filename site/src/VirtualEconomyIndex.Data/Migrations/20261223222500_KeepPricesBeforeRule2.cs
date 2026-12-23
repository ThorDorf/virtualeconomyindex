using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <summary>
    /// Two tables for the prices that ReferencePriceJob deletes when the second price rule first runs, so that they can be put back. No page
    /// reads them, so they are not in the model.
    /// </summary>
    public partial class KeepPricesBeforeRule2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS reference_price_hourly_before_rule_2 (
                    removed_at_utc DATETIME NOT NULL,
                    variant_identifier INT NOT NULL,
                    bucket_start_utc DATETIME NOT NULL,
                    price DECIMAL(18,4) NULL,
                    marketplace_count TINYINT NOT NULL,
                    total_quantity INT NOT NULL,
                    PRIMARY KEY (variant_identifier, bucket_start_utc, removed_at_utc)
                );
                """);
            migrationBuilder.Sql("""
                CREATE TABLE IF NOT EXISTS reference_price_daily_before_rule_2 (
                    removed_at_utc DATETIME NOT NULL,
                    variant_identifier INT NOT NULL,
                    price_date DATE NOT NULL,
                    open_price DECIMAL(18,4) NULL,
                    high_price DECIMAL(18,4) NULL,
                    low_price DECIMAL(18,4) NULL,
                    close_price DECIMAL(18,4) NULL,
                    marketplace_count TINYINT NOT NULL,
                    total_quantity INT NOT NULL,
                    listed_value DECIMAL(20,4) NOT NULL,
                    history_basis VARCHAR(16) NOT NULL,
                    PRIMARY KEY (variant_identifier, price_date, removed_at_utc)
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ArgumentNullException.ThrowIfNull(migrationBuilder);

            migrationBuilder.Sql("DROP TABLE IF EXISTS reference_price_hourly_before_rule_2, reference_price_daily_before_rule_2;");
        }
    }
}
