using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InsiderTradesCompositeUniqueKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_insider_trades_Url",
                schema: "financials",
                table: "insider_trades");

            migrationBuilder.AlterColumn<decimal>(
                name: "SecuritiesTransacted",
                schema: "financials",
                table: "insider_trades",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<decimal>(
                name: "SecuritiesOwned",
                schema: "financials",
                table: "insider_trades",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.CreateIndex(
                name: "IX_insider_trades_Url_SecuritiesTransacted_TransactionDate_Sec~",
                schema: "financials",
                table: "insider_trades",
                columns: new[] { "Url", "SecuritiesTransacted", "TransactionDate", "SecurityName" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_insider_trades_Url_SecuritiesTransacted_TransactionDate_Sec~",
                schema: "financials",
                table: "insider_trades");

            migrationBuilder.AlterColumn<decimal>(
                name: "SecuritiesTransacted",
                schema: "financials",
                table: "insider_trades",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "SecuritiesOwned",
                schema: "financials",
                table: "insider_trades",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.CreateIndex(
                name: "IX_insider_trades_Url",
                schema: "financials",
                table: "insider_trades",
                column: "Url",
                unique: true);
        }
    }
}
