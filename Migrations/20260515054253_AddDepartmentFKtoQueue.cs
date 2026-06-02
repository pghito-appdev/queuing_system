using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentFKtoQueue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Departments_DepartmentId",
                table: "Users");

            migrationBuilder.AddColumn<int>(
                name: "DepartmentId",
                table: "Queue",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Queue_DepartmentId",
                table: "Queue",
                column: "DepartmentId");

            migrationBuilder.AddForeignKey(
                name: "Queue_DepartmentId_fkey",
                table: "Queue",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "Users_DepartmentId_fkey",
                table: "Users",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "Queue_DepartmentId_fkey",
                table: "Queue");

            migrationBuilder.DropForeignKey(
                name: "Users_DepartmentId_fkey",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Queue_DepartmentId",
                table: "Queue");

            migrationBuilder.DropColumn(
                name: "DepartmentId",
                table: "Queue");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Departments_DepartmentId",
                table: "Users",
                column: "DepartmentId",
                principalTable: "Departments",
                principalColumn: "Id");
        }
    }
}
