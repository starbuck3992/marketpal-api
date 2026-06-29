using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvestorsFilersDropUnpopulatedColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SicCode",
                schema: "investors",
                table: "filers");

            migrationBuilder.DropColumn(
                name: "WebsiteUrl",
                schema: "investors",
                table: "filers");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SicCode",
                schema: "investors",
                table: "filers",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "WebsiteUrl",
                schema: "investors",
                table: "filers",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);
        }
    }
}
