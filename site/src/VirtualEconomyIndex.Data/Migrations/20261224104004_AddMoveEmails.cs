using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VirtualEconomyIndex.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMoveEmails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_move_email_at_utc",
                table: "watchlists",
                type: "datetime",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "move_emails_since_utc",
                table: "watchlists",
                type: "datetime",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_move_email_at_utc",
                table: "watchlists");

            migrationBuilder.DropColumn(
                name: "move_emails_since_utc",
                table: "watchlists");
        }
    }
}
