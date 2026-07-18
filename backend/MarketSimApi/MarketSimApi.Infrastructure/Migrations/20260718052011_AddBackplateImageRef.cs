using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddBackplateImageRef : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BackplateImageRef",
                table: "SessionDefinitions",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                column: "BackplateImageRef",
                value: null);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                column: "BackplateImageRef",
                value: null);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                column: "BackplateImageRef",
                value: null);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                column: "BackplateImageRef",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BackplateImageRef",
                table: "SessionDefinitions");
        }
    }
}
