using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceTierWithPatreonMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Tier",
                schema: "auth",
                table: "users");

            migrationBuilder.AddColumn<bool>(
                name: "PatreonMember",
                schema: "auth",
                table: "users",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PatreonMember",
                schema: "auth",
                table: "users");

            migrationBuilder.AddColumn<string>(
                name: "Tier",
                schema: "auth",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }
    }
}
