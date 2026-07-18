using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNewsPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NewsMode",
                table: "TradingSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "NewsSpawnIntervalTicks",
                table: "TradingSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NewsMode",
                table: "SessionDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "NewsSpawnIntervalTicks",
                table: "SessionDefinitions",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                columns: new[] { "NewsMode", "NewsSpawnIntervalTicks" },
                values: new object[] { 0, null });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                columns: new[] { "NewsMode", "NewsSpawnIntervalTicks" },
                values: new object[] { 0, null });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                columns: new[] { "NewsMode", "NewsSpawnIntervalTicks" },
                values: new object[] { 0, null });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                columns: new[] { "NewsMode", "NewsSpawnIntervalTicks" },
                values: new object[] { 0, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "NewsMode",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "NewsSpawnIntervalTicks",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "NewsMode",
                table: "SessionDefinitions");

            migrationBuilder.DropColumn(
                name: "NewsSpawnIntervalTicks",
                table: "SessionDefinitions");
        }
    }
}
