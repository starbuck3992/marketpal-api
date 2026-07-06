using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSymbolChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "symbol_changes",
                schema: "market",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: true),
                    OldSymbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    NewSymbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_symbol_changes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_symbol_changes_OldSymbol",
                schema: "market",
                table: "symbol_changes",
                column: "OldSymbol");

            migrationBuilder.CreateIndex(
                name: "IX_symbol_changes_OldSymbol_NewSymbol",
                schema: "market",
                table: "symbol_changes",
                columns: new[] { "OldSymbol", "NewSymbol" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "symbol_changes",
                schema: "market");
        }
    }
}
