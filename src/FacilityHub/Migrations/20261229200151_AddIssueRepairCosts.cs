using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FacilityHub.Migrations
{
    /// <inheritdoc />
    public partial class AddIssueRepairCosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "ActualCost",
                table: "Issues",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CostCurrency",
                table: "Issues",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EstimatedCost",
                table: "Issues",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "InvoiceDocumentId",
                table: "Issues",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Issues_InvoiceDocumentId",
                table: "Issues",
                column: "InvoiceDocumentId");

            migrationBuilder.AddForeignKey(
                name: "FK_Issues_Documents_InvoiceDocumentId",
                table: "Issues",
                column: "InvoiceDocumentId",
                principalTable: "Documents",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Issues_Documents_InvoiceDocumentId",
                table: "Issues");

            migrationBuilder.DropIndex(
                name: "IX_Issues_InvoiceDocumentId",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "ActualCost",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "CostCurrency",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "EstimatedCost",
                table: "Issues");

            migrationBuilder.DropColumn(
                name: "InvoiceDocumentId",
                table: "Issues");
        }
    }
}
