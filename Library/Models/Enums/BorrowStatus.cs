namespace Library.Models.Enums;

/// <summary>
/// Defines the status of a book borrowing record.
/// </summary>
public enum BorrowStatus
{
    /// <summary>
    /// Borrow request is pending librarian approval.
    /// </summary>
    WaitingForApproval = 0,

    /// <summary>
    /// Book is currently borrowed and not yet returned.
    /// </summary>
    Active = 1,

    /// <summary>
    /// Book has been returned by the borrower, pending librarian confirmation.
    /// </summary>
    Returned = 2,

    /// <summary>
    /// Librarian has confirmed the book return.
    /// </summary>
    Confirmed = 3,

    /// <summary>
    /// Book is borrowed but past its due date.
    /// </summary>
    Overdue = 4,

    /// <summary>
    /// Book has been declared lost.
    /// </summary>
    Lost = 5,

    /// <summary>
    /// Borrow request was denied by librarian.
    /// </summary>
    Denied = 6
}
