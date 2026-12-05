using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PaCo.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class TasksTopicsBattery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Topic",
                table: "UnlockCodes",
                type: "TEXT",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "BatteryCharging",
                table: "Devices",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "BatteryPercent",
                table: "Devices",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "BatteryUtc",
                table: "Devices",
                type: "INTEGER",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsAdult",
                table: "Children",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "LockAlarm",
                table: "Children",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TaskJson",
                table: "Children",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Topic",
                table: "UnlockCodes");

            migrationBuilder.DropColumn(
                name: "BatteryCharging",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "BatteryPercent",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "BatteryUtc",
                table: "Devices");

            migrationBuilder.DropColumn(
                name: "IsAdult",
                table: "Children");

            migrationBuilder.DropColumn(
                name: "LockAlarm",
                table: "Children");

            migrationBuilder.DropColumn(
                name: "TaskJson",
                table: "Children");
        }
    }
}
