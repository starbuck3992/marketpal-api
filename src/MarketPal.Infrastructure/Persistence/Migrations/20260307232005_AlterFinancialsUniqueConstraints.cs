using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AlterFinancialsUniqueConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_income_statements_StockId_Date_Period",
                schema: "financials",
                table: "income_statements");

            migrationBuilder.DropIndex(
                name: "IX_cash_flow_statements_StockId_Date_Period",
                schema: "financials",
                table: "cash_flow_statements");

            migrationBuilder.DropIndex(
                name: "IX_balance_sheets_StockId_Date_Period",
                schema: "financials",
                table: "balance_sheets");

            migrationBuilder.CreateIndex(
                name: "IX_income_statements_StockId_FiscalYear_Period",
                schema: "financials",
                table: "income_statements",
                columns: new[] { "StockId", "FiscalYear", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cash_flow_statements_StockId_FiscalYear_Period",
                schema: "financials",
                table: "cash_flow_statements",
                columns: new[] { "StockId", "FiscalYear", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_balance_sheets_StockId_FiscalYear_Period",
                schema: "financials",
                table: "balance_sheets",
                columns: new[] { "StockId", "FiscalYear", "Period" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_income_statements_StockId_FiscalYear_Period",
                schema: "financials",
                table: "income_statements");

            migrationBuilder.DropIndex(
                name: "IX_cash_flow_statements_StockId_FiscalYear_Period",
                schema: "financials",
                table: "cash_flow_statements");

            migrationBuilder.DropIndex(
                name: "IX_balance_sheets_StockId_FiscalYear_Period",
                schema: "financials",
                table: "balance_sheets");

            migrationBuilder.CreateIndex(
                name: "IX_income_statements_StockId_Date_Period",
                schema: "financials",
                table: "income_statements",
                columns: new[] { "StockId", "Date", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cash_flow_statements_StockId_Date_Period",
                schema: "financials",
                table: "cash_flow_statements",
                columns: new[] { "StockId", "Date", "Period" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_balance_sheets_StockId_Date_Period",
                schema: "financials",
                table: "balance_sheets",
                columns: new[] { "StockId", "Date", "Period" },
                unique: true);
        }
    }
}
