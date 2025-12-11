using Library.Models.Enums;

namespace Library.DTOs;

// ==========================================
// REQUEST DTOs
// ==========================================

/// <summary>
/// DTO for requesting to borrow a book
/// </summary>
public record RequestBorrowDto
{
    /// <summary>
    /// Optional notes from the user explaining why they need the book
    /// </summary>
    public string? RequestNotes { get; init; }
}

/// <summary>
/// DTO for approving a borrow request
/// </summary>
public record ApproveBorrowRequestDto
{
    /// <summary>
    /// Optional notes from the librarian
    /// </summary>
    public string? ApprovalNotes { get; init; }

    /// <summary>
    /// Optional custom due date (defaults to +14 days if not specified)
    /// </summary>
    public DateTime? DueDate { get; init; }
}

/// <summary>
/// DTO for denying a borrow request
/// </summary>
public record DenyBorrowRequestDto
{
    /// <summary>
    /// Required justification for denying the request
    /// </summary>
    public string ApprovalNotes { get; init; } = string.Empty;
}

/// <summary>
/// DTO for confirming book return
/// </summary>
public record ConfirmReturnDto
{
    /// <summary>
    /// Optional notes about book condition
    /// </summary>
    public string? ReturnNotes { get; init; }

    /// <summary>
    /// Optional new status for the book instance (defaults to Available)
    /// </summary>
    public BookInstanceStatus? InstanceStatus { get; init; }
}

// ==========================================
// RESPONSE DTOs
// ==========================================

/// <summary>
/// DTO for borrow record information
/// </summary>
public class BorrowRecordDto
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public int BookId { get; set; }
    public string BookName { get; set; } = string.Empty;
    public string BookTitle { get; set; } = string.Empty;
    public DateTime? BorrowedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? ReturnedDate { get; set; }
    public BorrowStatus Status { get; set; }
    public bool IsOverdue { get; set; }
    public int DaysUntilDue { get; set; }

    // Request phase fields
    public BorrowRequestStatus RequestStatus { get; set; }
    public DateTime RequestedAt { get; set; }
    public string? RequestNotes { get; set; }

    // Approval phase fields
    public string? ApprovedByLibrarianId { get; set; }
    public string? ApprovedByLibrarianName { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? ApprovalNotes { get; set; }

    // Return phase fields
    public DateTime? ReturnRequestedAt { get; set; }
    public string? ReturnConfirmedByLibrarianId { get; set; }
    public string? ReturnConfirmedByLibrarianName { get; set; }
    public DateTime? ReturnConfirmedAt { get; set; }
    public string? ReturnNotes { get; set; }
}
