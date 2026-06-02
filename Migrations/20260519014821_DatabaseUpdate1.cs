using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class DatabaseUpdate1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DepartmentProcesses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    DepartmentId = table.Column<int>(type: "integer", nullable: false),
                    TerminalTypeId = table.Column<int>(type: "integer", nullable: false),
                    ProcessName = table.Column<string>(type: "text", nullable: false),
                    StepOrder = table.Column<int>(type: "integer", nullable: false),
                    IsPassThrough = table.Column<bool>(type: "boolean", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("DepartmentProcess_pkey", x => x.Id);
                    table.ForeignKey(
                        name: "DepartmentProcess_DepartmentId_fkey",
                        column: x => x.DepartmentId,
                        principalTable: "Departments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "DepartmentProcess_TerminalTypeId_fkey",
                        column: x => x.TerminalTypeId,
                        principalTable: "TerminalTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QueueProcesses",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    QueueId = table.Column<long>(type: "bigint", nullable: false),
                    DepartmentProcessId = table.Column<int>(type: "integer", nullable: false),
                    TerminalId = table.Column<int>(type: "integer", nullable: true),
                    UserId = table.Column<int>(type: "integer", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    StartTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    EndTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    CreatedDatetime = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    DepartmentProcessedId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("QueueProcess_pkey", x => x.Id);
                    table.ForeignKey(
                        name: "FK_QueueProcesses_Terminal_TerminalId",
                        column: x => x.TerminalId,
                        principalTable: "Terminal",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_QueueProcesses_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "QueueProcess_DepartmentProcessId_fkey",
                        column: x => x.DepartmentProcessedId,
                        principalTable: "DepartmentProcesses",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "QueueProcess_QueueId_fkey",
                        column: x => x.QueueId,
                        principalTable: "Queue",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DepartmentProcesses_DepartmentId",
                table: "DepartmentProcesses",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_DepartmentProcesses_TerminalTypeId",
                table: "DepartmentProcesses",
                column: "TerminalTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueProcesses_DepartmentProcessedId",
                table: "QueueProcesses",
                column: "DepartmentProcessedId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueProcesses_QueueId",
                table: "QueueProcesses",
                column: "QueueId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueProcesses_TerminalId",
                table: "QueueProcesses",
                column: "TerminalId");

            migrationBuilder.CreateIndex(
                name: "IX_QueueProcesses_UserId",
                table: "QueueProcesses",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QueueProcesses");

            migrationBuilder.DropTable(
                name: "DepartmentProcesses");
        }
    }
}
