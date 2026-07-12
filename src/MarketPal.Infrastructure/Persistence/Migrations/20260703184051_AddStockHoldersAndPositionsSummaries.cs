using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockHoldersAndPositionsSummaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "stock_holders",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: true),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    Cik = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    InvestorName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Cusip = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    PutCallShare = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    Shares = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: false),
                    SharesDelta = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: true),
                    ValueUsd = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    WeightPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ChangeInWeightPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsNew = table.Column<bool>(type: "boolean", nullable: true),
                    IsSoldOut = table.Column<bool>(type: "boolean", nullable: true),
                    OwnershipPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    AvgPricePaid = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    QuarterEndPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_holders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stock_holders_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "stock_positions_summaries",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: true),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    InvestorsHolding = table.Column<int>(type: "integer", nullable: true),
                    InvestorsHoldingChange = table.Column<int>(type: "integer", nullable: true),
                    NumberOf13FShares = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: true),
                    TotalInvested = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    OwnershipPercent = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    NewPositions = table.Column<int>(type: "integer", nullable: true),
                    IncreasedPositions = table.Column<int>(type: "integer", nullable: true),
                    ClosedPositions = table.Column<int>(type: "integer", nullable: true),
                    ReducedPositions = table.Column<int>(type: "integer", nullable: true),
                    TotalCalls = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: true),
                    TotalPuts = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: true),
                    PutCallRatio = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_positions_summaries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_stock_positions_summaries_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_stock_holders_StockId",
                schema: "investors",
                table: "stock_holders",
                column: "StockId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_holders_Symbol_Year_Quarter_Cik_Cusip_PutCallShare",
                schema: "investors",
                table: "stock_holders",
                columns: new[] { "Symbol", "Year", "Quarter", "Cik", "Cusip", "PutCallShare" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_stock_holders_Symbol_Year_Quarter_ValueUsd",
                schema: "investors",
                table: "stock_holders",
                columns: new[] { "Symbol", "Year", "Quarter", "ValueUsd" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_positions_summaries_StockId",
                schema: "investors",
                table: "stock_positions_summaries",
                column: "StockId");

            migrationBuilder.CreateIndex(
                name: "IX_stock_positions_summaries_Symbol_Year_Quarter",
                schema: "investors",
                table: "stock_positions_summaries",
                columns: new[] { "Symbol", "Year", "Quarter" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stock_holders",
                schema: "investors");

            migrationBuilder.DropTable(
                name: "stock_positions_summaries",
                schema: "investors");
        }
    }
}
