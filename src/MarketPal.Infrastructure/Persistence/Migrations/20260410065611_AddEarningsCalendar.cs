using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEarningsCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "earnings_calendar",
                schema: "financials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    EpsActual = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    EpsEstimated = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    RevenueActual = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    RevenueEstimated = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    AnnouncementTime = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    FmpLastUpdated = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_earnings_calendar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_earnings_calendar_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_earnings_calendar_Date",
                schema: "financials",
                table: "earnings_calendar",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_earnings_calendar_StockId_Date",
                schema: "financials",
                table: "earnings_calendar",
                columns: new[] { "StockId", "Date" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "earnings_calendar",
                schema: "financials");
        }
    }
}
