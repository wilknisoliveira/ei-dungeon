using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ei_back.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBrowserRefreshSession : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "absolute_expires_at",
                table: "refresh_tokens",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "previous_token_hash",
                table: "refresh_tokens",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_previous_token_hash",
                table: "refresh_tokens",
                column: "previous_token_hash",
                filter: "previous_token_hash IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_refresh_tokens_previous_token_hash",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "absolute_expires_at",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "previous_token_hash",
                table: "refresh_tokens");
        }
    }
}
