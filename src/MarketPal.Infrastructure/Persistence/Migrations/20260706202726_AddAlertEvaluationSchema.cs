using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAlertEvaluationSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_alerts_StockId",
                schema: "alerts",
                table: "alerts");

            migrationBuilder.AddColumn<DateTime>(
                name: "ActualsLandedAt",
                schema: "financials",
                table: "earnings_calendar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "alert_eval_states",
                schema: "alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AlertId = table.Column<Guid>(type: "uuid", nullable: false),
                    LastConditionMet = table.Column<bool>(type: "boolean", nullable: true),
                    LastEvaluatedValue = table.Column<decimal>(type: "numeric(24,6)", precision: 24, scale: 6, nullable: true),
                    LastFiredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_eval_states", x => x.Id);
                    table.ForeignKey(
                        name: "FK_alert_eval_states_alerts_AlertId",
                        column: x => x.AlertId,
                        principalSchema: "alerts",
                        principalTable: "alerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "alert_fires",
                schema: "alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    AlertId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    EventKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ObservedValue = table.Column<decimal>(type: "numeric(24,6)", precision: 24, scale: 6, nullable: true),
                    ThresholdValueAtFire = table.Column<decimal>(type: "numeric(24,6)", precision: 24, scale: 6, nullable: true),
                    FiredForPeriod = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DeliveryChannelsSnapshot = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TriggeredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_fires", x => x.Id);
                    table.ForeignKey(
                        name: "FK_alert_fires_alerts_AlertId",
                        column: x => x.AlertId,
                        principalSchema: "alerts",
                        principalTable: "alerts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "alert_watermarks",
                schema: "alerts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    StockId = table.Column<Guid>(type: "uuid", nullable: false),
                    DataType = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LastEvaluatedChangeAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_alert_watermarks", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_alerts_StockId_Type_IsEnabled",
                schema: "alerts",
                table: "alerts",
                columns: new[] { "StockId", "Type", "IsEnabled" });

            migrationBuilder.CreateIndex(
                name: "IX_alert_eval_states_AlertId",
                schema: "alerts",
                table: "alert_eval_states",
                column: "AlertId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_alert_fires_AlertId_EventKey",
                schema: "alerts",
                table: "alert_fires",
                columns: new[] { "AlertId", "EventKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_alert_fires_Status_TriggeredAt",
                schema: "alerts",
                table: "alert_fires",
                columns: new[] { "Status", "TriggeredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_alert_watermarks_StockId_DataType",
                schema: "alerts",
                table: "alert_watermarks",
                columns: new[] { "StockId", "DataType" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alert_eval_states",
                schema: "alerts");

            migrationBuilder.DropTable(
                name: "alert_fires",
                schema: "alerts");

            migrationBuilder.DropTable(
                name: "alert_watermarks",
                schema: "alerts");

            migrationBuilder.DropIndex(
                name: "IX_alerts_StockId_Type_IsEnabled",
                schema: "alerts",
                table: "alerts");

            migrationBuilder.DropColumn(
                name: "ActualsLandedAt",
                schema: "financials",
                table: "earnings_calendar");

            migrationBuilder.CreateIndex(
                name: "IX_alerts_StockId",
                schema: "alerts",
                table: "alerts",
                column: "StockId");
        }
    }
}
