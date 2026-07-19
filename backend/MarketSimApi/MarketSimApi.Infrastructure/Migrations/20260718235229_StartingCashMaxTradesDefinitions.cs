using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StartingCashMaxTradesDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaxTradesPerRun",
                table: "SessionDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "StartingCash",
                table: "SessionDefinitions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                columns: new[] { "MaxTradesPerRun", "StartingCash" },
                values: new object[] { 10000, 1000000 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                columns: new[] { "MaxTradesPerRun", "StartingCash" },
                values: new object[] { 10000, 1000000 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                columns: new[] { "MaxTradesPerRun", "StartingCash" },
                values: new object[] { 10000, 1000000 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                columns: new[] { "MaxTradesPerRun", "StartingCash" },
                values: new object[] { 10000, 1000000 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxTradesPerRun",
                table: "SessionDefinitions");

            migrationBuilder.DropColumn(
                name: "StartingCash",
                table: "SessionDefinitions");
        }
    }
}
