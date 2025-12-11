using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Migrations
{
    /// <inheritdoc />
    public partial class AddWaitingForApprovalStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // BorrowStatus enum values have been updated to include WaitingForApproval status:
            // WaitingForApproval: 0 (new) - represents pending requests awaiting librarian approval
            // Active: 1 (previously 0) - book currently borrowed and not yet returned
            // Returned: 2 (previously 1) - book returned by borrower, pending librarian confirmation
            // Confirmed: 3 (previously 2) - librarian confirmed the book return
            // Overdue: 4 (previously 3) - book is borrowed but past its due date
            // Lost: 5 (previously 4) - book has been declared lost
            //
            // If this database has existing borrow records from before this migration,
            // they should be updated to reflect the new enum values. However, this is only
            // necessary for production databases with existing data. New databases will use
            // the new enum values directly. The migration includes SQL to update existing records
            // if they exist, but gracefully handles fresh databases.

            // Only attempt update if borrow_records table has existing data
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'borrow_records') THEN
                        UPDATE borrow_records
                        SET status = CASE
                            WHEN status = 1 THEN 2
                            WHEN status = 2 THEN 3
                            WHEN status = 3 THEN 4
                            WHEN status = 4 THEN 5
                            ELSE status
                        END
                        WHERE status IN (1, 2, 3, 4);
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Reverse the enum value shifts for existing records
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'borrow_records') THEN
                        UPDATE borrow_records
                        SET status = CASE
                            WHEN status = 2 THEN 1
                            WHEN status = 3 THEN 2
                            WHEN status = 4 THEN 3
                            WHEN status = 5 THEN 4
                            ELSE status
                        END
                        WHERE status IN (2, 3, 4, 5);
                    END IF;
                END $$;
                """);
        }
    }
}
