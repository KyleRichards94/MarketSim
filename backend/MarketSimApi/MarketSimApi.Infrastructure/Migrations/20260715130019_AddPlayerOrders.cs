using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MarketSimApi.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPlayerOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PlayerOrders",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    PortfolioID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    SessionID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserID = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Symbol = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Side = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    FilledQuantity = table.Column<int>(type: "int", nullable: false),
                    AverageFillPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    LimitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    TriggerPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    PlacedAtTick = table.Column<long>(type: "bigint", nullable: false),
                    PlacedSimTime = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PlacedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtTick = table.Column<long>(type: "bigint", nullable: true),
                    CompletedSimTime = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlayerOrders", x => x.ID);
                    table.ForeignKey(
                        name: "FK_PlayerOrders_SessionPortfolios_PortfolioID",
                        column: x => x.PortfolioID,
                        principalTable: "SessionPortfolios",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerOrders_PortfolioID_PlacedAtTick",
                table: "PlayerOrders",
                columns: new[] { "PortfolioID", "PlacedAtTick" });

            migrationBuilder.CreateIndex(
                name: "IX_PlayerOrders_SessionID_UserID",
                table: "PlayerOrders",
                columns: new[] { "SessionID", "UserID" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PlayerOrders");
        }
    }
}
