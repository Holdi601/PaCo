using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaCo.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class PhoneChild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "RetentionJson",
                table: "Families",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PhoneAppsBaselineDone",
                table: "Devices",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "EmergencyContactsJson",
                table: "Children",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "PhoneAppsAutoAllow",
                table: "Children",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "PhoneAppsJson",
                table: "Children",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RetentionJson",
                table: "Families");

            migrationBuilder.DropColumn(
                name: "PhoneAppsBaselineDone",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "EmergencyContactsJson",
                table: "Children");

            migrationBuilder.DropColumn(
                name: "PhoneAppsAutoAllow",
                table: "Children");

            migrationBuilder.DropColumn(
                name: "PhoneAppsJson",
                table: "Children");
        }
    }
}
