using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebugOman.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initjj : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_FailedWebhooks",
                table: "FailedWebhooks");

            migrationBuilder.RenameTable(
                name: "FailedWebhooks",
                newName: "FailedWebHooks");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FailedWebHooks",
                table: "FailedWebHooks",
                column: "Id");

            migrationBuilder.CreateTable(
                name: "ThawaniSessionMappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SessionId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    PaymentId = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    OrderId = table.Column<int>(type: "int", nullable: false),
                    InvoiceId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThawaniSessionMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ThawaniSessionMappings_Invoices_InvoiceId",
                        column: x => x.InvoiceId,
                        principalTable: "Invoices",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ThawaniSessionMappings_Orders_OrderId",
                        column: x => x.OrderId,
                        principalTable: "Orders",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ThawaniSessionMappings_InvoiceId",
                table: "ThawaniSessionMappings",
                column: "InvoiceId");

            migrationBuilder.CreateIndex(
                name: "IX_ThawaniSessionMappings_OrderId",
                table: "ThawaniSessionMappings",
                column: "OrderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ThawaniSessionMappings");

            migrationBuilder.DropPrimaryKey(
                name: "PK_FailedWebHooks",
                table: "FailedWebHooks");

            migrationBuilder.RenameTable(
                name: "FailedWebHooks",
                newName: "FailedWebhooks");

            migrationBuilder.AddPrimaryKey(
                name: "PK_FailedWebhooks",
                table: "FailedWebhooks",
                column: "Id");
        }
    }
}
