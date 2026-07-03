using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StockQuotesAddYearRangeAndSharesOutstanding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "SharesOutstanding",
                schema: "market",
                table: "stock_quotes",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "YearHigh",
                schema: "market",
                table: "stock_quotes",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "YearLow",
                schema: "market",
                table: "stock_quotes",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SharesOutstanding",
                schema: "market",
                table: "stock_quotes");

            migrationBuilder.DropColumn(
                name: "YearHigh",
                schema: "market",
                table: "stock_quotes");

            migrationBuilder.DropColumn(
                name: "YearLow",
                schema: "market",
                table: "stock_quotes");
        }
    }
}
