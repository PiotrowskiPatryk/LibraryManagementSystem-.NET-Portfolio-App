using Library.DTOs;
using Library.Models.Entities;
using Library.Models.Enums;

namespace Library.Extensions;

/// <summary>
/// Extension methods for BorrowRecord entity and DTO to simplify status checking logic.
/// </summary>
public static class BorrowRecordExtensions
{
    /// <summary>
    /// Determines if a borrow record represents a request that should be displayed to the user.
    /// Includes all requests with their full history (pending, approved, active, returned, confirmed, overdue, denied, cancelled, lost).
    /// </summary>
    public static bool IsUserRequest(this BorrowRecord borrowRecord)
    {
        return borrowRecord.RequestStatus == BorrowRequestStatus.Pending ||
               borrowRecord.RequestStatus == BorrowRequestStatus.Approved ||
               borrowRecord.RequestStatus == BorrowRequestStatus.Denied ||
               borrowRecord.RequestStatus == BorrowRequestStatus.Cancelled;
    }

    /// <summary>
    /// Determines if a borrow record DTO represents a request that should be displayed to the user.
    /// Includes all requests with their full history (pending, approved, active, returned, confirmed, overdue, denied, cancelled, lost).
    /// </summary>
    public static bool IsUserRequest(this BorrowRecordDto borrowRecordDto)
    {
        return borrowRecordDto.RequestStatus == BorrowRequestStatus.Pending ||
               borrowRecordDto.RequestStatus == BorrowRequestStatus.Approved ||
               borrowRecordDto.RequestStatus == BorrowRequestStatus.Denied ||
               borrowRecordDto.RequestStatus == BorrowRequestStatus.Cancelled;
    }

    /// <summary>
    /// Determines if a borrow record represents an active, ongoing borrow or a pending/approved request.
    /// Used to check if a user already has an active relationship with a book instance.
    /// </summary>
    public static bool IsActiveBorrowOrPendingRequest(this BorrowRecord borrowRecord)
    {
        return borrowRecord.Status == BorrowStatus.Active ||
               borrowRecord.Status == BorrowStatus.Overdue ||
               borrowRecord.RequestStatus == BorrowRequestStatus.Pending;
    }

    /// <summary>
    /// Determines if a borrow record is returnable by the user.
    /// Books that are Active or Overdue can be marked as returned.
    /// Once returned or confirmed by librarian, they can no longer be returned again.
    /// </summary>
    public static bool IsReturnable(this BorrowRecord borrowRecord)
    {
        return borrowRecord.Status == BorrowStatus.Active ||
               borrowRecord.Status == BorrowStatus.Overdue;
    }

    /// <summary>
    /// Determines if a borrow record prevents deletion due to active or pending status.
    /// Used to prevent deletion of books/instances with active, overdue, or waiting for approval borrows.
    /// </summary>
    public static bool PreventsInstanceDeletion(this BorrowRecord borrowRecord)
    {
        return borrowRecord.Status == BorrowStatus.Active ||
               borrowRecord.Status == BorrowStatus.Overdue ||
               borrowRecord.Status == BorrowStatus.WaitingForApproval;
    }
}
