using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TickRateModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "SpeedLocked",
                table: "TradingSessions",
                newName: "TickRateLocked");

            migrationBuilder.RenameColumn(
                name: "SpeedLevel",
                table: "TradingSessions",
                newName: "TickRateMs");

            migrationBuilder.RenameColumn(
                name: "SpeedPolicy",
                table: "SessionDefinitions",
                newName: "TickRatePolicy");

            migrationBuilder.RenameColumn(
                name: "SpeedLevel",
                table: "SessionDefinitions",
                newName: "TickRateMs");

            migrationBuilder.AddColumn<double>(
                name: "SimSpanPerTickSeconds",
                table: "TradingSessions",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.AddColumn<double>(
                name: "SimSpanPerTickSeconds",
                table: "SessionDefinitions",
                type: "float",
                nullable: false,
                defaultValue: 0.0);

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                columns: new[] { "Description", "SimSpanPerTickSeconds", "TickRateMs" },
                values: new object[] { "An open sandbox: fresh random market every run, play with the tick rate freely, no time limit.", 1.0, 500 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                columns: new[] { "BaselineDigest", "Description", "SimSpanPerTickSeconds", "TickBudget", "TickRateMs" },
                values: new object[] { "94E638C82EBBE73B9F12E47F2A597A3E29153BB207378578517E6EE4B3923625", "5 minutes at a locked 250ms tick. Every player faces the identical seeded market — scalp the same tape and prove it.", 1.0, 1200, 250 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                columns: new[] { "BaselineDigest", "Description", "SimSpanPerTickSeconds", "TickRateMs" },
                values: new object[] { "9F9AC01DC816A713FF35721EDC5E7D5EE3C65C0DE72FA41C96AC7DEB31DDF28F", "15 minutes at a locked 500ms tick, one sim-minute per tick — the same seeded trading week for everyone.", 60.0, 500 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                columns: new[] { "BaselineDigest", "Description", "SimSpanPerTickSeconds", "TickRateMs" },
                values: new object[] { "AB4DCFEC7988F6D98B4BEBF6F7BD62A6812F8C6481E09D816C59961E825CE962", "5 minutes at a locked 500ms tick, one trading day per tick — about two and a half simulated years. Build the strongest portfolio.", 23400.0, 500 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SimSpanPerTickSeconds",
                table: "TradingSessions");

            migrationBuilder.DropColumn(
                name: "SimSpanPerTickSeconds",
                table: "SessionDefinitions");

            migrationBuilder.RenameColumn(
                name: "TickRateMs",
                table: "TradingSessions",
                newName: "SpeedLevel");

            migrationBuilder.RenameColumn(
                name: "TickRateLocked",
                table: "TradingSessions",
                newName: "SpeedLocked");

            migrationBuilder.RenameColumn(
                name: "TickRatePolicy",
                table: "SessionDefinitions",
                newName: "SpeedPolicy");

            migrationBuilder.RenameColumn(
                name: "TickRateMs",
                table: "SessionDefinitions",
                newName: "SpeedLevel");

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000001"),
                columns: new[] { "Description", "SpeedLevel" },
                values: new object[] { "An open sandbox: fresh random market every run, change the time step freely, no time limit.", 0 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000002"),
                columns: new[] { "BaselineDigest", "Description", "SpeedLevel", "TickBudget" },
                values: new object[] { "A62FD22E0212DA60D783BFB5AE9BAEEFFDAC9250B3DB563F3F531064848F934C", "5 minutes at real-time ticks. Every player faces the identical seeded market — scalp the same tape and prove it.", 0, 600 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000003"),
                columns: new[] { "BaselineDigest", "Description", "SpeedLevel" },
                values: new object[] { "9B60CA971D9CB8A7DBB06875F563521A399089E2C752E4DB0ED87101D4D4D6C7", "15 minutes at 1 sim-minute per tick. The same seeded trading week for everyone — ride the intraday swings.", 1 });

            migrationBuilder.UpdateData(
                table: "SessionDefinitions",
                keyColumn: "ID",
                keyValue: new Guid("a0a00000-0000-0000-0000-000000000004"),
                columns: new[] { "BaselineDigest", "Description", "SpeedLevel" },
                values: new object[] { "879352659AB99B5DC3E100F36DB1658735C281C4BC69B814B72630B94A7EA2EE", "5 minutes at 1 trading day per tick — about two and a half simulated years. Identical seeded market for all: build the strongest portfolio.", 4 });
        }
    }
}
