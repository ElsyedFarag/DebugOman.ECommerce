using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DebugOman.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class hiuhis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllowBackOrder",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AllowPreOrder",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowBackOrder",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "AllowPreOrder",
                table: "Products");
        }
    }
}
