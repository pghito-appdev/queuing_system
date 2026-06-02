using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class TerminalType_DepartmentIdFk : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Department",
                table: "TerminalTypes");

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "TerminalTypes",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_TerminalTypes_DepartmentId",
                table: "TerminalTypes",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "TerminalType_DepartmentId_fkey",
                table: "TerminalTypes",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "TerminalType_DepartmentId_fkey",
                table: "TerminalTypes");

            migrationBuilder.DropIndex(
                name: "IX_TerminalTypes_DepartmentId",
                table: "TerminalTypes");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "TerminalTypes");

            migrationBuilder.AddColumn<string>(
                name: "Department",
                table: "TerminalTypes",
                type: "text",
                nullable: true);
        }
    }
}
