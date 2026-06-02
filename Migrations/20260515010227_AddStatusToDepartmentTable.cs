using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class AddStatusToDepartmentTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "status",
                table: "Departments",
                type: "text",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "status",
                table: "Departments");
        }
    }
}
