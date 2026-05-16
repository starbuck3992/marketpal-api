using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketPal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddEmailPasswordAuth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_DiscordId",
                schema: "auth",
                table: "users");

            migrationBuilder.AlterColumn<string>(
                name: "DiscordId",
                schema: "auth",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50);

            migrationBuilder.AddColumn<string>(
                name: "Email",
                schema: "auth",
                table: "users",
                type: "character varying(254)",
                maxLength: 254,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                schema: "auth",
                table: "users",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_DiscordId",
                schema: "auth",
                table: "users",
                column: "DiscordId",
                unique: true,
                filter: "\"DiscordId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_users_Email",
                schema: "auth",
                table: "users",
                column: "Email",
                unique: true,
                filter: "\"Email\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_users_DiscordId",
                schema: "auth",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_users_Email",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "Email",
                schema: "auth",
                table: "users");

            migrationBuilder.DropColumn(
                name: "PasswordHash",
                schema: "auth",
                table: "users");

            migrationBuilder.AlterColumn<string>(
                name: "DiscordId",
                schema: "auth",
                table: "users",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(50)",
                oldMaxLength: 50,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_DiscordId",
                schema: "auth",
                table: "users",
                column: "DiscordId",
                unique: true);
        }
    }
}
