using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityHub.Migrations
{
    /// <inheritdoc />
    public partial class RecordIssueFilerAndAllowVacantFacilities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Issues_Tenants_FiledById",
                table: "Issues");

            migrationBuilder.AlterColumn<Guid>(
                name: "FiledById",
                table: "Issues",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<Guid>(
                name: "FilerId",
                table: "Issues",
                type: "uuid",
                nullable: true);

            // Existing issues were filed by the tenant, so copy that tenant's account where one exists.
            migrationBuilder.Sql("""
                UPDATE "Issues" AS issue
                SET "FilerId" = tenant."UserId"
                FROM "Tenants" AS tenant
                WHERE issue."FiledById" = tenant."Id"
                  AND tenant."UserId" IS NOT NULL;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Issues_FilerId",
                table: "Issues",
                column: "FilerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_Tenants_FiledById",
                table: "Issues",
                column: "FiledById",
                principalTable: "Tenants",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_Users_FilerId",
                table: "Issues",
                column: "FilerId",
                principalTable: "Users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Issues_Tenants_FiledById",
                table: "Issues");

            migrationBuilder.DropForeignKey(
                name: "FK_Issues_Users_FilerId",
                table: "Issues");

            migrationBuilder.DropIndex(
                name: "IX_Issues_FilerId",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "FilerId",
                table: "Issues");

            migrationBuilder.AlterColumn<Guid>(
                name: "FiledById",
                table: "Issues",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_Tenants_FiledById",
                table: "Issues",
                column: "FiledById",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
