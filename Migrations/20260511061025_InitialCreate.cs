using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Queuing.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:pgagent.pgagent", ",,");

            migrationBuilder.CreateTable(
                name: "Settings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("Settings_pkey", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TerminalTypes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Prefix = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("TerminalTypes_pkey", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SeriesCounter",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Counter = table.Column<long>(type: "bigint", nullable: false),
                    TerminalTypeId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("SeriesCounter_pkey", x => x.Id);
                    table.ForeignKey(
                        name: "SeriesCounter_TerminalTypeId_fkey",
                        column: x => x.TerminalTypeId,
                        principalTable: "TerminalTypes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Terminal",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    TerminalTypeId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("Terminal_pkey", x => x.Id);
                    table.ForeignKey(
                        name: "Terminal_TerminalTypeId_fkey",
                        column: x => x.TerminalTypeId,
                        principalTable: "TerminalTypes",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Username = table.Column<string>(type: "text", nullable: false),
                    Password = table.Column<string>(type: "text", nullable: false),
                    Firstname = table.Column<string>(type: "text", nullable: true),
                    Middlename = table.Column<string>(type: "text", nullable: true),
                    Lastname = table.Column<string>(type: "text", nullable: true),
                    TerminalId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("Users_pkey", x => x.Id);
                    table.ForeignKey(
                        name: "Users_TerminalId_fkey",
                        column: x => x.TerminalId,
                        principalTable: "Terminal",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Queue",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    QueueNo = table.Column<string>(type: "text", nullable: false),
                    CalledBy = table.Column<string>(type: "text", nullable: true),
                    StartTime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Endtime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    TerminalId = table.Column<int>(type: "integer", nullable: true),
                    CreatedDatetime = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    SkippedByTerminalId = table.Column<int>(type: "integer", nullable: true),
                    TerminalTypeId = table.Column<int>(type: "integer", nullable: true),
                    UserId = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("Queue_pkey", x => x.Id);
                    table.ForeignKey(
                        name: "Queue_SkippedTerminal",
                        column: x => x.SkippedByTerminalId,
                        principalTable: "Terminal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "Queue_Teminal",
                        column: x => x.TerminalId,
                        principalTable: "Terminal",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "Queue_TerminalTypeId_fkey",
                        column: x => x.TerminalTypeId,
                        principalTable: "TerminalTypes",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "Queue_UserId_fkey",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Queue_SkippedByTerminalId",
                table: "Queue",
                column: "SkippedByTerminalId");

            migrationBuilder.CreateIndex(
                name: "IX_Queue_TerminalId",
                table: "Queue",
                column: "TerminalId");

            migrationBuilder.CreateIndex(
                name: "IX_Queue_TerminalTypeId",
                table: "Queue",
                column: "TerminalTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Queue_UserId",
                table: "Queue",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_SeriesCounter_TerminalTypeId",
                table: "SeriesCounter",
                column: "TerminalTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Terminal_TerminalTypeId",
                table: "Terminal",
                column: "TerminalTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_TerminalId",
                table: "Users",
                column: "TerminalId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Queue");

            migrationBuilder.DropTable(
                name: "SeriesCounter");

            migrationBuilder.DropTable(
                name: "Settings");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Terminal");

            migrationBuilder.DropTable(
                name: "TerminalTypes");
        }
    }
}
