using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InsiderTradesAddStockIdToUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_insider_trades_Url_SecuritiesTransacted_TransactionDate_Sec~",
                schema: "financials",
                table: "insider_trades");

            migrationBuilder.CreateIndex(
                name: "IX_insider_trades_StockId_Url_SecuritiesTransacted_Transaction~",
                schema: "financials",
                table: "insider_trades",
                columns: new[] { "StockId", "Url", "SecuritiesTransacted", "TransactionDate", "SecurityName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_insider_trades_StockId_Url_SecuritiesTransacted_Transaction~",
                schema: "financials",
                table: "insider_trades");

            migrationBuilder.CreateIndex(
                name: "IX_insider_trades_Url_SecuritiesTransacted_TransactionDate_Sec~",
                schema: "financials",
                table: "insider_trades",
                columns: new[] { "Url", "SecuritiesTransacted", "TransactionDate", "SecurityName" },
                unique: true);
        }
    }
}
