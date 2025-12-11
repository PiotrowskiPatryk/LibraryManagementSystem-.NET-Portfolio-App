using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Library.Migrations
{
    /// <inheritdoc />
    public partial class AddBookInstanceTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Step 1: Add temporary column to BorrowRecords to store the new BookInstanceId
            migrationBuilder.AddColumn<int>(
                name: "BookInstanceId",
                table: "BorrowRecords",
                type: "integer",
                nullable: true); // Temporarily nullable for data migration

            // Step 2: Create BookInstances table
            migrationBuilder.CreateTable(
                name: "BookInstances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BookId = table.Column<int>(type: "integer", nullable: false),
                    InstanceCode = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP"),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "CURRENT_TIMESTAMP")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BookInstances", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BookInstances_Books_BookId",
                        column: x => x.BookId,
                        principalTable: "Books",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Step 3: Create book instances for all existing books using procedural approach
            migrationBuilder.Sql(@"
                DO $$
                DECLARE
                    book_record RECORD;
                    instance_num INT;
                BEGIN
                    FOR book_record IN SELECT ""Id"", ""TotalCopies"" FROM ""Books"" ORDER BY ""Id"" LOOP
                        FOR instance_num IN 1..GREATEST(book_record.""TotalCopies"", 1) LOOP
                            INSERT INTO ""BookInstances"" (""BookId"", ""InstanceCode"", ""Status"", ""CreatedAt"", ""UpdatedAt"")
                            VALUES (
                                book_record.""Id"",
                                book_record.""Id""::text || '-' || LPAD(instance_num::text, 4, '0'),
                                0,  -- Available
                                CURRENT_TIMESTAMP,
                                CURRENT_TIMESTAMP
                            );
                        END LOOP;
                    END LOOP;
                END $$;
            ");

            // Step 4: Assign borrowed instances to existing borrow records
            migrationBuilder.Sql(@"
                -- For each borrow record, find or create a suitable instance
                WITH BorrowRecordsWithRowNum AS (
                    SELECT
                        br.""Id"" as ""BorrowId"",
                        br.""BookId"",
                        br.""Status"",
                        ROW_NUMBER() OVER (PARTITION BY br.""BookId"" ORDER BY br.""BorrowedDate"") as rn
                    FROM ""BorrowRecords"" br
                ),
                InstancesWithRowNum AS (
                    SELECT
                        bi.""Id"" as ""InstanceId"",
                        bi.""BookId"",
                        ROW_NUMBER() OVER (PARTITION BY bi.""BookId"" ORDER BY bi.""Id"") as rn
                    FROM ""BookInstances"" bi
                )
                UPDATE ""BorrowRecords""
                SET ""BookInstanceId"" = i.""InstanceId""
                FROM BorrowRecordsWithRowNum br
                JOIN InstancesWithRowNum i ON i.""BookId"" = br.""BookId"" AND i.rn = br.rn
                WHERE ""BorrowRecords"".""Id"" = br.""BorrowId"";
            ");

            // Step 5: Update instance status for active borrows
            migrationBuilder.Sql(@"
                UPDATE ""BookInstances""
                SET ""Status"" = 1  -- Borrowed
                FROM ""BorrowRecords"" br
                WHERE ""BookInstances"".""Id"" = br.""BookInstanceId""
                  AND br.""Status"" IN (0, 3);  -- Active or Overdue
            ");

            // Step 6: Make BookInstanceId NOT NULL
            migrationBuilder.AlterColumn<int>(
                name: "BookInstanceId",
                table: "BorrowRecords",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            // Step 7: Drop the old foreign key and BookId column
            migrationBuilder.DropForeignKey(
                name: "FK_BorrowRecords_Books_BookId",
                table: "BorrowRecords");

            migrationBuilder.DropIndex(
                name: "IX_BorrowRecords_BookId",
                table: "BorrowRecords");

            migrationBuilder.DropColumn(
                name: "BookId",
                table: "BorrowRecords");

            // Step 8: Drop AvailableCopies column from Books
            migrationBuilder.DropColumn(
                name: "AvailableCopies",
                table: "Books");

            // Step 9: Create indexes for BookInstances
            migrationBuilder.CreateIndex(
                name: "IX_BookInstances_BookId",
                table: "BookInstances",
                column: "BookId");

            migrationBuilder.CreateIndex(
                name: "IX_BookInstances_InstanceCode",
                table: "BookInstances",
                column: "InstanceCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BookInstances_Status",
                table: "BookInstances",
                column: "Status");

            // Step 10: Create index and foreign key for BorrowRecords.BookInstanceId
            migrationBuilder.CreateIndex(
                name: "IX_BorrowRecords_BookInstanceId",
                table: "BorrowRecords",
                column: "BookInstanceId");

            migrationBuilder.AddForeignKey(
                name: "FK_BorrowRecords_BookInstances_BookInstanceId",
                table: "BorrowRecords",
                column: "BookInstanceId",
                principalTable: "BookInstances",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_BorrowRecords_BookInstances_BookInstanceId",
                table: "BorrowRecords");

            migrationBuilder.DropTable(
                name: "BookInstances");

            migrationBuilder.RenameColumn(
                name: "BookInstanceId",
                table: "BorrowRecords",
                newName: "BookId");

            migrationBuilder.RenameIndex(
                name: "IX_BorrowRecords_BookInstanceId",
                table: "BorrowRecords",
                newName: "IX_BorrowRecords_BookId");

            migrationBuilder.AddColumn<int>(
                name: "AvailableCopies",
                table: "Books",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddForeignKey(
                name: "FK_BorrowRecords_Books_BookId",
                table: "BorrowRecords",
                column: "BookId",
                principalTable: "Books",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
