using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDefinitionUniverse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "UniverseSymbolsJson",
                table: "TradingSessions",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UniverseSymbolsJson",
                table: "SessionDefinitions",
                type: "nvarchar(1024)",
                maxLength: 1024,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                column: "UniverseSymbolsJson",
                value: null);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                column: "UniverseSymbolsJson",
                value: null);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                column: "UniverseSymbolsJson",
                value: null);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                column: "UniverseSymbolsJson",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UniverseSymbolsJson",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "UniverseSymbolsJson",
                table: "SessionDefinitions");
        }
    }
}
