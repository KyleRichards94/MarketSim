using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UpdateChallengeDigestsForBotArchitecture : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                column: "BaselineDigest",
                value: "D9170190528860B2B62BE3EFCDE46E7AF9A43B536F10AD91AF600268707683E5");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                column: "BaselineDigest",
                value: "A92DB67B7AB679011709AB52EB25C7FFB198B688A9D11ACD628FADAE9D735D6C");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                column: "BaselineDigest",
                value: "6E28A20E263BEC9C6341DDFEA02B13CD1755F859DDA1E7CADC87528A3F1F0989");
        }
    }
}
