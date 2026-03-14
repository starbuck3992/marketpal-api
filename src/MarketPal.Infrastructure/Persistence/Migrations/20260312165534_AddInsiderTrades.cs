using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInsiderTrades : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "insider_trades",
                schema: "financials",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    FilingDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    TransactionDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ReportingCik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    CompanyCik = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    TransactionType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    SecuritiesOwned = table.Column<long>(type: "bigint", nullable: false),
                    ReportingName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TypeOfOwner = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    AcquisitionOrDisposition = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    DirectOrIndirect = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: false),
                    FormType = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    SecuritiesTransacted = table.Column<long>(type: "bigint", nullable: false),
                    Price = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SecurityName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_insider_trades", x => x.Id);
                    table.ForeignKey(
                        name: "FK_insider_trades_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_insider_trades_StockId_TransactionDate",
                schema: "financials",
                table: "insider_trades",
                columns: new[] { "StockId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_insider_trades_Url",
                schema: "financials",
                table: "insider_trades",
                column: "Url",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "insider_trades",
                schema: "financials");
        }
    }
}
