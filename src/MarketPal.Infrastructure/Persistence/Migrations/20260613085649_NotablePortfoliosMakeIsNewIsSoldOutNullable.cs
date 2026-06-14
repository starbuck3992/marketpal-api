using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotablePortfoliosMakeIsNewIsSoldOutNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "IsSoldOut",
                schema: "notable",
                table: "investor_portfolios",
                type: "boolean",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "boolean");

            migrationBuilder.AlterColumn<bool>(
                name: "IsNew",
                schema: "notable",
                table: "investor_portfolios",
                type: "boolean",
                nullable: true,
                oldClrType: typeof(bool),
                oldType: "boolean");

            // Existing rows had IsNew / IsSoldOut populated by the old cross-quarter logic that
            // produced unreliable values on first sync. Reset to NULL ("not computed") so the
            // state matches what the simplified import handler now writes.
            migrationBuilder.Sql(
                @"UPDATE notable.investor_portfolios SET ""IsNew"" = NULL, ""IsSoldOut"" = NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "IsSoldOut",
                schema: "notable",
                table: "investor_portfolios",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);

            migrationBuilder.AlterColumn<bool>(
                name: "IsNew",
                schema: "notable",
                table: "investor_portfolios",
                type: "boolean",
                nullable: false,
                defaultValue: false,
                oldClrType: typeof(bool),
                oldType: "boolean",
                oldNullable: true);
        }
    }
}
