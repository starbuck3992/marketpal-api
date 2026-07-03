using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropNotableSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "investor_performance",
                schema: "notable");

            migrationBuilder.DropTable(
                name: "investor_portfolios",
                schema: "notable");

            migrationBuilder.DropTable(
                name: "investor_sectors",
                schema: "notable");

            migrationBuilder.DropTable(
                name: "notable_investors",
                schema: "notable");

            // EF only drops tables; remove the now-empty schema as well.
            migrationBuilder.Sql("DROP SCHEMA IF EXISTS notable;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "notable");

            migrationBuilder.CreateTable(
                name: "notable_investors",
                schema: "notable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AvatarColor = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    BioCs = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    Cik = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FundName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    IsPublic = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    LastSyncedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Slug = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Style = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    StyleLabel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notable_investors", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "investor_performance",
                schema: "notable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NotableInvestorId = table.Column<Guid>(type: "uuid", nullable: false),
                    AverageHoldingPeriodQuarters = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastFilingDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastQuarter = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    PerfVsSpy1Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpy3Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpy5Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpySinceInception = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Performance1Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Performance3Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Performance5Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerformanceSinceInception = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PortfolioSize = table.Column<long>(type: "bigint", nullable: false),
                    PositionsCount = table.Column<int>(type: "integer", nullable: false),
                    Turnover = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_performance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_investor_performance_notable_investors_NotableInvestorId",
                        column: x => x.NotableInvestorId,
                        principalSchema: "notable",
                        principalTable: "notable_investors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "investor_portfolios",
                schema: "notable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NotableInvestorId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: true),
                    ChangeQoQPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Cusip = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    FirstAddedQuarter = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    IsNew = table.Column<bool>(type: "boolean", nullable: true),
                    IsSoldOut = table.Column<bool>(type: "boolean", nullable: true),
                    NameOfIssuer = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PutCallShare = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    Shares = table.Column<long>(type: "bigint", nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ValueUsd = table.Column<long>(type: "bigint", nullable: false),
                    WeightPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_portfolios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_investor_portfolios_notable_investors_NotableInvestorId",
                        column: x => x.NotableInvestorId,
                        principalSchema: "notable",
                        principalTable: "notable_investors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_investor_portfolios_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "investor_sectors",
                schema: "notable",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NotableInvestorId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChangeInWeight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IndustryTitle = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    IndustryTitleCs = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    LastWeight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Performance = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Weight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_investor_sectors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_investor_sectors_notable_investors_NotableInvestorId",
                        column: x => x.NotableInvestorId,
                        principalSchema: "notable",
                        principalTable: "notable_investors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_investor_performance_NotableInvestorId",
                schema: "notable",
                table: "investor_performance",
                column: "NotableInvestorId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_investor_portfolios_Cusip_Year_Quarter",
                schema: "notable",
                table: "investor_portfolios",
                columns: new[] { "Cusip", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_investor_portfolios_NotableInvestorId_Year_Quarter",
                schema: "notable",
                table: "investor_portfolios",
                columns: new[] { "NotableInvestorId", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_investor_portfolios_NotableInvestorId_Year_Quarter_Cusip_Pu~",
                schema: "notable",
                table: "investor_portfolios",
                columns: new[] { "NotableInvestorId", "Year", "Quarter", "Cusip", "PutCallShare" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_investor_portfolios_StockId_Year_Quarter",
                schema: "notable",
                table: "investor_portfolios",
                columns: new[] { "StockId", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_investor_sectors_NotableInvestorId_Year_Quarter",
                schema: "notable",
                table: "investor_sectors",
                columns: new[] { "NotableInvestorId", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_investor_sectors_NotableInvestorId_Year_Quarter_IndustryTit~",
                schema: "notable",
                table: "investor_sectors",
                columns: new[] { "NotableInvestorId", "Year", "Quarter", "IndustryTitle" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notable_investors_Cik",
                schema: "notable",
                table: "notable_investors",
                column: "Cik",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notable_investors_IsActive",
                schema: "notable",
                table: "notable_investors",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_notable_investors_IsPublic",
                schema: "notable",
                table: "notable_investors",
                column: "IsPublic");

            migrationBuilder.CreateIndex(
                name: "IX_notable_investors_Slug",
                schema: "notable",
                table: "notable_investors",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notable_investors_Style",
                schema: "notable",
                table: "notable_investors",
                column: "Style");
        }
    }
}
