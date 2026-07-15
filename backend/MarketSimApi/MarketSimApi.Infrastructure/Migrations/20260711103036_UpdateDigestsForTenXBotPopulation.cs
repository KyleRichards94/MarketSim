using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDigestsForTenXBotPopulation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                column: "BaselineDigest",
                value: "A62FD22E0212DA60D783BFB5AE9BAEEFFDAC9250B3DB563F3F531064848F934C");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                column: "BaselineDigest",
                value: "9B60CA971D9CB8A7DBB06875F563521A399089E2C752E4DB0ED87101D4D4D6C7");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                column: "BaselineDigest",
                value: "879352659AB99B5DC3E100F36DB1658735C281C4BC69B814B72630B94A7EA2EE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                column: "BaselineDigest",
                value: "15D3B3D0279383235159DC616BFB70B60F43C2F8D8C3F9CA99C4FB038A382292");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                column: "BaselineDigest",
                value: "1B283C04F63B6B3EDE84EEDB75A3367C2276B1C632F068174F7CE0EB5D6216C9");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                column: "BaselineDigest",
                value: "D8CCB3A47D5C7AE96EDB106D716CF36BAC8B6EC1CD3CCF1D0882A56B3C602EDD");
        }
    }
}
