using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityHub.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiUnitFacilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsBuilding",
                table: "Facilities",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentId",
                table: "Facilities",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Facilities_ParentId",
                table: "Facilities",
                column: "ParentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Facilities_Facilities_ParentId",
                table: "Facilities",
                column: "ParentId",
                principalTable: "Facilities",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Facilities_Facilities_ParentId",
                table: "Facilities");

            migrationBuilder.DropIndex(
                name: "IX_Facilities_ParentId",
                table: "Facilities");

            migrationBuilder.DropColumn(
                name: "IsBuilding",
                table: "Facilities");

            migrationBuilder.DropColumn(
                name: "ParentId",
                table: "Facilities");
        }
    }
}
