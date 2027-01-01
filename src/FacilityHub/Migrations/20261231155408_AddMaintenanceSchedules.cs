using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityHub.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceSchedules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "MaintenanceDueDate",
                table: "Issues",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "MaintenanceScheduleId",
                table: "Issues",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "MaintenanceSchedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuid_generate_v4()"),
                    FacilityId = table.Column<Guid>(type: "uuid", nullable: false),
                    TaskName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Priority = table.Column<int>(type: "integer", nullable: false),
                    IntervalMonths = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    NextDueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsPaused = table.Column<bool>(type: "boolean", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceSchedules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceSchedules_Facilities_FacilityId",
                        column: x => x.FacilityId,
                        principalTable: "Facilities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Issues_MaintenanceScheduleId_MaintenanceDueDate",
                table: "Issues",
                columns: new[] { "MaintenanceScheduleId", "MaintenanceDueDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceSchedules_FacilityId",
                table: "MaintenanceSchedules",
                column: "FacilityId");

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_MaintenanceSchedules_MaintenanceScheduleId",
                table: "Issues",
                column: "MaintenanceScheduleId",
                principalTable: "MaintenanceSchedules",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Issues_MaintenanceSchedules_MaintenanceScheduleId",
                table: "Issues");

            migrationBuilder.DropTable(
                name: "MaintenanceSchedules");

            migrationBuilder.DropIndex(
                name: "IX_Issues_MaintenanceScheduleId_MaintenanceDueDate",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "MaintenanceDueDate",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "MaintenanceScheduleId",
                table: "Issues");
        }
    }
}
