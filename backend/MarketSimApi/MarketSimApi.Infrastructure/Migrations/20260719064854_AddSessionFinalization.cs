using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionFinalization : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EndedAt",
                table: "TradingSessions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "FinalTickIndex",
                table: "TradingSessions",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ChallengeRuns",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DefinitionID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PortfolioID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BaselineDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StartingCash = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FinalEquity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RealizedPnL = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TradesUsed = table.Column<int>(type: "int", nullable: false),
                    FinalTickIndex = table.Column<long>(type: "bigint", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChallengeRuns", x => x.ID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChallengeRuns_DefinitionID_BaselineDigest",
                table: "ChallengeRuns",
                columns: new[] { "DefinitionID", "BaselineDigest" });

            migrationBuilder.CreateIndex(
                name: "IX_ChallengeRuns_SessionID_UserID",
                table: "ChallengeRuns",
                columns: new[] { "SessionID", "UserID" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ChallengeRuns");

            migrationBuilder.DropColumn(
                name: "EndedAt",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "FinalTickIndex",
                table: "TradingSessions");
        }
    }
}
