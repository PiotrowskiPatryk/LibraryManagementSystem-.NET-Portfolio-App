namespace Library.Models.Enums;

/// <summary>
/// Defines the status of a borrow request in the approval workflow.
/// </summary>
public enum BorrowRequestStatus
{
    /// <summary>
    /// Request is pending librarian approval.
    /// </summary>
    Pending = 0,

    /// <summary>
    /// Request was approved by a librarian.
    /// </summary>
    Approved = 1,

    /// <summary>
    /// Request was denied by a librarian.
    /// </summary>
    Denied = 2,

    /// <summary>
    /// Request was cancelled by the user.
    /// </summary>
    Cancelled = 3
}
