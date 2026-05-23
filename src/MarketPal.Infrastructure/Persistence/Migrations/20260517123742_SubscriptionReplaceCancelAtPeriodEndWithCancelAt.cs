using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SubscriptionReplaceCancelAtPeriodEndWithCancelAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelAtPeriodEnd",
                schema: "billing",
                table: "subscriptions");

            migrationBuilder.AddColumn<DateTime>(
                name: "CancelAt",
                schema: "billing",
                table: "subscriptions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CancelAt",
                schema: "billing",
                table: "subscriptions");

            migrationBuilder.AddColumn<bool>(
                name: "CancelAtPeriodEnd",
                schema: "billing",
                table: "subscriptions",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
