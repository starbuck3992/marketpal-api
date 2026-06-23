using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InvestorsFilersAddFeaturedPartialIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_filers_IsFeatured",
                schema: "investors",
                table: "filers",
                column: "IsFeatured",
                filter: "\"IsFeatured\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_filers_IsFeatured",
                schema: "investors",
                table: "filers");
        }
    }
}
