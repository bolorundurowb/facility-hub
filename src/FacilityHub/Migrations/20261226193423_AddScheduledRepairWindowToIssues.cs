using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityHub.Migrations
{
    /// <inheritdoc />
    public partial class AddScheduledRepairWindowToIssues : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "ScheduledRepairDate",
                table: "Issues",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ScheduledRepairEndTime",
                table: "Issues",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "ScheduledRepairStartTime",
                table: "Issues",
                type: "time without time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ScheduledRepairDate",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "ScheduledRepairEndTime",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "ScheduledRepairStartTime",
                table: "Issues");
        }
    }
}
