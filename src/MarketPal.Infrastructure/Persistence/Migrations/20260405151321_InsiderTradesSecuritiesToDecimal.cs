using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InsiderTradesSecuritiesToDecimal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "SecuritiesTransacted",
                schema: "financials",
                table: "insider_trades",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "SecuritiesOwned",
                schema: "financials",
                table: "insider_trades",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<long>(
                name: "SecuritiesTransacted",
                schema: "financials",
                table: "insider_trades",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.AlterColumn<long>(
                name: "SecuritiesOwned",
                schema: "financials",
                table: "insider_trades",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");
        }
    }
}
