using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Agender.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddGordianIntegration : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GordianKey",
                table: "TimeEntries",
                type: "TEXT",
                maxLength: 200,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "GordianLinks",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    UserId = table.Column<string>(type: "TEXT", maxLength: 450, nullable: false),
                    KeyHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ProjectId = table.Column<Guid>(type: "TEXT", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false),
                    LastEntryAt = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GordianLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GordianLinks_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TimeEntries_UserId_GordianKey",
                table: "TimeEntries",
                columns: new[] { "UserId", "GordianKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GordianLinks_KeyHash",
                table: "GordianLinks",
                column: "KeyHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GordianLinks_ProjectId",
                table: "GordianLinks",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_GordianLinks_UserId",
                table: "GordianLinks",
                column: "UserId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "GordianLinks");

            migrationBuilder.DropIndex(
                name: "IX_TimeEntries_UserId_GordianKey",
                table: "TimeEntries");

            migrationBuilder.DropColumn(
                name: "GordianKey",
                table: "TimeEntries");
        }
    }
}
