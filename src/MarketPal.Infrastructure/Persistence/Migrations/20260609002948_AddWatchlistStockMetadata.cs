using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWatchlistStockMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "BuyTarget",
                schema: "watchlist",
                table: "watchlist_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Note",
                schema: "watchlist",
                table: "watchlist_stocks",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                schema: "watchlist",
                table: "watchlist_stocks",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SellTarget",
                schema: "watchlist",
                table: "watchlist_stocks",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BuyTarget",
                schema: "watchlist",
                table: "watchlist_stocks");

            migrationBuilder.DropColumn(
                name: "Note",
                schema: "watchlist",
                table: "watchlist_stocks");

            migrationBuilder.DropColumn(
                name: "Reason",
                schema: "watchlist",
                table: "watchlist_stocks");

            migrationBuilder.DropColumn(
                name: "SellTarget",
                schema: "watchlist",
                table: "watchlist_stocks");
        }
    }
}
