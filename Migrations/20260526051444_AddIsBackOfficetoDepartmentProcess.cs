using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class AddIsBackOfficetoDepartmentProcess : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBackOffice",
                table: "DepartmentProcesses",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsBackOffice",
                table: "DepartmentProcesses");
        }
    }
}
