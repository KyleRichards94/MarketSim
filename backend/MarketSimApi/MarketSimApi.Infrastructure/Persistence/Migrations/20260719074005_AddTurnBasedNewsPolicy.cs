using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTurnBasedNewsPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ActionWindowMode",
                table: "TradingSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ActionWindowSeconds",
                table: "TradingSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoriesPerWave",
                table: "TradingSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TicksPerTurn",
                table: "TradingSessions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ActionWindowMode",
                table: "SessionDefinitions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ActionWindowSeconds",
                table: "SessionDefinitions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "StoriesPerWave",
                table: "SessionDefinitions",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TicksPerTurn",
                table: "SessionDefinitions",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                columns: new[] { "ActionWindowMode", "ActionWindowSeconds", "StoriesPerWave", "TicksPerTurn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                columns: new[] { "ActionWindowMode", "ActionWindowSeconds", "StoriesPerWave", "TicksPerTurn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                columns: new[] { "ActionWindowMode", "ActionWindowSeconds", "StoriesPerWave", "TicksPerTurn" },
                values: new object[] { null, null, null, null });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                columns: new[] { "ActionWindowMode", "ActionWindowSeconds", "StoriesPerWave", "TicksPerTurn" },
                values: new object[] { null, null, null, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ActionWindowMode",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "ActionWindowSeconds",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "StoriesPerWave",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "TicksPerTurn",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "ActionWindowMode",
                table: "SessionDefinitions");

            migrationBuilder.DropColumn(
                name: "ActionWindowSeconds",
                table: "SessionDefinitions");

            migrationBuilder.DropColumn(
                name: "StoriesPerWave",
                table: "SessionDefinitions");

            migrationBuilder.DropColumn(
                name: "TicksPerTurn",
                table: "SessionDefinitions");
        }
    }
}
