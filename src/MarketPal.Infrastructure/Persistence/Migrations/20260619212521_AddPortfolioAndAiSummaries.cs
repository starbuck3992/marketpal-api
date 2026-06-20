using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPortfolioAndAiSummaries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ai");

            migrationBuilder.EnsureSchema(
                name: "portfolio");

            migrationBuilder.CreateTable(
                name: "ai_summaries",
                schema: "ai",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SummaryType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    TargetKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Content = table.Column<string>(type: "jsonb", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_summaries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "portfolio_holdings",
                schema: "portfolio",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_portfolio_holdings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_portfolio_holdings_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_portfolio_holdings_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ai_summary_unlocks",
                schema: "ai",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AiSummaryId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ai_summary_unlocks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ai_summary_unlocks_ai_summaries_AiSummaryId",
                        column: x => x.AiSummaryId,
                        principalSchema: "ai",
                        principalTable: "ai_summaries",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ai_summary_unlocks_users_UserId",
                        column: x => x.UserId,
                        principalSchema: "auth",
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ai_summaries_SummaryType_TargetKey",
                schema: "ai",
                table: "ai_summaries",
                columns: new[] { "SummaryType", "TargetKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ai_summary_unlocks_AiSummaryId",
                schema: "ai",
                table: "ai_summary_unlocks",
                column: "AiSummaryId");

            migrationBuilder.CreateIndex(
                name: "IX_ai_summary_unlocks_UserId_AiSummaryId",
                schema: "ai",
                table: "ai_summary_unlocks",
                columns: new[] { "UserId", "AiSummaryId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_portfolio_holdings_StockId",
                schema: "portfolio",
                table: "portfolio_holdings",
                column: "StockId");

            migrationBuilder.CreateIndex(
                name: "IX_portfolio_holdings_UserId_StockId",
                schema: "portfolio",
                table: "portfolio_holdings",
                columns: new[] { "UserId", "StockId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ai_summary_unlocks",
                schema: "ai");

            migrationBuilder.DropTable(
                name: "portfolio_holdings",
                schema: "portfolio");

            migrationBuilder.DropTable(
                name: "ai_summaries",
                schema: "ai");
        }
    }
}
