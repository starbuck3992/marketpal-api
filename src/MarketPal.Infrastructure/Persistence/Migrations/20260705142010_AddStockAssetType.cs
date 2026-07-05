using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddStockAssetType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AssetType",
                schema: "market",
                table: "stocks",
                type: "character varying(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Stock");

            migrationBuilder.InsertData(
                schema: "market",
                table: "stocks",
                columns: new[] { "Id", "AssetType", "Cik", "Country", "CreatedAt", "Currency", "Cusip", "Exchange", "ExchangeFullName", "Industry", "IsActive", "IsAdr", "IsEtf", "IsFund", "Isin", "LastRetrieval", "LogoUrl", "Name", "Sector", "Ticker", "UpdatedAt" },
                values: new object[] { new Guid("5e500000-0000-4000-8000-000000000001"), "Index", null, "US", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), "USD", null, "INDEX", "S&P Global Index", "Index", true, false, false, false, null, null, null, "S&P 500 (Total Return)", "Index", "^SP500TR", new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc) });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "market",
                table: "stocks",
                keyColumn: "Id",
                keyValue: new Guid("5e500000-0000-4000-8000-000000000001"));

            migrationBuilder.DropColumn(
                name: "AssetType",
                schema: "market",
                table: "stocks");
        }
    }
}
