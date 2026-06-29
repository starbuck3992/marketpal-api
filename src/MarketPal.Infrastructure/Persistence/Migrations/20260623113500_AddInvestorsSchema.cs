using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddInvestorsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "investors");

            migrationBuilder.CreateTable(
                name: "filers",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Cik = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Slug = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    SicCode = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    WebsiteUrl = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    IsFeatured = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    AssetsUnderManagement = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    LastQuarter = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    LastSyncedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LatestSyncStatus = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_filers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "holdings",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FilerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    Cusip = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    StockId = table.Column<Guid>(type: "uuid", nullable: true),
                    NameOfIssuer = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    PutCallShare = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false, defaultValue: "COMMON"),
                    Shares = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: false),
                    ValueUsd = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: false),
                    WeightPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    LastWeightPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ChangeInWeightPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    IsNew = table.Column<bool>(type: "boolean", nullable: true),
                    IsSoldOut = table.Column<bool>(type: "boolean", nullable: true),
                    FirstAddedQuarter = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    HoldingPeriodQuarters = table.Column<int>(type: "integer", nullable: true),
                    OwnershipPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    ChangeInOwnershipPct = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    AvgPricePaid = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    SharesDelta = table.Column<decimal>(type: "numeric(24,4)", precision: 24, scale: 4, nullable: true),
                    Action = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_holdings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_holdings_filers_FilerId",
                        column: x => x.FilerId,
                        principalSchema: "investors",
                        principalTable: "filers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_holdings_stocks_StockId",
                        column: x => x.StockId,
                        principalSchema: "market",
                        principalTable: "stocks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "performance",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FilerId = table.Column<Guid>(type: "uuid", nullable: false),
                    MarketValue = table.Column<decimal>(type: "numeric(24,2)", precision: 24, scale: 2, nullable: true),
                    PositionsCount = table.Column<int>(type: "integer", nullable: true),
                    AverageHoldingPeriodQuarters = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Turnover = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Performance1Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Performance3Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    Performance5Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerformanceSinceInception = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpy1Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpy3Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpy5Year = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    PerfVsSpySinceInception = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    LastFilingDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastQuarter = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_performance", x => x.Id);
                    table.ForeignKey(
                        name: "FK_performance_filers_FilerId",
                        column: x => x.FilerId,
                        principalSchema: "investors",
                        principalTable: "filers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "persons",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Slug = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    PrimaryFilerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Role = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Style = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    StyleLabel = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Bio = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    BioCs = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_persons", x => x.Id);
                    table.ForeignKey(
                        name: "FK_persons_filers_PrimaryFilerId",
                        column: x => x.PrimaryFilerId,
                        principalSchema: "investors",
                        principalTable: "filers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sectors",
                schema: "investors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FilerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Year = table.Column<int>(type: "integer", nullable: false),
                    Quarter = table.Column<int>(type: "integer", nullable: false),
                    IndustryTitle = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Weight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    LastWeight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    ChangeInWeight = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: false),
                    Performance = table.Column<decimal>(type: "numeric(18,6)", precision: 18, scale: 6, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sectors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_sectors_filers_FilerId",
                        column: x => x.FilerId,
                        principalSchema: "investors",
                        principalTable: "filers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_filers_AssetsUnderManagement",
                schema: "investors",
                table: "filers",
                column: "AssetsUnderManagement",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_filers_Cik",
                schema: "investors",
                table: "filers",
                column: "Cik",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_filers_Slug",
                schema: "investors",
                table: "filers",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_holdings_Cusip_Year_Quarter",
                schema: "investors",
                table: "holdings",
                columns: new[] { "Cusip", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_holdings_FilerId_StockId_Year_Quarter",
                schema: "investors",
                table: "holdings",
                columns: new[] { "FilerId", "StockId", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_holdings_FilerId_Year_Quarter_Cusip_PutCallShare",
                schema: "investors",
                table: "holdings",
                columns: new[] { "FilerId", "Year", "Quarter", "Cusip", "PutCallShare" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_holdings_StockId_Year_Quarter",
                schema: "investors",
                table: "holdings",
                columns: new[] { "StockId", "Year", "Quarter" });

            migrationBuilder.CreateIndex(
                name: "IX_performance_FilerId",
                schema: "investors",
                table: "performance",
                column: "FilerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_persons_PrimaryFilerId",
                schema: "investors",
                table: "persons",
                column: "PrimaryFilerId");

            migrationBuilder.CreateIndex(
                name: "IX_persons_Slug",
                schema: "investors",
                table: "persons",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_sectors_FilerId_Year_Quarter_IndustryTitle",
                schema: "investors",
                table: "sectors",
                columns: new[] { "FilerId", "Year", "Quarter", "IndustryTitle" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "holdings",
                schema: "investors");

            migrationBuilder.DropTable(
                name: "performance",
                schema: "investors");

            migrationBuilder.DropTable(
                name: "persons",
                schema: "investors");

            migrationBuilder.DropTable(
                name: "sectors",
                schema: "investors");

            migrationBuilder.DropTable(
                name: "filers",
                schema: "investors");
        }
    }
}
