using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFinancialStatementHashColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Hash",
                schema: "financials",
                table: "income_statements",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Hash",
                schema: "financials",
                table: "cash_flow_statements",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Hash",
                schema: "financials",
                table: "balance_sheets",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Hash",
                schema: "financials",
                table: "income_statements");

            migrationBuilder.DropColumn(
                name: "Hash",
                schema: "financials",
                table: "cash_flow_statements");

            migrationBuilder.DropColumn(
                name: "Hash",
                schema: "financials",
                table: "balance_sheets");
        }
    }
}
