using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityHub.Migrations
{
    /// <inheritdoc />
    public partial class CompleteTenancyLifecycle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "EndedAt",
                table: "Tenants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PreviousFacilityId",
                table: "Tenants",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "Tenants",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_PreviousFacilityId",
                table: "Tenants",
                column: "PreviousFacilityId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tenants_Facilities_PreviousFacilityId",
                table: "Tenants",
                column: "PreviousFacilityId",
                principalTable: "Facilities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tenants_Facilities_PreviousFacilityId",
                table: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_Tenants_PreviousFacilityId",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "EndedAt",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "PreviousFacilityId",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "Tenants");
        }
    }
}
