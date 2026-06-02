using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class UpdateDepartmentTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "status",
                table: "Departments",
                newName: "Status");

            migrationBuilder.RenameColumn(
                name: "name",
                table: "Departments",
                newName: "Name");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Status",
                table: "Departments",
                newName: "status");

            migrationBuilder.RenameColumn(
                name: "Name",
                table: "Departments",
                newName: "name");
        }
    }
}
