using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Migrations
{
    /// <inheritdoc />
    public partial class AddApprovalWorkflowToBorrowRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApprovalNotes",
                table: "BorrowRecords",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "BorrowRecords",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedByLibrarianId",
                table: "BorrowRecords",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RequestNotes",
                table: "BorrowRecords",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RequestStatus",
                table: "BorrowRecords",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "RequestedAt",
                table: "BorrowRecords",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnConfirmedAt",
                table: "BorrowRecords",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnConfirmedByLibrarianId",
                table: "BorrowRecords",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ReturnNotes",
                table: "BorrowRecords",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReturnRequestedAt",
                table: "BorrowRecords",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRecords_ApprovedByLibrarianId",
                table: "BorrowRecords",
                column: "ApprovedByLibrarianId");

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRecords_RequestStatus",
                table: "BorrowRecords",
                column: "RequestStatus");

            migrationBuilder.CreateIndex(
                name: "IX_BorrowRecords_ReturnConfirmedByLibrarianId",
                table: "BorrowRecords",
                column: "ReturnConfirmedByLibrarianId");

            migrationBuilder.AddForeignKey(
                name: "FK_BorrowRecords_AspNetUsers_ApprovedByLibrarianId",
                table: "BorrowRecords",
                column: "ApprovedByLibrarianId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_BorrowRecords_AspNetUsers_ReturnConfirmedByLibrarianId",
                table: "BorrowRecords",
                column: "ReturnConfirmedByLibrarianId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BorrowRecords_AspNetUsers_ApprovedByLibrarianId",
                table: "BorrowRecords");

            migrationBuilder.DropForeignKey(
                name: "FK_BorrowRecords_AspNetUsers_ReturnConfirmedByLibrarianId",
                table: "BorrowRecords");

            migrationBuilder.DropIndex(
                name: "IX_BorrowRecords_ApprovedByLibrarianId",
                table: "BorrowRecords");

            migrationBuilder.DropIndex(
                name: "IX_BorrowRecords_RequestStatus",
                table: "BorrowRecords");

            migrationBuilder.DropIndex(
                name: "IX_BorrowRecords_ReturnConfirmedByLibrarianId",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ApprovalNotes",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ApprovedByLibrarianId",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "RequestNotes",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "RequestStatus",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "RequestedAt",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ReturnConfirmedAt",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ReturnConfirmedByLibrarianId",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ReturnNotes",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "ReturnRequestedAt",
                table: "BorrowRecords");
        }
    }
}
