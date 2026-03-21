using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAnalystEstimates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "analyst_estimates",
                schema: "financials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Period = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    FiscalYear = table.Column<int>(type: "integer", nullable: false),
                    RevenueLow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    RevenueHigh = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    RevenueAvg = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EbitdaLow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EbitdaHigh = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EbitdaAvg = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EbitLow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EbitHigh = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EbitAvg = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncomeLow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncomeHigh = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    NetIncomeAvg = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    SgaExpenseLow = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    SgaExpenseHigh = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    SgaExpenseAvg = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    EpsAvg = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    EpsHigh = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    EpsLow = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    NumAnalystsRevenue = table.Column<int>(type: "integer", nullable: false),
                    NumAnalystsEps = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_analyst_estimates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_analyst_estimates_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_analyst_estimates_StockId_FiscalYear_Period",
                schema: "financials",
                table: "analyst_estimates",
                columns: new[] { "StockId", "FiscalYear", "Period" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "analyst_estimates",
                schema: "financials");
        }
    }
}
