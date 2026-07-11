using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddSessionDefinitions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DefinitionID",
                table: "TradingSessions",
                type: "uniqueidentifier",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "Seed",
                table: "TradingSessions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SimStartTime",
                table: "TradingSessions",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<int>(
                name: "SpeedLevel",
                table: "TradingSessions",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "SpeedLocked",
                table: "TradingSessions",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TickBudget",
                table: "TradingSessions",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SessionDefinitions",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    SeedPolicy = table.Column<int>(type: "int", nullable: false),
                    FixedSeed = table.Column<long>(type: "bigint", nullable: true),
                    SpeedPolicy = table.Column<int>(type: "int", nullable: false),
                    SpeedLevel = table.Column<int>(type: "int", nullable: false),
                    DurationPolicy = table.Column<int>(type: "int", nullable: false),
                    TickBudget = table.Column<int>(type: "int", nullable: true),
                    SimStartTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CatalogueHash = table.Column<long>(type: "bigint", nullable: true),
                    BaselineDigest = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionDefinitions", x => x.ID);
                });

            migrationBuilder.InsertData(
                table: "SessionDefinitions",
                columns: new[] { "ID", "BaselineDigest", "CatalogueHash", "Description", "DurationPolicy", "FixedSeed", "Name", "SeedPolicy", "SimStartTime", "SpeedLevel", "SpeedPolicy", "TickBudget" },
                values: new object[,]
                {
                    { new Guid("a0a00000-0000-0000-0000-000000000001"), null, null, "An open sandbox: fresh random market every run, change the time step freely, no time limit.", 0, null, "Free Play", 0, null, 0, 0, null },
                    { new Guid("a0a00000-0000-0000-0000-000000000002"), "D9170190528860B2B62BE3EFCDE46E7AF9A43B536F10AD91AF600268707683E5", -4253284647938233761L, "5 minutes at real-time ticks. Every player faces the identical seeded market — scalp the same tape and prove it.", 1, 6840138419956416513L, "Day Trader Sprint", 1, new DateTime(2026, 1, 5, 9, 30, 0, 0, DateTimeKind.Utc), 0, 1, 600 },
                    { new Guid("a0a00000-0000-0000-0000-000000000003"), "A92DB67B7AB679011709AB52EB25C7FFB198B688A9D11ACD628FADAE9D735D6C", -4253284647938233761L, "15 minutes at 1 sim-minute per tick. The same seeded trading week for everyone — ride the intraday swings.", 1, 6840138419956482049L, "Intraday Rush", 1, new DateTime(2026, 1, 5, 9, 30, 0, 0, DateTimeKind.Utc), 1, 1, 1800 },
                    { new Guid("a0a00000-0000-0000-0000-000000000004"), "6E28A20E263BEC9C6341DDFEA02B13CD1755F859DDA1E7CADC87528A3F1F0989", -4253284647938233761L, "5 minutes at 1 trading day per tick — about two and a half simulated years. Identical seeded market for all: build the strongest portfolio.", 1, 6840138419956547585L, "Portfolio Master", 1, new DateTime(2026, 1, 5, 9, 30, 0, 0, DateTimeKind.Utc), 4, 1, 600 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_TradingSessions_DefinitionID",
                table: "TradingSessions",
                column: "DefinitionID");

            migrationBuilder.CreateIndex(
                name: "IX_SessionDefinitions_Name",
                table: "SessionDefinitions",
                column: "Name",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_TradingSessions_SessionDefinitions_DefinitionID",
                table: "TradingSessions",
                column: "DefinitionID",
                principalTable: "SessionDefinitions",
                principalColumn: "ID",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_TradingSessions_SessionDefinitions_DefinitionID",
                table: "TradingSessions");

            migrationBuilder.DropTable(
                name: "SessionDefinitions");

            migrationBuilder.DropIndex(
                name: "IX_TradingSessions_DefinitionID",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "DefinitionID",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "Seed",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "SimStartTime",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "SpeedLevel",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "SpeedLocked",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "TickBudget",
                table: "TradingSessions");
        }
    }
}
