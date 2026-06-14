using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotablePortfoliosAddPutCallShareToUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_investor_portfolios_NotableInvestorId_Year_Quarter_Cusip",
                schema: "notable",
                table: "investor_portfolios");

            // Existing rows have PutCallShare IS NULL for common stock. Normalize to "COMMON"
            // so they can participate in the new composite unique key and match the value the
            // FMP mapper now produces on re-import.
            migrationBuilder.Sql(
                @"UPDATE notable.investor_portfolios SET ""PutCallShare"" = 'COMMON' WHERE ""PutCallShare"" IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "PutCallShare",
                schema: "notable",
                table: "investor_portfolios",
                type: "character varying(12)",
                maxLength: 12,
                nullable: false,
                defaultValue: "COMMON",
                oldClrType: typeof(string),
                oldType: "character varying(8)",
                oldMaxLength: 8,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_investor_portfolios_NotableInvestorId_Year_Quarter_Cusip_Pu~",
                schema: "notable",
                table: "investor_portfolios",
                columns: new[] { "NotableInvestorId", "Year", "Quarter", "Cusip", "PutCallShare" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_investor_portfolios_NotableInvestorId_Year_Quarter_Cusip_Pu~",
                schema: "notable",
                table: "investor_portfolios");

            migrationBuilder.AlterColumn<string>(
                name: "PutCallShare",
                schema: "notable",
                table: "investor_portfolios",
                type: "character varying(8)",
                maxLength: 8,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(12)",
                oldMaxLength: 12);

            migrationBuilder.CreateIndex(
                name: "IX_investor_portfolios_NotableInvestorId_Year_Quarter_Cusip",
                schema: "notable",
                table: "investor_portfolios",
                columns: new[] { "NotableInvestorId", "Year", "Quarter", "Cusip" },
                unique: true);
        }
    }
}
